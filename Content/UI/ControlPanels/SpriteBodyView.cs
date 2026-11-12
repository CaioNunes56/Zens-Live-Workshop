using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using System;
using System.IO;
using Terraria;
using Terraria.GameContent;
using Terraria.ModLoader;
using Terraria.UI;
using ZensLiveWorkshop.Content.UI.Components;
using ZensLiveWorkshop.Content.UI.Components.Layout;
using ZensLiveWorkshop.Content.Utilities;
using ZensLiveWorkshop.Content.Workshop;

namespace ZensLiveWorkshop.Content.UI.ControlPanels
{
    /// <summary>What <see cref="SpriteBodyView"/> shows over the sprite and lets the user drag.</summary>
    public enum BodyViewMode
    {
        /// <summary>The physics handles: center of mass, facing arrow, area center (rigid body).</summary>
        Physics,
        /// <summary>The collision box: drag it to move it (the center of mass), drag an edge to resize it.</summary>
        Hitbox,
    }

    /// <summary>
    /// Shows the first frame of the projectile sprite with, per <see cref="Mode"/>, either its physics handles
    /// (the center of mass: drag the square; the facing arrow: drag its tip; with rigid-body physics the center of
    /// the opaque area, read-only) or its collision box (<see cref="ProjectileHitbox"/>: drag the box to move the
    /// center of mass it is centred on, drag an edge handle to resize it symmetrically). Edits go straight to
    /// <see cref="WorkshopValues"/>. Uses the ui-texture-fit-overlay and ui-drag-handle patterns (both DRAFT).
    /// </summary>
    internal class SpriteBodyView : UIElement
    {
        public static readonly Color CenterOfMassColor = new Color(255, 165, 0);
        public static readonly Color FacingColor = new Color(0, 220, 255);
        public static readonly Color AreaCenterColor = new Color(110, 255, 110);
        public static readonly Color HitboxColor = new Color(255, 90, 90);

        private static readonly Color BackdropColor = Color.Black * 0.5f;
        private static readonly Color HitboxFillColor = HitboxColor * 0.25f;
        private const float HandleSize = 8f;
        private const float AreaMarkerSize = 6f;
        private const float LineThickness = 2f;
        /// <summary>Facing arrow length as a fraction of the drawn sprite's smaller side (but at least <see cref="MinArrowLength"/>).</summary>
        private const float ArrowLengthFraction = 0.45f;
        private const float MinArrowLength = 24f;
        /// <summary>How close (px) a press must be to a small handle (arrow tip, hitbox edge) to grab it instead of what is under it.</summary>
        private const float HandleGrabRadius = 10f;
        /// <summary>The facing snaps to the nearest 45° when within this many radians (about 5°).</summary>
        private const float FacingSnap = 0.09f;
        /// <summary>The four edges a hitbox handle sits on, in the order they are drawn and hit-tested.</summary>
        private static readonly ResizeEdge[] HitboxEdges = { ResizeEdge.Left, ResizeEdge.Right, ResizeEdge.Top, ResizeEdge.Bottom };

        /// <summary>One texture shared by every instance (the panel is rebuilt on each menu switch), replaced when the path changes.</summary>
        private static string _texturePath;
        private static Texture2D _texture;

        private enum DragTarget
        {
            None,
            CenterOfMass,
            Facing,
            /// <summary>Hitbox mode: the box body; moves the center of mass by the mouse's travel since the press.</summary>
            HitboxMove,
            /// <summary>Hitbox mode: an edge handle (<see cref="_dragEdge"/>); resizes the box about its center.</summary>
            HitboxEdge,
        }

