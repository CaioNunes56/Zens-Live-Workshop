using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.GameContent;
using Terraria.UI;
using ZensLiveWorkshop.Content.Parameters;
using ZensLiveWorkshop.Content.Parameters.Automation;
using ZensLiveWorkshop.Content.UI.ControlPanels;
using ZensLiveWorkshop.Content.Workshop;

namespace ZensLiveWorkshop.Content.UI.Timeline
{
    /// <summary>
    /// The curve of an automation lane: the lane's <see cref="AutomationCurve.PointCount"/> points over the lifetime
    /// (left = 0 s, right = the lifetime, inset by <see cref="BehaviourPanelLayout.TrackPadding"/> like the block lanes'
    /// scale, so the same time sits at the same x), bottom = the parameter's minimum, top = its maximum, joined by
    /// straight lines, over a faint grid (the scale's labelled ticks, the middle level).
    /// <para>Drag a point (pattern ui-drag-handle: the delta since mouse-down applied to the point's start position):
    /// up / down changes its level, sideways its time, never past its neighbours (<see cref="AutomationCurve.MovePoint"/>);
    /// the first and last only move up / down. The lane is edited in place, so the previewer follows at once. Hovering or
    /// dragging a point shows its time and value. A press only starts dragging once the mouse moved
    /// <see cref="BehaviourPanelLayout.DragThresholdPixels"/> (pattern ui-double-click), so clicks and double-clicks never
    /// move the point; a double-click on a point raises <see cref="PointEditRequested"/> (its exact numbers).</para>
    /// </summary>
    internal class AutomationCurveTrack : UIElement
    {
        private const string PointHoverFormat = "{0}: {1}\n{2}";

        private static readonly Color LineColor = Color.Gold;
        private static readonly Color PointColor = Color.White;
        private static readonly Color ActivePointColor = Color.Gold;
        private static readonly Color GridColor = Color.White;

        private readonly AutomationTarget _target;
        private readonly float _lifetimeSeconds;

        /// <summary>The point pressed (-1 = none); it moves only once <see cref="_dragging"/>.</summary>
        private int _dragIndex = -1;
        private bool _dragging;
        private Vector2 _dragStartMouse;
        private Vector2 _dragStartPoint;

        /// <summary>A point was double-clicked: its index and its square on screen (to anchor the popup). Nothing has changed.</summary>
        public event Action<int, Rectangle> PointEditRequested;

        public AutomationCurveTrack(AutomationTarget target, float lifetimeSeconds)
        {
            _target = target;
            _lifetimeSeconds = lifetimeSeconds;
        }

        private AutomationCurve Curve => _target.Curve;

        /// <summary>Where the points can be: the time axis (x) and the range (y, bottom = minimum), in UI pixels, from the current layout.</summary>
        private RectangleF Area()
        {
            CalculatedStyle dims = GetDimensions();
            float insetY = BehaviourPanelLayout.TrackPanelPadding + BehaviourPanelLayout.AutomationCurvePadding + (BehaviourPanelLayout.AutomationPointSize / 2f);
            float left = dims.X + BehaviourPanelLayout.TrackPadding;
            float top = dims.Y + insetY;
            return new RectangleF(left, top, Math.Max(1f, dims.Width - (2f * BehaviourPanelLayout.TrackPadding)), Math.Max(1f, dims.Height - (2f * insetY)));
        }

        private static Vector2 Mouse => new Vector2(Main.mouseX, Main.mouseY);

        private Vector2 PointPosition(RectangleF area, int index) =>
            new Vector2(area.X + (Curve.TimeOf(index) * area.Width), area.Bottom - (Curve.LevelOf(index) * area.Height));

        /// <summary>The point within the hit radius of <paramref name="mouse"/>, the nearest one, or -1.</summary>
        private int PointAt(Vector2 mouse)
        {
            AutomationCurve curve = Curve;
            if (curve == null)
                return -1;

            RectangleF area = Area();
            int nearest = -1;
            float nearestDistance = BehaviourPanelLayout.AutomationPointHitRadius;
            for (int i = 0; i < AutomationCurve.PointCount; i++)
            {
                float distance = Vector2.Distance(PointPosition(area, i), mouse);
                if (distance <= nearestDistance)
                {
                    nearest = i;
                    nearestDistance = distance;
                }
            }
            return nearest;
        }

        public override void LeftMouseDown(UIMouseEvent evt)
        {
            base.LeftMouseDown(evt);

            int index = PointAt(Mouse);
            if (index < 0)
                return;

            _dragIndex = index;
            _dragging = false;
            _dragStartMouse = Mouse;
            _dragStartPoint = PointPosition(Area(), index);
        }

        public override void LeftMouseUp(UIMouseEvent evt)
        {
            base.LeftMouseUp(evt);
            _dragIndex = -1;
            _dragging = false;
        }

        public override void LeftDoubleClick(UIMouseEvent evt)
        {
            base.LeftDoubleClick(evt);
            _dragIndex = -1;
            _dragging = false;
            if (evt.Target != this)
                return;

            int index = PointAt(Mouse);
            if (index < 0)
                return;

            Vector2 point = PointPosition(Area(), index);
            float size = BehaviourPanelLayout.AutomationPointSize;
            PointEditRequested?.Invoke(index, new Rectangle((int)(point.X - (size / 2f)), (int)(point.Y - (size / 2f)), (int)size, (int)size));
        }

