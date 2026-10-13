using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using System;
using Terraria;
using Terraria.UI;

namespace ZensLiveWorkshop.Content.UIComponents.OrganizationalComponents.ResizeKnobs
{
    /// <summary>
    /// Which edge(s) of its owner a knob sits on. Combine flags for corners, e.g. Bottom | Right.
    /// </summary>
    [Flags]
    public enum ResizeEdge
    {
        None = 0,
        Top = 1,
        Bottom = 2,
        Left = 4,
        Right = 8
    }

    /// <summary>
    /// A dumb drag handle placed on the edge of a resizeable element.
    /// It never moves itself and never looks at its Parent: it only reports the drag through events,
    /// and the owner (an <see cref="IResizeable"/>) decides what to do with it.
    /// </summary>
    public class ResizeKnob : UIElement
    {
        /// <summary>Length of the knob along its edge, in pixels.</summary>
        public const float KnobLength = 30f;
        /// <summary>Thickness of the knob across its edge, in pixels.</summary>
        public const float KnobThickness = 15f;

        public static readonly Color DefaultIdleColor = Color.White;
        public static readonly Color DefaultDragColor = Color.PaleGoldenrod;

        private bool _isDragging = false;
        private Vector2 _dragStartMouse;

        public ResizeEdge Edge { get; }

        public Color IdleColor { get; set; } = DefaultIdleColor;

        public Color DragColor { get; set; } = DefaultDragColor;

        public bool IsDragging => _isDragging;

        /// <summary>Raised once when the user presses the mouse on the knob.</summary>
        public event Action<ResizeKnob> DragStarted;

        /// <summary>Raised every update while dragging. The Vector2 is the total mouse delta since mouse-down (screen/UI pixels).</summary>
        public event Action<ResizeKnob, Vector2> Dragged;

        /// <summary>Raised once when the drag ends (mouse released anywhere).</summary>
        public event Action<ResizeKnob> DragEnded;

        /// <summary>Parameterless constructor so UIManager.CreateNewWidget&lt;ResizeKnob&gt; keeps working. Defaults to a top knob.</summary>
        public ResizeKnob() : this(ResizeEdge.Top) { }

        public ResizeKnob(ResizeEdge edge)
        {
            Edge = edge;
            ApplyEdgeLayout();
        }

        // Named *Edge() on purpose: plain Top()/Left() would hide UIElement's Top/Left StyleDimension fields.
        public static ResizeKnob TopEdge() => new ResizeKnob(ResizeEdge.Top);
        public static ResizeKnob BottomEdge() => new ResizeKnob(ResizeEdge.Bottom);
        public static ResizeKnob LeftEdge() => new ResizeKnob(ResizeEdge.Left);
        public static ResizeKnob RightEdge() => new ResizeKnob(ResizeEdge.Right);

        public override void LeftMouseDown(UIMouseEvent evt)
        {
            base.LeftMouseDown(evt);
            _isDragging = true;
            _dragStartMouse = Main.MouseScreen;
            DragStarted?.Invoke(this);
        }

        public override void LeftMouseUp(UIMouseEvent evt)
        {
            base.LeftMouseUp(evt);
            EndDrag();
        }

        public override void Update(GameTime gameTime)
        {
            base.Update(gameTime);

            if (!_isDragging)
                return;

            // Safety net: if the release happened somewhere LeftMouseUp didn't reach us, stop anyway.
            if (!Main.mouseLeft)
            {
                EndDrag();
                return;
            }

            Dragged?.Invoke(this, Main.MouseScreen - _dragStartMouse);
        }

        protected override void DrawSelf(SpriteBatch spriteBatch)
        {
            base.DrawSelf(spriteBatch);

            // The only place the knob colour is decided.
            Color drawColor = _isDragging ? DragColor : IdleColor;
            Rectangle rect = GetDimensions().ToRectangle();
            spriteBatch.Draw(Terraria.GameContent.TextureAssets.MagicPixel.Value, rect, drawColor);
        }

        /// <summary>
        /// Sets size and alignment from the edge flags. Only alignment and size: the owner is free to
        /// adjust Top/Left offsets afterwards (e.g. to compensate for its padding).
        /// </summary>
        private void ApplyEdgeLayout()
        {
            bool horizontalEdge = (Edge & (ResizeEdge.Top | ResizeEdge.Bottom)) != 0;
            bool verticalEdge = (Edge & (ResizeEdge.Left | ResizeEdge.Right)) != 0;

            if (horizontalEdge && verticalEdge)
            {
                // Corner: square grip
                Width.Set(KnobThickness, 0f);
                Height.Set(KnobThickness, 0f);
            }
            else if (verticalEdge)
            {
                Width.Set(KnobThickness, 0f);
                Height.Set(KnobLength, 0f);
            }
            else
            {
                Width.Set(KnobLength, 0f);
                Height.Set(KnobThickness, 0f);
            }

            HAlign = Edge.HasFlag(ResizeEdge.Left) ? 0f : Edge.HasFlag(ResizeEdge.Right) ? 1f : 0.5f;
            VAlign = Edge.HasFlag(ResizeEdge.Top) ? 0f : Edge.HasFlag(ResizeEdge.Bottom) ? 1f : 0.5f;
        }

        private void EndDrag()
        {
            if (!_isDragging)
                return;

            _isDragging = false;
            DragEnded?.Invoke(this);
        }
    }
}