        /// <summary>Screen layout of everything drawn over the sprite, computed from the current values and dimensions.</summary>
        private readonly struct Layout
        {
            /// <summary>Where the frame is drawn.</summary>
            public Rectangle Sprite { get; init; }
            /// <summary>Drawn pixels per frame pixel (TextureFit).</summary>
            public float Scale { get; init; }
            public int FrameWidth { get; init; }
            public int FrameHeight { get; init; }
            public Vector2 CenterOfMass { get; init; }
            public Vector2 ArrowTip { get; init; }
            /// <summary>The effective collision box in frame pixels (custom clamped to the frame, else automatic).</summary>
            public ProjectileHitbox Hitbox { get; init; }
            /// <summary>The collision box on screen, centred on <see cref="CenterOfMass"/>.</summary>
            public Rectangle HitboxArea { get; init; }
        }

        public BodyViewMode Mode { get; set; } = BodyViewMode.Physics;

        private DragTarget _dragTarget = DragTarget.None;
        private ResizeEdge _dragEdge;
        private Vector2 _dragStartMouse;
        private Vector2 _dragStartCenterOfMass;
        private ProjectileHitbox _dragStartHitbox;

        public SpriteBodyView()
        {
            OverrideSamplerState = SamplerState.PointClamp;
        }

        public override void LeftMouseDown(UIMouseEvent evt)
        {
            base.LeftMouseDown(evt);

            if (!TryGetLayout(out Layout layout))
                return;

            Vector2 mouse = Main.MouseScreen;
            _dragStartMouse = mouse;
            _dragStartCenterOfMass = WorkshopValues.CenterOfMass;
            _dragStartHitbox = layout.Hitbox;
            _dragTarget = Mode == BodyViewMode.Hitbox ? PickHitboxTarget(layout, mouse) : PickPhysicsTarget(layout, mouse);

            ApplyDrag(layout, mouse);
        }

        private static DragTarget PickPhysicsTarget(Layout layout, Vector2 mouse)
        {
            if (Vector2.Distance(mouse, layout.ArrowTip) <= HandleGrabRadius)
                return DragTarget.Facing;

            Rectangle grabArea = layout.Sprite;
            grabArea.Inflate((int)HandleSize, (int)HandleSize);
            return grabArea.Contains(mouse.ToPoint()) ? DragTarget.CenterOfMass : DragTarget.None;
        }

        /// <summary>An edge handle wins over the box body, so a thin box can still be resized.</summary>
        private DragTarget PickHitboxTarget(Layout layout, Vector2 mouse)
        {
            foreach (ResizeEdge edge in HitboxEdges)
            {
                if (Vector2.Distance(mouse, EdgeHandlePosition(layout.HitboxArea, edge)) <= HandleGrabRadius)
                {
                    _dragEdge = edge;
                    return DragTarget.HitboxEdge;
                }
            }

            Rectangle grabArea = layout.HitboxArea;
            grabArea.Inflate((int)HandleSize, (int)HandleSize);
            return grabArea.Contains(mouse.ToPoint()) ? DragTarget.HitboxMove : DragTarget.None;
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

            if (TryGetLayout(out Layout layout))
            {
                ApplyDrag(layout, Main.MouseScreen);
            }
        }

        private void ApplyDrag(Layout layout, Vector2 mouse)
        {
            Rectangle sprite = layout.Sprite;
            switch (_dragTarget)
            {
                case DragTarget.CenterOfMass:
                    WorkshopValues.CenterOfMass = new Vector2(
                        MathHelper.Clamp((mouse.X - sprite.X) / sprite.Width, 0f, 1f),
                        MathHelper.Clamp((mouse.Y - sprite.Y) / sprite.Height, 0f, 1f));
                    break;

                case DragTarget.Facing:
                    Vector2 direction = mouse - layout.CenterOfMass;
                    if (direction.LengthSquared() > 9f)
                    {
                        WorkshopValues.SpriteFacing = SnapFacing(MathF.Atan2(direction.Y, direction.X));
                    }
                    break;

                case DragTarget.HitboxMove:
                    // The box follows the mouse's travel (no jump to the cursor): it is centred on the center of mass, so that moves.
                    Vector2 travel = (mouse - _dragStartMouse) / new Vector2(sprite.Width, sprite.Height);
                    WorkshopValues.CenterOfMass = Vector2.Clamp(_dragStartCenterOfMass + travel, Vector2.Zero, Vector2.One);
                    break;

                case DragTarget.HitboxEdge:
                    WorkshopValues.CustomHitbox = ResizedHitbox(layout, mouse);
                    break;
            }
        }

