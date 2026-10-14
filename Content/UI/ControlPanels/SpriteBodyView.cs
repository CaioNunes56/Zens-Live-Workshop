using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using System;
using System.IO;
using Terraria;
using Terraria.GameContent;
using Terraria.ModLoader;
using Terraria.UI;
using ZensLiveWorkshop.Content.UI.Components;
using ZensLiveWorkshop.Content.Utilities;
using ZensLiveWorkshop.Content.Workshop;

namespace ZensLiveWorkshop.Content.UI.ControlPanels
{
    /// <summary>
    /// Shows the first frame of the projectile sprite with its physics handles:
    /// the center of mass (drag the square), the facing arrow (drag its tip) and, with rigid-body physics,
    /// the center of the opaque area (read-only). Edits go straight to <see cref="WorkshopValues"/>.
    /// Uses the ui-texture-fit-overlay and ui-drag-handle patterns (both DRAFT).
    /// </summary>
    internal class SpriteBodyView : UIElement
    {
        public static readonly Color CenterOfMassColor = new Color(255, 165, 0);
        public static readonly Color FacingColor = new Color(0, 220, 255);
        public static readonly Color AreaCenterColor = new Color(110, 255, 110);

        private static readonly Color BackdropColor = Color.Black * 0.5f;
        private const float HandleSize = 8f;
        private const float AreaMarkerSize = 6f;
        private const float LineThickness = 2f;
        /// <summary>Facing arrow length as a fraction of the drawn sprite's smaller side (but at least <see cref="MinArrowLength"/>).</summary>
        private const float ArrowLengthFraction = 0.45f;
        private const float MinArrowLength = 24f;
        /// <summary>How close (px) a press must be to the arrow tip to grab it instead of the center of mass.</summary>
        private const float TipGrabRadius = 10f;
        /// <summary>The facing snaps to the nearest 45° when within this many radians (about 5°).</summary>
        private const float FacingSnap = 0.09f;

        /// <summary>One texture shared by every instance (the panel is rebuilt on each menu switch), replaced when the path changes.</summary>
        private static string _texturePath;
        private static Texture2D _texture;

        private enum DragTarget
        {
            None,
            CenterOfMass,
            Facing,
        }

        private DragTarget _dragTarget = DragTarget.None;

        public SpriteBodyView()
        {
            OverrideSamplerState = SamplerState.PointClamp;
        }

        public override void LeftMouseDown(UIMouseEvent evt)
        {
            base.LeftMouseDown(evt);

            if (!TryGetLayout(out Rectangle sprite, out Vector2 centerOfMass, out Vector2 arrowTip))
                return;

            Vector2 mouse = Main.MouseScreen;
            if (Vector2.Distance(mouse, arrowTip) <= TipGrabRadius)
            {
                _dragTarget = DragTarget.Facing;
            }
            else
            {
                Rectangle grabArea = sprite;
                grabArea.Inflate((int)HandleSize, (int)HandleSize);
                _dragTarget = grabArea.Contains(mouse.ToPoint()) ? DragTarget.CenterOfMass : DragTarget.None;
            }

            ApplyDrag(sprite, centerOfMass, mouse);
        }

        public override void LeftMouseUp(UIMouseEvent evt)
        {
            base.LeftMouseUp(evt);
            _dragTarget = DragTarget.None;
        }

        public override void Update(GameTime gameTime)
        {
            base.Update(gameTime);

            if (_dragTarget == DragTarget.None)
                return;

            // Safety net: the release may not reach this element.
            if (!Main.mouseLeft)
            {
                _dragTarget = DragTarget.None;
                return;
            }

            if (TryGetLayout(out Rectangle sprite, out Vector2 centerOfMass, out _))
            {
                ApplyDrag(sprite, centerOfMass, Main.MouseScreen);
            }
        }

        private void ApplyDrag(Rectangle sprite, Vector2 centerOfMass, Vector2 mouse)
        {
            switch (_dragTarget)
            {
                case DragTarget.CenterOfMass:
                    WorkshopValues.CenterOfMass = new Vector2(
                        MathHelper.Clamp((mouse.X - sprite.X) / sprite.Width, 0f, 1f),
                        MathHelper.Clamp((mouse.Y - sprite.Y) / sprite.Height, 0f, 1f));
                    break;

                case DragTarget.Facing:
                    Vector2 direction = mouse - centerOfMass;
                    if (direction.LengthSquared() > 9f)
                    {
                        WorkshopValues.SpriteFacing = SnapFacing(MathF.Atan2(direction.Y, direction.X));
                    }
                    break;
            }
        }

        private static float SnapFacing(float angle)
        {
            float snapped = MathF.Round(angle / MathHelper.PiOver4) * MathHelper.PiOver4;
            return MathF.Abs(MathHelper.WrapAngle(angle - snapped)) <= FacingSnap ? MathHelper.WrapAngle(snapped) : angle;
        }

