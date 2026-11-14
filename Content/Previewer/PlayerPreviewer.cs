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
using ZensLiveWorkshop.Content.Items;
using ZensLiveWorkshop.Content.UI;
using ZensLiveWorkshop.Content.UI.BlockPicker;
using ZensLiveWorkshop.Content.Utilities;
using ZensLiveWorkshop.Content.Workshop;

namespace ZensLiveWorkshop.Content.Previewer
{
    /// <summary>
    /// The UI for the player previewer. All the rendering for the projectile, the weapon and the player happen here in the drawSelf() method.
    /// </summary>
    internal class PlayerPreviewer : UIElement
    {
        private const float FixedTimeStep = 1f / 60f;

        /// <summary>The menu's particles and screen shake (vanilla dust and the camera only exist in a world), stepped with the projectiles.</summary>
        private readonly PreviewEffects _effects = new PreviewEffects();
        /// <summary>The child projectiles (Wave Block rings), stepped and drawn with the projectiles; they outlive their parent.</summary>
        private readonly PreviewChildren _children = new PreviewChildren();
        /// <summary>The blocks' world in the menu (IBehaviorWorld): given to every projectile, writes into <see cref="_effects"/>.</summary>
        private readonly PreviewWorld _world;
        /// <summary>This frame's shake, in screen pixels: added to everything the simulation draws (not to the collision box).</summary>
        private Vector2 _shakeScreenOffset;
        private readonly ZensLiveWorkshop _myModInstance = ModContent.GetInstance<ZensLiveWorkshop>();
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
        private Vector2 _projectileSpawnPoint;
        private Vector2 _playerStartingPosition = new();
        private Rectangle _previewerArea;
        private ActionBlockButton _currentActionBlock = null;
        private int _currentActionBlockIndex = -1;

        public PlayerPreviewer()
        {
            _world = new PreviewWorld(_effects, _children);
            Width.Set(0, 1f);
            Height.Set(0, 1f);
            SetPadding(40f);
            UseImmediateMode = true;

            PreviewerControlPanel previewerController = UIFactory.Create<PreviewerControlPanel>(Dim.Pct(0.15f), Dim.Fill()).WithAlign(1f, 0f);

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
            _previewerArea = ClipBottomToVisible(GetDimensions().ToRectangle());
        }

        /// <summary>
        /// <paramref name="area"/> with its bottom raised to the lowest edge that is still drawn: the previewer sits
        /// in a ResizeableSlidePanel that slides down behind its frame, and any ancestor with OverflowHidden cuts off
        /// what is below its inner rectangle. Used for the player's floor and the collision box, so the player and
        /// the floor stay visible however far the previewer is slid down. The top is left alone (never clipped).
        /// UNVERIFIED: assumes OverflowHidden clips to the ancestor's inner rectangle (see the ui-clip-viewport pattern).
        /// </summary>
        private Rectangle ClipBottomToVisible(Rectangle area)
        {
            int visibleBottom = area.Bottom;
            for (UIElement ancestor = Parent; ancestor != null; ancestor = ancestor.Parent)
            {
                if (ancestor.OverflowHidden)
                {
                    visibleBottom = Math.Min(visibleBottom, ancestor.GetInnerDimensions().ToRectangle().Bottom);
                }
            }

            // Fully hidden: an empty area at the top instead of a negative height.
            area.Height = Math.Max(0, visibleBottom - area.Top);
            return area;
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
                // The shooting angle is set Y up (counter-clockwise on screen); the simulation is Y down.
                SimulatorProjectile currentProj = new(UserDirection.ToScreen(WorkshopValues.PreviewerShootingAngle), WorkshopValues.Lifetime, _world);
                currentProj.Velocity *= WorkshopValues.SpeedMultiplier;
                _displayProjectiles.Add(currentProj);
            }

            // The previewer box is the collision box. It is read every frame (not cached) because the box can be
            // moved, resized or zoomed while projectiles are in flight.
            _previewerArea = ClipBottomToVisible(GetDimensions().ToRectangle());
            ToSimulationBounds(_previewerArea, out Vector2 collisionMin, out Vector2 collisionMax);
            // The spawn point is the player's top-left corner (see DrawPlayerSwinging): its center is half its size
            // to the right and down.
            Vector2 ownerCenter = _previewPlayer.Size * new Vector2(0.5f, 0.5f);
            // The cursor for Cursor-target blocks (Homing, Magnet, Orbit): the mouse in simulation space, the inverse of
            // ToScreenPosition (the shake offset is drawing only, so it is left out, like for the collision box).
            _world.Cursor = (Main.MouseScreen - _projectileSpawnPoint) / _zoom;
            // "Holding the use button" in the menu: the left mouse button (Main.mouseLeft, as the UI widgets read it) held
            // over the previewer box.
            _world.UseButtonHeld = Main.mouseLeft && _previewerArea.Contains(Main.mouseX, Main.mouseY);
            foreach (SimulatorProjectile proj in _displayProjectiles)
            {
                proj.SetCollisionBounds(collisionMin, collisionMax);
                proj.SetOwnerCenter(ownerCenter);
            }

            _accumulatedTime += deltaTime;

            while (_accumulatedTime >= FixedTimeStep)
            {
                foreach (SimulatorProjectile proj in _displayProjectiles)
                {
                    proj.AI();
                }
                _children.Step();
                _effects.Step();
                _accumulatedTime -= FixedTimeStep;
            }

