using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using Terraria;
using Terraria.GameContent;
using Terraria.GameContent.UI.Elements;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.UI;
using ZensLiveWorkshop.Content.ActionBlocks;
using ZensLiveWorkshop.Content.Workshop;

namespace ZensLiveWorkshop.Content.Previewer
{
    /// <summary>
    /// The "fake" projectile spawned in the previewer. Simulates a real projectile in terraria. To add any fields to the projectile you must add it here
    /// the AI() method is essentially the update() method that we know from class. THis is where all the physics happen
    /// </summary>
    public class SimulatorProjectile
    {
        public bool DynamicRotation = true;

        private readonly List<ActionBlock> _consumedBlocks = new();
        private readonly List<ActionBlock> _currentActionBlocks;
        private readonly string _texturePath;
        private Vector2 _offsetFromSpawn;
        private Vector2 _currentVelocity;
        private float _lifeTime;
        private float _timeElapsed = 0;
        private float _spriteLayerNum = 0;
        private float _currentRotation;
        private bool _isMorphing = false;
        /// <summary>The sprite cut when this projectile spawned (null = whole texture). Snapshot, so a new cut can't break a projectile in flight.</summary>
        private readonly SpriteSheetCut _spriteCut;
        /// <summary>True while drawing the user's sprite (frames apply); false after a block switched to a vanilla projectile texture.</summary>
        private bool _usesCustomTexture;
        private int _frameIndex;
        private int _frameTickCounter;
        /// <summary>Shape of the user's sprite at spawn (null = no readable sprite, rigid-body physics falls back to Simple).</summary>
        private readonly SpriteSilhouette _silhouette;
        /// <summary>Rigid body: angular velocity in radians per tick (screen space, positive = clockwise).</summary>
        private float _spin;

        public float DisplayScale { get; private set; } = 1f;

        /// <summary>
        /// Draw rotation, in screen space. In Simple mode it follows the velocity (facing side first); with rigid-body
        /// physics it is the body's own angle, set in <see cref="AI"/>.
        /// </summary>
        public float CurrentAdjustedRotation
        {
            get
            {
                if (DynamicRotation && !UsesRigidBody)
                {
                    _currentRotation = VelocityScreenAngle - Facing;
                }
                return _currentRotation;
            }
        }

        /// <summary>The point of the current frame the projectile is drawn and rotated around: the center of mass for the user's sprite.</summary>
        public Vector2 DrawOrigin
        {
            get
            {
                Rectangle source = SourceRectangle;
                Vector2 fraction = _usesCustomTexture ? WorkshopValues.CenterOfMass : new Vector2(0.5f, 0.5f);
                return new Vector2(fraction.X * source.Width, fraction.Y * source.Height);
            }
        }

        private bool UsesRigidBody => WorkshopValues.PhysicsMode == ProjectilePhysicsMode.RigidBody && _silhouette != null;

        /// <summary>Vanilla textures (after a transform block) point up; the user's sprite uses its chosen facing.</summary>
        private float Facing => _usesCustomTexture ? WorkshopValues.SpriteFacing : WorkshopValues.DefaultSpriteFacing;

        /// <summary>Direction of travel in screen space (the simulation's Y points up, the screen's down).</summary>
        private float VelocityScreenAngle => MathF.Atan2(-CurrentVelocity.Y, CurrentVelocity.X);

        public Vector2 CurrentVelocity
        {
            get => _currentVelocity;
            set
            {
                _currentVelocity = value;
            }
        }

        /// <summary>
        /// Distance travelled from the spawn point, in unzoomed simulation units with Y pointing up
        /// (same convention as <see cref="CurrentVelocity"/>). Not a screen position: the previewer converts it
        /// every frame, so already-spawned projectiles follow the previewer when it moves, resizes or zooms.
        /// </summary>
        public Vector2 OffsetFromSpawn => _offsetFromSpawn;

        public float LifeTime
        {
            get => _lifeTime;
            set
            {
                _lifeTime = value;
            }
        }

        public float TimeElapsed
        {
            get => _timeElapsed;
            set
            {
                _timeElapsed = value;
            }
        }

        public int SpriteLayerNum
        {
            get => (int)_spriteLayerNum;
            set
            {
                _spriteLayerNum = value;
            }
        }

        public int Id { get; private set; }

        public Texture2D Texture { get; private set; }

        public bool Active { get; private set; } = true;

        public SimulatorProjectile(int projectileId, Vector2 initialVelocity, float lifeTime, string path)
        {
            _currentActionBlocks = new();
            CurrentVelocity = initialVelocity;
            LifeTime = lifeTime;
            Id = projectileId;
            _texturePath = path;
            _spriteCut = WorkshopValues.ProjectileSpriteCut;
            LoadVisuals(true); //TEMP SOLUTION

            _silhouette = SpriteSilhouette.Get(path, _spriteCut);
            // Launched facing side first, with the chosen spin.
            _currentRotation = VelocityScreenAngle - Facing;
            _spin = WorkshopValues.LaunchSpin;
        }

