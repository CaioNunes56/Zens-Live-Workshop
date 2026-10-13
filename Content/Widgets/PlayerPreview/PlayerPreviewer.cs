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
    /// A timer-like class to get DT, since terraria always runs at 60 cycles per second
    /// </summary>
    public static class MenuTimeTracker
    {
        private static readonly Stopwatch _stopwatch = Stopwatch.StartNew();
        private static double _lastTime = 0;

        public static float GetDeltaTime()
        {
            double currentTime = _stopwatch.Elapsed.TotalSeconds;
            float deltaTime = (float)(currentTime - _lastTime);
            _lastTime = currentTime;

            if (deltaTime > 0.1f) deltaTime = 1f / 60f;

            return deltaTime;
        }
    }

    /// <summary>
    /// Used for particles, but i have not implemented particles yet
    /// </summary>
    public struct UISparkleParticle
    {
        public Vector2 Position;
        public Vector2 Velocity;
        public Color Color;
        public float Scale;
        public int Lifetime;
        public int MaxLifetime;
    }

    /// <summary>
    /// Not used yet but will be used to load the projectile in different ways depending on what type (ei. a laser behaves differently than an arrow)
    /// </summary>
    public enum ProjectileType
    {
        Custom = 0,
        HeadDive = 1,
        Beam = 2,
        Spinning = 3,
        Laser = 4,
    }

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

    /// <summary>
    /// The UI for the player previewer. All the rendering for the projectile, the weapon and the player happen here in the drawSelf() method.
    /// </summary>
    internal class PlayerPreviewer : UIElement
    {
        private const float FixedTimeStep = 1f / 60f;

        private readonly List<UISparkleParticle> _uiSparkles = new List<UISparkleParticle>();
        private readonly List<Dust> _localDustClone = new List<Dust>();
        private readonly ZensLiveWorkshop _myModInstance = ModContent.GetInstance<ZensLiveWorkshop>();
        private readonly int _usedProjectile = ProjectileID.ChlorophyteArrow;
        private readonly List<SimulatorProjectile> _displayProjectiles = new List<SimulatorProjectile>();
        private readonly int _swingInterval = WorkshopValues.SwingInterval;
        private float _accumulatedTime = 0f;
        private Player _previewPlayer;
        private float _zoom = 1f;
        private int _uiAnimationTimer = 0;
        private Item _previewSword;
        private int _cycles = 0;
        private Vector2 _collisionBottomRightCorner = new Vector2();
        private bool _multiSprite = false;
        private Vector2 _absolutePlayerPosition;
        private Vector2 _playerStartingPosition = new();
        private Rectangle _previewerArea;
        private ActionBlockButton _currentActionBlock = null;
        private int _currentActionBlockIndex = -1;

        public PlayerPreviewer()
        {
            Width.Set(0, 1f);
            Height.Set(0, 1f);
            SetPadding(40f);
            UseImmediateMode = true;

            PreviewerControlPanel previewerController = UIManager.CreateNewWidget<PreviewerControlPanel>(1f, 0f, 0.15f, 1f);

            Append(previewerController);

            // --- Commented-out / temporary code ---
            ////WorkshopValues.RUNTIME_ITEM.SetDefaults(ItemID.BladeofGrass);
            //WorkshopValues.RUNTIME_ITEM.SetDefaults(ModContent.ItemType<RuntimeItem>());
            //_previewSword = WorkshopValues.RUNTIME_ITEM;
        }

        public override void OnInitialize()
        {
            _previewPlayer = new Player();
            _previewPlayer.isDisplayDollOrInanimate = true;

            _previewPlayer.skinColor = Color.White;
            _previewPlayer.hair = 1;
            _previewPlayer.hairColor = Color.Yellow;

            _previewPlayer.direction = 1;

            // --- Commented-out / temporary code ---
            //previewerArea = GetDimensions().ToRectangle();
            //CalculatedStyle parentDims = Parent.GetInnerDimensions();
            //collisionBottomRightCorner = parentDims.Position() + new Vector2(parentDims.Width, parentDims.Height);
        }

        public override void OnActivate()
        {
            base.OnActivate();
            int targetID = ModContent.ItemType<RuntimeItem>();

            WorkshopValues.RuntimeItem = new Item();

            WorkshopValues.RuntimeItem.SetDefaults(targetID);

            WorkshopValues.RuntimeItem.useStyle = Terraria.ID.ItemUseStyleID.Swing;
            WorkshopValues.RuntimeItem.useAnimation = WorkshopValues.SwingInterval;
            WorkshopValues.RuntimeItem.useTime = WorkshopValues.SwingInterval;

            _previewSword = WorkshopValues.RuntimeItem;

            // --- Commented-out / temporary code ---
            //RuntimeItem item = new RuntimeItem();
            //previewerArea = GetDimensions().ToRectangle();
        }

        public override void Recalculate()
        {
            base.Recalculate();
            _previewerArea = GetDimensions().ToRectangle();
        }

        public override void ScrollWheel(UIScrollWheelEvent evt)
        {
            base.ScrollWheel(evt);
            _zoom += evt.ScrollWheelValue / 1200f;
            _zoom = MathHelper.Clamp(_zoom, 0.5f, 2f);
        }

        protected override void DrawSelf(SpriteBatch spriteBatch)
        {
            float deltaTime = MenuTimeTracker.GetDeltaTime();

            _uiAnimationTimer++;
            if (_uiAnimationTimer >= WorkshopValues.SwingInterval)
            {
                _uiAnimationTimer = 0;
                _cycles++;
            }
            DrawPlayerSwinging(spriteBatch);
            DrawProjectile(spriteBatch, deltaTime);

            // --- Commented-out / temporary code ---

            //PrintLog(spriteBatch, 40, $"TOP{previewerArea.Top}");
            //PrintLog(spriteBatch, 60, $"LEFT{previewerArea.Left}");
            //PrintLog(spriteBatch, 80, $"RIGHT{previewerArea.Right}");
            //PrintLog(spriteBatch, 100, $"BOTTOM{previewerArea.Bottom}");

            //PrintLog(spriteBatch, 0, $"{cycles}");
            //PrintLog(spriteBatch, 30, $"{gravitySlider.Value}");


            //base.DrawSelf(spriteBatch);
            //Microsoft.Xna.Framework.Rectangle rect = GetDimensions().ToRectangle();

            //spriteBatch.Draw(Terraria.GameContent.TextureAssets.MagicPixel.Value, previewerArea, Microsoft.Xna.Framework.Color.Red);
        }

        private void DrawProjectile(SpriteBatch spriteBatch, float deltaTime)
        {
            if (_uiAnimationTimer == 0)
            {
                SimulatorProjectile currentProj = new(_usedProjectile, WorkshopValues.PreviewerShootingAngle, _absolutePlayerPosition, WorkshopValues.Lifetime, WorkshopValues.RuntimeProjectileTexturePath);
                currentProj.CurrentVelocity *= WorkshopValues.SpeedMultiplier;
                _displayProjectiles.Add(currentProj);
            }

            _accumulatedTime += deltaTime;

            while (_accumulatedTime >= FixedTimeStep)
            {
                foreach (SimulatorProjectile proj in _displayProjectiles)
                {
                    proj.AI(FixedTimeStep, _zoom);
                }
                _accumulatedTime -= FixedTimeStep;
            }

            foreach (SimulatorProjectile proj in _displayProjectiles)
            {
                Texture2D arrowTexture = proj.Texture;

                // 2. Crop the exact size of the arrow texture
                Rectangle sourceRectangle = new Rectangle(0, 0, arrowTexture.Width, arrowTexture.Height);

                // 3. Pivot exactly in the middle of the texture
                Vector2 origin = new Vector2(arrowTexture.Width / 2f, arrowTexture.Height / 2f);

                spriteBatch.Draw(
                    arrowTexture,
                    proj.CurrentDrawPosition,
                    sourceRectangle,
                    Color.Azure,
                    proj.CurrentAdjustedRotation,
                    origin,
                    proj.DisplayScale * _zoom,
                    SpriteEffects.None,
                    0f
                );
            }

            for (int i = _displayProjectiles.Count - 1; i >= 0; i--)
            {
                SimulatorProjectile currentProj = _displayProjectiles[i];
                Vector2 projPos = currentProj.CurrentDrawPosition;

                if (projPos.X < _previewerArea.Left ||
                    projPos.X > _previewerArea.Right ||
                    projPos.Y < _previewerArea.Top ||
                    projPos.Y > _previewerArea.Bottom
                    )
                {
                    _displayProjectiles.RemoveAt(i);
                }
                else if (currentProj.TimeElapsed >= currentProj.LifeTime || !currentProj.Active)
                {
                    _displayProjectiles.RemoveAt(i);
                }
            }

            // --- Commented-out / temporary code ---
            // (first two were at the top of the method; "scale" was before spriteBatch.Draw; PrintLog was in the removal loop)
            //Main.instance.LoadProjectile(usedProjectile);
            //Texture2D arrowTexture = TextureAssets.Projectile[usedProjectile].Value;
            //float scale = 1f;
            //PrintLog(spriteBatch, 120, currentProj.CurrentDrawPosition.ToString());
        }

        private void DrawPlayerSwinging(SpriteBatch spriteBatch)
        {
            var myModInstance = ModContent.GetInstance<ZensLiveWorkshop>();

            CalculatedStyle dimensions = GetInnerDimensions();
            Rectangle panelRect = dimensions.ToRectangle();
            _playerStartingPosition.Y = panelRect.Bottom;

            if (WorkshopValues.PlayerModelPosition == PlayerModelPosition.Center)
            {
                _playerStartingPosition.X = panelRect.Center.X;
            }
            else if (WorkshopValues.PlayerModelPosition == PlayerModelPosition.Right)
            {
                _playerStartingPosition.X = panelRect.Right;
            }
            else if (WorkshopValues.PlayerModelPosition == PlayerModelPosition.Left)
            {
                _playerStartingPosition.X = panelRect.Left;
            }

            if (WorkshopValues.PreviewerShootingAngle.X < 0)
            {
                _previewPlayer.direction = -1;
            }
            else
            {
                _previewPlayer.direction = 1;
            }

            _previewPlayer.itemAnimation = WorkshopValues.SwingInterval - _uiAnimationTimer;
            _previewPlayer.itemAnimationMax = WorkshopValues.SwingInterval;
            _previewPlayer.inventory[_previewPlayer.selectedItem] = _previewSword;
            _previewPlayer.selectedItem = 0;

            _previewPlayer.velocity = Vector2.Zero; // Prevent internal physics accumulation

            _previewPlayer.ItemCheck();
            _previewPlayer.PlayerFrame();

            _previewPlayer.position = _playerStartingPosition - new Vector2(0, _previewPlayer.height);

            _previewPlayer.itemLocation = _previewPlayer.MountedCenter + new Vector2(_previewPlayer.direction * 6, 2);

            // 5. Draw the player using the world space vector
            Main.PlayerRenderer.DrawPlayer(
                Main.Camera,
                _previewPlayer,
                _previewPlayer.position + Main.screenPosition,
                _previewPlayer.fullRotation,
                _previewPlayer.fullRotationOrigin,
                0f,
                _zoom
            );

            // 1. Find the unscaled origin point (the feet)
            Vector2 unscaledFeet = _previewPlayer.position + _previewPlayer.Size * new Vector2(0.5f, 1f);

            // 2. Calculate the new scaled dimensions of the player
            Vector2 scaledSize = _previewPlayer.Size * _zoom;

            // 3. Extrapolate back to the new top-left corner from the feet anchor
            Vector2 scaledPlayerPosition = unscaledFeet - scaledSize * new Vector2(0.5f, 1f);

            // If you want it to spawn at the center of the scaled player:
            Vector2 scaledCenter = scaledPlayerPosition + (scaledSize * 0.5f);

            // If you want it to spawn at the top-left corner of the scaled player:
            _absolutePlayerPosition = scaledPlayerPosition;

            // --- Commented-out / temporary code ---
            // (first line was right before DrawPlayer)

            //PrintLog(spriteBatch, 0, $"Player Position: {previewPlayer.position}");

            //PrintLog(spriteBatch, 20, $"Absolute Position: {absolutePlayerPosition}");

            //PrintLog(spriteBatch, 30, $"PreviwerPos: {WorkshopValues.PLAYER_MODEL_POSITION}");




            //PrintLog(spriteBatch, 50, $"{WorkshopValues.LIFETIME}");
            //PrintLog(spriteBatch, 30, WorkshopValues.TempLog2);

            //int counter = 0;
            //foreach (var block in ActionBlockLoader.GetTemplates())
            //{
            //    counter++;
            //    PrintLog(spriteBatch, 50 + counter * 10, block.ToString());
            //}

            //spriteBatch.Draw(TextureAssets.MagicPixel.Value, previewerArea, Color.White );
        }

        private void PrintLog(SpriteBatch spriteBatch, int offset, string text)
        {
            CalculatedStyle dimensions = GetInnerDimensions();
            Vector2 textPosition = dimensions.Center();

            Vector2 textSize = FontAssets.MouseText.Value.MeasureString(text);
            Vector2 centeredOrigin = textSize / 2f;

            Utils.DrawBorderStringFourWay(
               spriteBatch,
               FontAssets.MouseText.Value,
                text,
               textPosition.X,
               textPosition.Y + offset,
               Color.LimeGreen,
               Color.Black,
               centeredOrigin,
               1f
            );
        }

        // --- Commented-out / temporary code ---

        //public override void Draw(SpriteBatch spriteBatch)
        //{
        //    Rectangle rect = GetDimensions().ToRectangle();

        //    spriteBatch.Draw(Terraria.GameContent.TextureAssets.MagicPixel.Value, rect, Microsoft.Xna.Framework.Color.Red);
        //}

        //private void DrawDust(SpriteBatch spriteBatch)
        //{
        //    for (int d = localDustClone.Count - 1; d >= 0; d--)
        //    {
        //        Dust previewDust = localDustClone[d];

        //        if (!previewDust.active || previewDust.scale <= 0f)
        //        {
        //            localDustClone.RemoveAt(d);
        //            continue;
        //        }

        //        previewDust.position += previewDust.velocity;
        //        previewDust.velocity *= 0.98f;        // drag/friction
        //        previewDust.rotation += previewDust.velocity.X * 0.1f;
        //        previewDust.scale -= 0.01f;           // fade out over time
        //        if (!previewDust.noGravity)
        //            previewDust.velocity.Y += 0.1f;   // gravity

        //        Texture2D dustTexture = TextureAssets.Dust.Value;

        //        // Calculate the exact source rectangle layout block from the master sheet
        //        // Vanilla formulas rely on dust frame properties to extract the 10x10 window
        //        Rectangle sourceRect = previewDust.frame;

        //        // Force full brightness if UI context has zero environmental map light data
        //        Color drawColor = previewDust.noLight ? Color.White : previewDust.GetAlpha(Lighting.GetColor((int)(previewDust.position.X / 16f), (int)(previewDust.position.Y / 16f)));

        //        // Account for any alpha channels attached to the dust instance
        //        drawColor *= (255 - previewDust.alpha) / 255f;

        //        // Translate world positioning down to the screen projection canvas layer
        //        Vector2 screenDrawPos = previewDust.position - Main.screenPosition;

        //        // Draw directly to the screen via the open UI spriteBatch layer
        //        Main.spriteBatch.Draw(
        //            dustTexture,
        //            screenDrawPos,
        //            sourceRect,
        //            drawColor,
        //            previewDust.rotation,
        //            new Vector2(4f, 4f), // 4x4 pixel origin offset centers the rotation pivot axis
        //            previewDust.scale,
        //            SpriteEffects.None,
        //            0f
        //        );
        //    }
        //}
    }
}