            // The shake moves the camera by the offset, so the picture moves the other way (PunchCameraModifier), seen
            // from the player (the menu's camera stand-in).
            _shakeScreenOffset = -_effects.ShakeOffset(ownerCenter) * _zoom;
            _effects.DrawParticles(spriteBatch, DrawPosition, _zoom, _previewerArea);
            // Children (Wave rings) behind the projectiles, culled and cropped to the box.
            _children.Draw(spriteBatch, DrawPosition, _zoom, _previewerArea);

            foreach (SimulatorProjectile proj in _displayProjectiles)
            {
                Texture2D arrowTexture = proj.Texture;
                if (arrowTexture == null)
                    continue;

                // 2. Current animation frame (the whole texture when the sprite isn't cut into frames)
                Rectangle sourceRectangle = proj.SourceRectangle;

                // 3. Pivot on the center of mass (the middle of the frame unless the user moved it)
                Vector2 origin = proj.DrawOrigin;

                spriteBatch.Draw(
                    arrowTexture,
                    DrawPosition(proj.Center),
                    sourceRectangle,
                    Color.Azure,
                    proj.CurrentAdjustedRotation,
                    origin,
                    _zoom,
                    SpriteEffects.None,
                    0f
                );
            }

            // Debug view: the collision box, centred on Center like the collision with the box (SimulatorProjectile.HandleImpact).
            if (WorkshopValues.ShowDamageArea)
            {
                _effects.Flashes.Draw(spriteBatch, DrawPosition, _zoom);
                _children.DrawDamageBands(spriteBatch, DrawPosition, _zoom);
                foreach (SimulatorProjectile proj in _displayProjectiles)
                {
                    if (proj.Active)
                        DamageAreaOverlay.Draw(spriteBatch, DrawPosition(proj.Center), proj.SplashRadius * _zoom);
                }
            }

            if (WorkshopValues.ShowHitboxes)
            {
                foreach (SimulatorProjectile proj in _displayProjectiles)
                {
                    HitboxOverlay.Draw(spriteBatch,
                        HitboxOverlay.CenteredOn(DrawPosition(proj.Center), proj.Hitbox.Width * _zoom, proj.Hitbox.Height * _zoom));
                }
            }

            for (int i = _displayProjectiles.Count - 1; i >= 0; i--)
            {
                SimulatorProjectile currentProj = _displayProjectiles[i];
                Vector2 projPos = ToScreenPosition(currentProj.Center);

                // Safety net only: the box edges are solid, so a projectile is outside only if the box shrank or
                // moved under it, or a very fast bounce overshot the opposite edge in one tick.
                if (projPos.X < _previewerArea.Left ||
                    projPos.X > _previewerArea.Right ||
                    projPos.Y < _previewerArea.Top ||
                    projPos.Y > _previewerArea.Bottom
                    )
                {
                    _displayProjectiles.RemoveAt(i);
                }
                else if (!currentProj.Active)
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

        /// <summary>
        /// Converts a projectile's offset from its spawn point (unzoomed, Y down like the screen) to a screen position.
        /// Uses the spawn point of the current frame, so projectiles follow the previewer when it moves.
        /// </summary>
        private Vector2 ToScreenPosition(Vector2 offsetFromSpawn)
        {
            return _projectileSpawnPoint + offsetFromSpawn * _zoom;
        }

        /// <summary>Where a simulation position is drawn: <see cref="ToScreenPosition"/> plus this frame's screen shake (drawing only, never collision).</summary>
        private Vector2 DrawPosition(Vector2 offsetFromSpawn) => ToScreenPosition(offsetFromSpawn) + _shakeScreenOffset;

        /// <summary>
        /// Inverse of <see cref="ToScreenPosition"/> for a screen rectangle: its top-left (min) and bottom-right (max)
        /// corners as offsets from the spawn point, unzoomed, Y down.
        /// </summary>
        private void ToSimulationBounds(Rectangle screenArea, out Vector2 min, out Vector2 max)
        {
            min = new Vector2(
                (screenArea.Left - _projectileSpawnPoint.X) / _zoom,
                (screenArea.Top - _projectileSpawnPoint.Y) / _zoom);
            max = new Vector2(
                (screenArea.Right - _projectileSpawnPoint.X) / _zoom,
                (screenArea.Bottom - _projectileSpawnPoint.Y) / _zoom);
        }

        private void DrawPlayerSwinging(SpriteBatch spriteBatch)
        {
            var myModInstance = ModContent.GetInstance<ZensLiveWorkshop>();

            // The floor follows the visible bottom edge when the previewer is slid down, so the player stays in view.
            Rectangle panelRect = ClipBottomToVisible(GetInnerDimensions().ToRectangle());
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

            // The Stats panel's use time and size, as the in-world weapon and the generated item use them (Item.useTime /
            // useAnimation / scale). UNVERIFIED: that the player drawing scales the swung sprite by Item.scale here.
            _previewSword.useAnimation = WorkshopValues.SwingInterval;
            _previewSword.useTime = WorkshopValues.SwingInterval;
            _previewSword.scale = WorkshopValues.CurrentWeapon.Scale;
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
                _previewPlayer.position + Main.screenPosition + _shakeScreenOffset,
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
            _projectileSpawnPoint = scaledPlayerPosition;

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
    }
}