        /// <summary>
        /// The box after dragging <see cref="_dragEdge"/> to <paramref name="mouse"/>. The dragged edge follows the mouse
        /// and the opposite edge mirrors it, so the box stays centred on the center of mass (ProjectileHitbox's rule);
        /// the result is whole frame pixels, at least ProjectileHitbox.MinSide and at most the frame.
        /// </summary>
        private ProjectileHitbox ResizedHitbox(Layout layout, Vector2 mouse)
        {
            Vector2 travel = (mouse - _dragStartMouse) / layout.Scale;
            int width = _dragStartHitbox.Width;
            int height = _dragStartHitbox.Height;

            switch (_dragEdge)
            {
                case ResizeEdge.Right:
                    width = (int)MathF.Round(_dragStartHitbox.Width + 2f * travel.X);
                    break;
                case ResizeEdge.Left:
                    width = (int)MathF.Round(_dragStartHitbox.Width - 2f * travel.X);
                    break;
                case ResizeEdge.Bottom:
                    height = (int)MathF.Round(_dragStartHitbox.Height + 2f * travel.Y);
                    break;
                case ResizeEdge.Top:
                    height = (int)MathF.Round(_dragStartHitbox.Height - 2f * travel.Y);
                    break;
            }

            return new ProjectileHitbox(width, height).ClampTo(layout.FrameWidth, layout.FrameHeight);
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

            if (!TryGetLayout(out Layout layout))
                return;

            Texture2D texture = GetTexture(WorkshopValues.RuntimeProjectileTexturePath);
            spriteBatch.Draw(texture, layout.Sprite, FirstFrame(texture), Color.White);

            if (Mode == BodyViewMode.Hitbox)
            {
                DrawHitbox(spriteBatch, layout);
            }
            else
            {
                DrawPhysicsHandles(spriteBatch, layout);
            }
        }

        private void DrawPhysicsHandles(SpriteBatch spriteBatch, Layout layout)
        {
            if (WorkshopValues.PhysicsMode == ProjectilePhysicsMode.RigidBody)
            {
                SpriteSilhouette silhouette = SpriteSilhouette.Get(WorkshopValues.RuntimeProjectileTexturePath, WorkshopValues.ProjectileSpriteCut);
                if (silhouette != null)
                {
                    Rectangle sprite = layout.Sprite;
                    Vector2 areaCenter = new Vector2(
                        sprite.X + silhouette.AreaCentroid.X / silhouette.FrameWidth * sprite.Width,
                        sprite.Y + silhouette.AreaCentroid.Y / silhouette.FrameHeight * sprite.Height);
                    DrawDiamond(spriteBatch, areaCenter, AreaMarkerSize, AreaCenterColor);
                }
            }

            DrawLine(spriteBatch, layout.CenterOfMass, layout.ArrowTip, FacingColor);
            DrawSquare(spriteBatch, layout.ArrowTip, HandleSize, FacingColor);
            DrawSquare(spriteBatch, layout.CenterOfMass, HandleSize + 2f, Color.Black);
            DrawSquare(spriteBatch, layout.CenterOfMass, HandleSize, CenterOfMassColor);
        }