        public void AI(float deltaTime)
        {
            if (_isMorphing)
            {
                DisplayScale = MathHelper.Lerp(DisplayScale, 1f, 0.2f);
                if (DisplayScale >= 0.95f)
                {
                    DisplayScale = 1f;
                    _isMorphing = false;
                }
            }
            TimeElapsed += deltaTime;

            AdvanceAnimation();

            FetchNextBlock();

            if (_currentActionBlocks != null && _currentActionBlocks.Count > 0)
            {
                foreach (ActionBlock block in _currentActionBlocks)
                {
                    block.ExecuteBehavior(this);

                    if (block is InstantActionBlock)
                    {
                        _consumedBlocks.Add(block);
                    }
                    else if (block is TimedActionBlock timedBlock)
                    {
                        if (TimeElapsed >= timedBlock.StartTime + timedBlock.Duration)
                        {
                            _consumedBlocks.Add(timedBlock);
                        }
                    }
                }

                CleanUpBlocks();

                // A block owns the velocity, but the body keeps turning in the airflow (unless frozen).
                if (UsesRigidBody && DynamicRotation)
                {
                    StepRigidBody(applyLinear: false);
                }
            }
            else
            {
                DynamicRotation = true;

                if (UsesRigidBody)
                {
                    StepRigidBody(applyLinear: true);
                }
                else
                {
                    float currentFallingSpeed = CurrentVelocity.Y;

                    CurrentVelocity *= WorkshopValues.AirDrag;

                    _currentVelocity.Y = currentFallingSpeed - WorkshopValues.Gravity;
                }
            }

            _offsetFromSpawn += CurrentVelocity;

            // --- Commented-out / temporary code ---
            // (was at the end of the "no active blocks" else-branch)
            //if (CurrentVelocity.LengthSquared() < 0.01f)
            //{
            //    CurrentVelocity = Vector2.Zero;
            //}
        }

        /// <summary>Runs one <see cref="RigidBodyPhysics"/> tick, converting the simulation's Y-up velocity to screen space and back.</summary>
        private void StepRigidBody(bool applyLinear)
        {
            Vector2 screenVelocity = new Vector2(_currentVelocity.X, -_currentVelocity.Y);
            Vector2 centerOfMass = WorkshopValues.CenterOfMass * new Vector2(_silhouette.FrameWidth, _silhouette.FrameHeight);

            RigidBodyPhysics.Step(
                ref screenVelocity, ref _currentRotation, ref _spin,
                _silhouette, centerOfMass,
                WorkshopValues.Gravity, WorkshopValues.AirDrag, WorkshopValues.BodyWeight, WorkshopValues.BodyStability,
                applyLinear);

            _currentVelocity = new Vector2(screenVelocity.X, -screenVelocity.Y);
        }

        public void Kill()
        {
            Active = false;
        }

        /// <summary>
        /// The part of <see cref="Texture"/> to draw this tick: the current animation frame of the user's sprite,
        /// or the whole texture (single frame, or a vanilla projectile texture after a transform).
        /// </summary>
        public Rectangle SourceRectangle
        {
            get
            {
                SpriteSheetCut cut = ActiveCut;
                return cut != null ? cut.Frames[_frameIndex % cut.FrameCount] : new Rectangle(0, 0, Texture.Width, Texture.Height);
            }
        }

        /// <summary>The cut to animate with, or null when frames don't apply (no cut, single frame, vanilla texture, or a cut made for a different image size).</summary>
        private SpriteSheetCut ActiveCut =>
            _usesCustomTexture && _spriteCut != null && _spriteCut.IsAnimated
            && _spriteCut.SheetWidth == Texture.Width && _spriteCut.SheetHeight == Texture.Height
                ? _spriteCut
                : null;

        /// <summary>
        /// Called once per AI tick (the previewer's fixed 1/60 s step). Same rule as the generated code:
        /// if (++frameCounter &gt;= ticksPerFrame) { frameCounter = 0; frame = (frame + 1) % frameCount; }
        /// </summary>
        private void AdvanceAnimation()
        {
            SpriteSheetCut cut = ActiveCut;
            if (cut == null)
                return;

            if (++_frameTickCounter >= WorkshopValues.ProjectileFrameTicks)
            {
                _frameTickCounter = 0;
                _frameIndex = (_frameIndex + 1) % cut.FrameCount;
            }
        }

        public void ChangeProjectileType(int newProjectileId)
        {
            Id = newProjectileId;
            LoadVisuals(false);

            DisplayScale = 0.3f;
            _isMorphing = true;
        }

        private void LoadVisuals(bool customTexture)
        {
            if (customTexture)
            {
                if (!string.IsNullOrEmpty(_texturePath) && System.IO.File.Exists(_texturePath))
                {
                    using (System.IO.FileStream stream = System.IO.File.OpenRead(_texturePath))
                    {
                        Texture = Texture2D.FromStream(Terraria.Main.graphics.GraphicsDevice, stream);
                    }
                    _usesCustomTexture = true;
                }
            }
            else
            {
                Main.instance.LoadProjectile(Id);
                Texture = TextureAssets.Projectile[Id].Value;
                _usesCustomTexture = false;
            }
        }

        private void FetchNextBlock()
        {
            if (WorkshopValues.SelectedActionBlocks.Count == 0)
            {
                return;
            }
            foreach (ActionBlock block in WorkshopValues.SelectedActionBlocks)
            {
                if (TimeElapsed >= block.StartTime && !_currentActionBlocks.Contains(block) && !_consumedBlocks.Contains(block))
                {
                    _currentActionBlocks.Add(block);
                }
            }

            return;
        }

        private void CleanUpBlocks()
        {
            foreach (ActionBlock block in _consumedBlocks)
            {
                _currentActionBlocks.Remove(block);
            }
        }
    }
}
