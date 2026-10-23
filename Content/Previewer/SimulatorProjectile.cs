using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using System;
using System.Collections.Generic;
using System.Linq;
using ZensLiveWorkshop.Content.ActionBlocks;
using ZensLiveWorkshop.Content.Workshop;
using ZensLiveWorkshop.Content.Behavior;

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
        /// <summary>How many times each limited event-to-action link has run for THIS projectile (the generated code keeps one counter field per link).</summary>
        private readonly Dictionary<GraphLink, int> _triggerCounts = new();
        private readonly List<ActionBlock> _currentActionBlocks;
        private Vector2 _offsetFromSpawn;
        private Vector2 _currentVelocity;
        private float _lifeTime;
        private float _timeElapsed = 0;
        private float _currentRotation;
        /// <summary>
        /// The sprite a Transform Block switched to, or null while the projectile shows its own sprite. Its own
        /// sprite's facing and center of mass are read live from WorkshopValues, so editing them moves projectiles in
        /// flight; its image and cut are a snapshot taken at spawn, so a new cut can't break a projectile in flight.
        /// </summary>
        private ProjectileSprite _transformSprite;
        /// <summary>How the current image is cut into frames (null = whole image).</summary>
        private SpriteSheetCut _spriteCut;
        /// <summary>True when <see cref="Texture"/> holds the current sprite (false when its file couldn't be read).</summary>
        private bool _hasTexture;
        private int _frameIndex;
        private int _frameTickCounter;
        /// <summary>Shape of the current sprite (null = no readable sprite, rigid-body physics falls back to Simple).</summary>
        private SpriteSilhouette _silhouette;
        /// <summary>Rigid body: angular velocity in radians per tick (screen space, positive = clockwise).</summary>
        private float _spin;
        /// <summary>Side of the square collision hitbox, centered on the projectile's position (see ProjectileHitbox).</summary>
        private int _hitboxSize;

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
                Vector2 fraction = CenterOfMassFraction;
                return new Vector2(fraction.X * source.Width, fraction.Y * source.Height);
            }
        }

        private bool UsesRigidBody => WorkshopValues.PhysicsMode == ProjectilePhysicsMode.RigidBody && _silhouette != null;

        /// <summary>Direction the current sprite's art points (the generated code keeps one per sprite).</summary>
        private float Facing => _transformSprite?.Facing ?? WorkshopValues.SpriteFacing;

        /// <summary>Center of mass of the current sprite, as a fraction of its frame.</summary>
        private Vector2 CenterOfMassFraction => _transformSprite?.CenterOfMass ?? WorkshopValues.CenterOfMass;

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

        public Texture2D Texture { get; private set; }

        public bool Active { get; private set; } = true;

        /// <summary>
        /// Bottom-left corner of the solid box the projectile lives in (the previewer box), in <see cref="OffsetFromSpawn"/>
        /// units (unzoomed, Y up). Set every frame with <see cref="SetCollisionBounds"/>, since the box can be moved,
        /// resized and zoomed. Every edge acts as a solid tile.
        /// </summary>
        public Vector2 CollisionMin { get; private set; }

        /// <summary>Top-right corner of the collision box, same units as <see cref="CollisionMin"/>.</summary>
        public Vector2 CollisionMax { get; private set; }

        /// <summary>False until the previewer has given the box bounds: no collision before that.</summary>
        public bool HasCollisionBounds { get; private set; }

        /// <summary>
        /// Impact blocks only: the velocity from just before the collision with a box edge changed it, the previewer's
        /// equivalent of OnTileCollide's oldVelocity parameter (<see cref="CurrentVelocity"/> is the velocity after the
        /// collision, like Projectile.velocity in OnTileCollide). Same Y-up convention as <see cref="CurrentVelocity"/>.
        /// </summary>
        public Vector2 ImpactOldVelocity { get; private set; }

        public SimulatorProjectile(Vector2 initialVelocity, float lifeTime)
        {
            _currentActionBlocks = new();
            CurrentVelocity = initialVelocity;
            LifeTime = lifeTime;
            ApplySprite(WorkshopValues.RuntimeProjectileTexturePath, WorkshopValues.ProjectileSpriteCut);
            BehaviorActivity.Report(WorkshopValues.Behavior.Event(GraphEventType.Spawn));

            // Launched facing side first, with the chosen spin.
            _currentRotation = VelocityScreenAngle - Facing;
            _spin = WorkshopValues.LaunchSpin;
        }

        public void AI(float deltaTime)
        {
            // A dead projectile stays in the list until the previewer removes it; it no longer moves.
            if (!Active)
                return;

            TimeElapsed += deltaTime;

            AdvanceAnimation();

            FetchNextBlock();

            if (_currentActionBlocks != null && _currentActionBlocks.Count > 0)
            {
                foreach (ActionBlock block in _currentActionBlocks)
                {
                    block.ExecuteBehavior(this);
                    BehaviorActivity.Report(WorkshopValues.Behavior.LinkInto(block)?.To);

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

            HandleImpact();

            _offsetFromSpawn += CurrentVelocity;

            // Lifetime over: dies like the generated projectile when Projectile.timeLeft runs out (OnKill).
            if (Active && TimeElapsed >= LifeTime)
            {
                Kill();
            }

            // --- Commented-out / temporary code ---
            // (was at the end of the "no active blocks" else-branch)
            //if (CurrentVelocity.LengthSquared() < 0.01f)
            //{
            //    CurrentVelocity = Vector2.Zero;
            //}
        }

        /// <summary>Sets the collision box (see <see cref="CollisionMin"/>). Called by the previewer every frame before <see cref="AI"/>.</summary>
        public void SetCollisionBounds(Vector2 min, Vector2 max)
        {
            CollisionMin = min;
            CollisionMax = max;
            HasCollisionBounds = true;
        }

        /// <summary>
        /// The previewer's version of Terraria's tile collision + ModProjectile.OnTileCollide, with the four edges of
        /// the previewer box as the solid tiles. Like Collision.TileCollision it works per axis: a velocity component
        /// that would carry the hitbox through a wall this tick is cut so the hitbox stops on it (X for the side
        /// walls, Y for floor and ceiling, both in a corner). When that changed the velocity it is an impact: the
        /// impact blocks run (oldVelocity = <see cref="ImpactOldVelocity"/>, the cut velocity in
        /// <see cref="CurrentVelocity"/>) and the projectile dies if any of them returns true. Without impact blocks it
        /// dies, as with tModLoader's default OnTileCollide.
        /// </summary>
        private void HandleImpact()
        {
            if (!HasCollisionBounds)
                return;

            // The hitbox is centered on the draw position: its center can get this close to an edge.
            float halfHitbox = _hitboxSize / 2f;
            Vector2 contactMin = CollisionMin + new Vector2(halfHitbox);
            Vector2 contactMax = CollisionMax - new Vector2(halfHitbox);

            Vector2 oldVelocity = _currentVelocity;
            _currentVelocity.X = ClipToWalls(_offsetFromSpawn.X, _currentVelocity.X, contactMin.X, contactMax.X);
            _currentVelocity.Y = ClipToWalls(_offsetFromSpawn.Y, _currentVelocity.Y, contactMin.Y, contactMax.Y);

            if (_currentVelocity == oldVelocity)
                return;

            ImpactOldVelocity = oldVelocity;
            BehaviorActivity.Report(WorkshopValues.Behavior.Event(GraphEventType.TileImpact));

            // Same rule as the generated OnTileCollide: only impact blocks (Bounce) can keep the projectile alive.
            // It dies if an action that ran voted to kill, or if no impact block ran (none placed, all used up their
            // triggers, or only other actions such as a sound): then tModLoader's default applies.
            bool anyBlockRan = false;
            bool killsProjectile = false;
            foreach (GraphLink link in WorkshopValues.Behavior.ActionLinks(GraphEventType.TileImpact))
            {
                bool despawnNow = false;
                if (link.Limit != null)
                {
                    _triggerCounts.TryGetValue(link, out int triggerCount);
                    if (!link.Limit.TryTrigger(ref triggerCount, out despawnNow))
                        continue;
                    _triggerCounts[link] = triggerCount;
                }

                ActionBlock action = link.Action;
                action.ExecuteBehavior(this);
                BehaviorActivity.Report(link.To);
                if (action is ImpactActionBlock impactAction)
                {
                    anyBlockRan = true;
                    killsProjectile |= impactAction.KillsProjectile;
                }
                killsProjectile |= despawnNow;
            }

            if (killsProjectile || !anyBlockRan)
            {
                Kill();
            }
        }

        /// <summary>
        /// One axis of the collision: the velocity that stops exactly on the wall it is moving towards, or the
        /// velocity unchanged when this tick's move stays inside. Never reverses the direction, so a projectile left
        /// outside the box (the box shrank under it) is stopped on that axis instead of being thrown back in.
        /// </summary>
        private static float ClipToWalls(float position, float velocity, float contactMin, float contactMax)
        {
            if (velocity > 0f && position + velocity > contactMax)
                return Math.Max(0f, contactMax - position);

            if (velocity < 0f && position + velocity < contactMin)
                return Math.Min(0f, contactMin - position);

            return velocity;
        }

        /// <summary>Runs one <see cref="RigidBodyPhysics"/> tick, converting the simulation's Y-up velocity to screen space and back.</summary>
        private void StepRigidBody(bool applyLinear)
        {
            Vector2 screenVelocity = new Vector2(_currentVelocity.X, -_currentVelocity.Y);
            Vector2 centerOfMass = CenterOfMassFraction * new Vector2(_silhouette.FrameWidth, _silhouette.FrameHeight);

            RigidBodyPhysics.Step(
                ref screenVelocity, ref _currentRotation, ref _spin,
                _silhouette, centerOfMass,
                WorkshopValues.Gravity, WorkshopValues.AirDrag, WorkshopValues.BodyWeight, WorkshopValues.BodyStability,
                applyLinear);

            _currentVelocity = new Vector2(screenVelocity.X, -screenVelocity.Y);
        }

        /// <summary>The projectile dies (once): the Death event's actions run, as in the generated OnKill.</summary>
        public void Kill()
        {
            if (!Active)
                return;

            Active = false;
            BehaviorActivity.Report(WorkshopValues.Behavior.Event(GraphEventType.Death));
            foreach (GraphLink link in WorkshopValues.Behavior.ActionLinks(GraphEventType.Death).ToList())
            {
                link.Action.ExecuteBehavior(this);
                BehaviorActivity.Report(link.To);
            }
        }

        /// <summary>
        /// The part of <see cref="Texture"/> to draw this tick: the current animation frame of the current sprite,
        /// or the whole texture (single frame). Empty when there is no texture.
        /// </summary>
        public Rectangle SourceRectangle
        {
            get
            {
                if (!_hasTexture)
                    return Rectangle.Empty;

                SpriteSheetCut cut = ActiveCut;
                return cut != null ? cut.Frames[_frameIndex % cut.FrameCount] : new Rectangle(0, 0, Texture.Width, Texture.Height);
            }
        }

        /// <summary>The cut to animate with, or null when frames don't apply (no texture, no cut, single frame, or a cut made for a different image size).</summary>
        private SpriteSheetCut ActiveCut =>
            _hasTexture && _spriteCut != null && _spriteCut.IsAnimated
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

        /// <summary>
        /// Transform Block: from now on the projectile shows <paramref name="sprite"/>, with its frames, hitbox, shape
        /// (rigid body) and facing. Same as the generated SetSprite: animation restarts at frame 0 and the hitbox is
        /// resized around the same center. Nothing happens when the sprite's file can't be read.
        /// </summary>
        public void SwitchSprite(ProjectileSprite sprite)
        {
            if (sprite == null || !sprite.FileExists)
                return;

            _transformSprite = sprite;
            ApplySprite(sprite.TexturePath, sprite.Cut);
            KeepHitboxInsideBounds();
        }

        /// <summary>Loads the image, cut, shape and hitbox of a sprite, and restarts its animation.</summary>
        private void ApplySprite(string texturePath, SpriteSheetCut cut)
        {
            Texture = PreviewTextureCache.Get(texturePath);
            _hasTexture = Texture != null;
            _spriteCut = cut;
            _frameIndex = 0;
            _frameTickCounter = 0;
            _silhouette = SpriteSilhouette.Get(texturePath, cut);

            // Same rule as the generated Projectile.width/height (ProjectileHitbox): from the drawn frame.
            Rectangle frame = SourceRectangle;
            _hitboxSize = _hasTexture ? ProjectileHitbox.SizeForFrame(frame.Width, frame.Height) : ProjectileHitbox.DefaultSize;
        }

        /// <summary>
        /// After the hitbox grew, a projectile close to an edge would overlap it, and the collision (which never
        /// reverses a move) could no longer separate them, so it is moved back inside. Previewer only: see the
        /// code-generation pattern for what happens in-game.
        /// </summary>
        private void KeepHitboxInsideBounds()
        {
            if (!HasCollisionBounds)
                return;

            float halfHitbox = _hitboxSize / 2f;
            Vector2 contactMin = CollisionMin + new Vector2(halfHitbox);
            Vector2 contactMax = CollisionMax - new Vector2(halfHitbox);
            if (contactMin.X > contactMax.X || contactMin.Y > contactMax.Y)
                return;

            _offsetFromSpawn = Vector2.Clamp(_offsetFromSpawn, contactMin, contactMax);
        }

        private void FetchNextBlock()
        {
            // The timeline (Spawn event) actions; actions on other events only run from their event (HandleImpact).
            foreach (ActionBlock block in WorkshopValues.Behavior.Actions(GraphEventType.Spawn))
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