        /// <summary>The box (tinted, outlined), its four edge handles (ResizeKnob's colours) and the center of mass it is centred on.</summary>
        private void DrawHitbox(SpriteBatch spriteBatch, Layout layout)
        {
            Rectangle box = layout.HitboxArea;
            spriteBatch.Draw(TextureAssets.MagicPixel.Value, box, HitboxFillColor);
            DrawOutline(spriteBatch, box, HitboxColor);

            foreach (ResizeEdge edge in HitboxEdges)
            {
                bool dragged = _dragTarget == DragTarget.HitboxEdge && _dragEdge == edge;
                DrawSquare(spriteBatch, EdgeHandlePosition(box, edge), HandleSize + 2f, Color.Black);
                DrawSquare(spriteBatch, EdgeHandlePosition(box, edge), HandleSize, dragged ? ResizeKnob.DefaultDragColor : ResizeKnob.DefaultIdleColor);
            }

            DrawSquare(spriteBatch, layout.CenterOfMass, AreaMarkerSize, CenterOfMassColor);
        }

        /// <summary>Middle of one edge of <paramref name="box"/>: where its handle is drawn and grabbed.</summary>
        private static Vector2 EdgeHandlePosition(Rectangle box, ResizeEdge edge)
        {
            float x = edge == ResizeEdge.Left ? box.Left : edge == ResizeEdge.Right ? box.Right : box.Center.X;
            float y = edge == ResizeEdge.Top ? box.Top : edge == ResizeEdge.Bottom ? box.Bottom : box.Center.Y;
            return new Vector2(x, y);
        }

        /// <summary>Screen positions of everything drawn over the sprite. False when there is no sprite to show.</summary>
        private bool TryGetLayout(out Layout layout)
        {
            layout = default;

            Texture2D texture = GetTexture(WorkshopValues.RuntimeProjectileTexturePath);
            if (texture == null)
                return false;

            Rectangle frame = FirstFrame(texture);
            Rectangle sprite = TextureFit.FitInto(GetInnerDimensions().ToRectangle(), frame.Width, frame.Height, out float scale);
            if (sprite.Width <= 0 || sprite.Height <= 0)
                return false;

            Vector2 centerOfMass = new Vector2(
                sprite.X + WorkshopValues.CenterOfMass.X * sprite.Width,
                sprite.Y + WorkshopValues.CenterOfMass.Y * sprite.Height);

            float arrowLength = Math.Max(MinArrowLength, Math.Min(sprite.Width, sprite.Height) * ArrowLengthFraction);
            Vector2 arrowTip = centerOfMass + new Vector2(MathF.Cos(WorkshopValues.SpriteFacing), MathF.Sin(WorkshopValues.SpriteFacing)) * arrowLength;

            // The same box the previewer, the interpreter and the generated code get for this frame.
            ProjectileHitbox hitbox = ProjectileHitbox.ForFrame(WorkshopValues.CustomHitbox, frame.Width, frame.Height);
            float boxWidth = hitbox.Width * scale;
            float boxHeight = hitbox.Height * scale;
            Rectangle hitboxArea = new Rectangle(
                (int)MathF.Round(centerOfMass.X - boxWidth / 2f), (int)MathF.Round(centerOfMass.Y - boxHeight / 2f),
                (int)MathF.Round(boxWidth), (int)MathF.Round(boxHeight));

            layout = new Layout
            {
                Sprite = sprite,
                Scale = scale,
                FrameWidth = frame.Width,
                FrameHeight = frame.Height,
                CenterOfMass = centerOfMass,
                ArrowTip = arrowTip,
                Hitbox = hitbox,
                HitboxArea = hitboxArea,
            };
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

        /// <summary>A rectangle's four sides, <see cref="LineThickness"/> thick, drawn inside its bounds.</summary>
        private static void DrawOutline(SpriteBatch spriteBatch, Rectangle box, Color color)
        {
            Texture2D pixel = TextureAssets.MagicPixel.Value;
            int thickness = (int)LineThickness;
            spriteBatch.Draw(pixel, new Rectangle(box.X, box.Y, box.Width, thickness), color);
            spriteBatch.Draw(pixel, new Rectangle(box.X, box.Bottom - thickness, box.Width, thickness), color);
            spriteBatch.Draw(pixel, new Rectangle(box.X, box.Y, thickness, box.Height), color);
            spriteBatch.Draw(pixel, new Rectangle(box.Right - thickness, box.Y, thickness, box.Height), color);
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
