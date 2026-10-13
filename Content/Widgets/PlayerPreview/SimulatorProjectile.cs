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
using ZensLiveWorkshop.Content.DataControl;
using ZensLiveWorkshop.Content.Items;
using ZensLiveWorkshop.Content.LogicElements.ActionBlock;
using ZensLiveWorkshop.Content.UIComponents.ActionBlocks;
using ZensLiveWorkshop.Content.Widgets.ControlPanels;

namespace ZensLiveWorkshop.Content.Widgets.PlayerPreview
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
        private Vector2 _currentDrawPosition;
        private Vector2 _currentVelocity;
        private float _lifeTime;
        private float _timeElapsed = 0;
        private float _spriteLayerNum = 0;
        private float _currentRotation;
        private bool _isMorphing = false;

        public float DisplayScale { get; private set; } = 1f;

        public float CurrentAdjustedRotation
        {
            get
            {
                _currentRotation = DynamicRotation ? MathF.Atan2(-CurrentVelocity.Y, CurrentVelocity.X) + MathHelper.PiOver2 : _currentRotation;
                return _currentRotation;
            }
        }

        public Vector2 CurrentVelocity
        {
            get => _currentVelocity;
            set
            {
                _currentVelocity = value;
            }
        }

        public Vector2 CurrentDrawPosition
        {
            get => _currentDrawPosition;
            set
            {
                _currentDrawPosition = value;
            }
        }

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

        public SimulatorProjectile(int projectileId, Vector2 initialVelocity, Vector2 initPosition, float lifeTime, string path)
        {
            _currentActionBlocks = new();
            CurrentVelocity = initialVelocity;
            CurrentDrawPosition = initPosition;
            LifeTime = lifeTime;
            Id = projectileId;
            _texturePath = path;
            LoadVisuals(true); //TEMP SOLUTION
        }

        public void AI(float deltaTime, float zoom)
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
            }
            else
            {
                DynamicRotation = true;

                float currentFallingSpeed = CurrentVelocity.Y;

                CurrentVelocity *= WorkshopValues.AirDrag;

                _currentVelocity.Y = currentFallingSpeed - WorkshopValues.Gravity;
            }

            _currentDrawPosition.X += CurrentVelocity.X * zoom;

            _currentDrawPosition.Y -= CurrentVelocity.Y * zoom;

            // --- Commented-out / temporary code ---
            // (was at the end of the "no active blocks" else-branch)
            //if (CurrentVelocity.LengthSquared() < 0.01f)
            //{
            //    CurrentVelocity = Vector2.Zero;
            //}
        }

        public void Kill()
        {
            Active = false;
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
                }
            }
            else
            {
                Main.instance.LoadProjectile(Id);
                Texture = TextureAssets.Projectile[Id].Value;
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