        protected override void DrawSelf(SpriteBatch spriteBatch)
        {
            Rectangle area = GetInnerDimensions().ToRectangle();
            Texture2D pixel = TextureAssets.MagicPixel.Value;
            spriteBatch.Draw(pixel, area, BackdropColor);

            if (!TryGetLayout(out Rectangle sprite, out Vector2 centerOfMass, out Vector2 arrowTip))
                return;

            Texture2D texture = GetTexture(WorkshopValues.RuntimeProjectileTexturePath);
            spriteBatch.Draw(texture, sprite, FirstFrame(texture), Color.White);

            if (WorkshopValues.PhysicsMode == ProjectilePhysicsMode.RigidBody)
            {
                SpriteSilhouette silhouette = SpriteSilhouette.Get(WorkshopValues.RuntimeProjectileTexturePath, WorkshopValues.ProjectileSpriteCut);
                if (silhouette != null)
                {
                    Vector2 areaCenter = new Vector2(
                        sprite.X + silhouette.AreaCentroid.X / silhouette.FrameWidth * sprite.Width,
                        sprite.Y + silhouette.AreaCentroid.Y / silhouette.FrameHeight * sprite.Height);
                    DrawDiamond(spriteBatch, areaCenter, AreaMarkerSize, AreaCenterColor);
                }
            }

            DrawLine(spriteBatch, centerOfMass, arrowTip, FacingColor);
            DrawSquare(spriteBatch, arrowTip, HandleSize, FacingColor);
            DrawSquare(spriteBatch, centerOfMass, HandleSize + 2f, Color.Black);
            DrawSquare(spriteBatch, centerOfMass, HandleSize, CenterOfMassColor);
        }

        /// <summary>Screen positions of the drawn sprite, the center of mass and the facing arrow's tip. False when there is no sprite to show.</summary>
        private bool TryGetLayout(out Rectangle sprite, out Vector2 centerOfMass, out Vector2 arrowTip)
        {
            sprite = Rectangle.Empty;
            centerOfMass = Vector2.Zero;
            arrowTip = Vector2.Zero;

            Texture2D texture = GetTexture(WorkshopValues.RuntimeProjectileTexturePath);
            if (texture == null)
                return false;

            Rectangle frame = FirstFrame(texture);
            sprite = TextureFit.FitInto(GetInnerDimensions().ToRectangle(), frame.Width, frame.Height, out _);
            if (sprite.Width <= 0 || sprite.Height <= 0)
                return false;

            centerOfMass = new Vector2(
                sprite.X + WorkshopValues.CenterOfMass.X * sprite.Width,
                sprite.Y + WorkshopValues.CenterOfMass.Y * sprite.Height);

            float arrowLength = Math.Max(MinArrowLength, Math.Min(sprite.Width, sprite.Height) * ArrowLengthFraction);
            arrowTip = centerOfMass + new Vector2(MathF.Cos(WorkshopValues.SpriteFacing), MathF.Sin(WorkshopValues.SpriteFacing)) * arrowLength;
            return true;
        }

        /// <summary>The frame the physics is measured on: the first one of the cut, or the whole image if the cut doesn't match it.</summary>
        private static Rectangle FirstFrame(Texture2D texture)
        {
            SpriteSheetCut cut = WorkshopValues.ProjectileSpriteCut;
            return cut != null && cut.SheetWidth == texture.Width && cut.SheetHeight == texture.Height
                ? cut.Frames[0]
                : texture.Bounds;
        }

        private static Texture2D GetTexture(string path)
        {
            if (path == _texturePath)
                return _texture;

            _texture?.Dispose();
            _texture = null;
            _texturePath = path;

            if (!string.IsNullOrEmpty(path) && File.Exists(path))
            {
                try
                {
                    _texture = TextureFileLoader.Load(path);
                }
                catch (Exception exception)
                {
                    ModContent.GetInstance<ZensLiveWorkshop>()?.Logger.Warn($"Could not load sprite '{path}': {exception.Message}");
                }
            }
            return _texture;
        }

        private static void DrawSquare(SpriteBatch spriteBatch, Vector2 center, float size, Color color)
        {
            spriteBatch.Draw(TextureAssets.MagicPixel.Value,
                new Rectangle((int)(center.X - size / 2f), (int)(center.Y - size / 2f), (int)size, (int)size), color);
        }

        /// <summary>A square turned 45°. MagicPixel is drawn from a 1x1 source so scale = size in pixels.</summary>
        private static void DrawDiamond(SpriteBatch spriteBatch, Vector2 center, float size, Color color)
        {
            spriteBatch.Draw(TextureAssets.MagicPixel.Value, center, new Rectangle(0, 0, 1, 1), color,
                MathHelper.PiOver4, new Vector2(0.5f, 0.5f), size, SpriteEffects.None, 0f);
        }

        private static void DrawLine(SpriteBatch spriteBatch, Vector2 start, Vector2 end, Color color)
        {
            Vector2 delta = end - start;
            spriteBatch.Draw(TextureAssets.MagicPixel.Value, start, new Rectangle(0, 0, 1, 1), color,
                MathF.Atan2(delta.Y, delta.X), new Vector2(0f, 0.5f), new Vector2(delta.Length(), LineThickness), SpriteEffects.None, 0f);
        }
    }
}