        public override void Update(GameTime gameTime)
        {
            base.Update(gameTime);
            if (_dragIndex < 0)
                return;

            // Safety net: a release outside the element may never reach LeftMouseUp.
            AutomationCurve curve = Curve;
            if (!Main.mouseLeft || curve == null)
            {
                _dragIndex = -1;
                _dragging = false;
                return;
            }

            if (!_dragging)
            {
                if (Vector2.Distance(Mouse, _dragStartMouse) < BehaviourPanelLayout.DragThresholdPixels)
                    return;
                _dragging = true;
            }

            RectangleF area = Area();
            Vector2 position = _dragStartPoint + (Mouse - _dragStartMouse);
            float time = (position.X - area.X) / area.Width;
            float level = (area.Bottom - position.Y) / area.Height;
            curve.MovePoint(_dragIndex, time, level);
        }

        protected override void DrawSelf(SpriteBatch spriteBatch)
        {
            base.DrawSelf(spriteBatch);

            AutomationCurve curve = Curve;
            if (curve == null)
                return;

            RectangleF area = Area();
            DrawGrid(spriteBatch, area);

            for (int i = 1; i < AutomationCurve.PointCount; i++)
            {
                DrawLine(spriteBatch, PointPosition(area, i - 1), PointPosition(area, i), LineColor);
            }

            int active = _dragIndex >= 0 ? _dragIndex : IsMouseHovering ? PointAt(Mouse) : -1;
            float size = BehaviourPanelLayout.AutomationPointSize;
            for (int i = 0; i < AutomationCurve.PointCount; i++)
            {
                Vector2 point = PointPosition(area, i);
                Rectangle handle = new Rectangle((int)(point.X - (size / 2f)), (int)(point.Y - (size / 2f)), (int)size, (int)size);
                spriteBatch.Draw(TextureAssets.MagicPixel.Value, handle, i == active ? ActivePointColor : PointColor);
            }

            // MouseText draws at once: only from DrawSelf (HoverHint).
            if (active >= 0)
                Main.instance.MouseText(PointText(active));
        }

        /// <summary>"1.25s: 150" and the lane's name: the point's time and the value it stands for (normalized like the parameter).</summary>
        private string PointText(int index)
        {
            Parameter parameter = _target.Parameter;
            AutomationCurve curve = Curve;
            float raw = curve.PointValue(index, parameter.AutomationMin, parameter.AutomationMax);
            float value = Convert.ToSingle(parameter.NormalizeAutomated(raw));
            return string.Format(PointHoverFormat, TimelineScale.Label(curve.TimeOf(index) * _lifetimeSeconds), AutomationLane.FormatValue(parameter, value), _target.Label);
        }

        /// <summary>Faint vertical lines at the scale's labelled ticks (the block lanes above carry the labels) and one at the middle level.</summary>
        private void DrawGrid(SpriteBatch spriteBatch, RectangleF area)
        {
            Color color = GridColor * BehaviourPanelLayout.AutomationGridOpacity;
            if (_lifetimeSeconds > 0f)
            {
                TimelineScale scale = TimelineScale.For(_lifetimeSeconds);
                int tickCount = scale.TickCount(_lifetimeSeconds);
                for (int index = 0; index < tickCount; index++)
                {
                    if (!scale.IsMajor(index))
                        continue;

                    float x = area.X + (Math.Min(scale.TimeOf(index) / _lifetimeSeconds, 1f) * area.Width);
                    DrawLine(spriteBatch, new Vector2(x, area.Y), new Vector2(x, area.Bottom), color);
                }
            }

            float middle = area.Y + (area.Height / 2f);
            DrawLine(spriteBatch, new Vector2(area.X, middle), new Vector2(area.Right, middle), color);
        }

        /// <summary>A line segment: the 1x1 MagicPixel stretched and rotated (pattern ui-graph-canvas).</summary>
        private static void DrawLine(SpriteBatch spriteBatch, Vector2 start, Vector2 end, Color color)
        {
            Vector2 delta = end - start;
            float length = delta.Length();
            if (length <= 0f)
                return;

            spriteBatch.Draw(TextureAssets.MagicPixel.Value, start, new Rectangle(0, 0, 1, 1), color,
                MathF.Atan2(delta.Y, delta.X), new Vector2(0f, 0.5f), new Vector2(length, BehaviourPanelLayout.AutomationLineThickness), SpriteEffects.None, 0f);
        }

        /// <summary>A rectangle in float UI pixels (XNA's Rectangle is whole pixels).</summary>
        private readonly struct RectangleF
        {
            public float X { get; }
            public float Y { get; }
            public float Width { get; }
            public float Height { get; }
            public float Right => X + Width;
            public float Bottom => Y + Height;

            public RectangleF(float x, float y, float width, float height)
            {
                X = x;
                Y = y;
                Width = width;
                Height = height;
            }
        }
    }
}
