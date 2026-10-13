using Microsoft.Xna.Framework;
using System;
using Terraria.GameContent.UI.Elements;
using Terraria.UI;
using ZensLiveWorkshop.Content.UIComponents.OrganizationalComponents.ResizeKnobs;

namespace ZensLiveWorkshop.Content.UIComponents.OrganizationalComponents
{
    /// <summary>
    /// A "car window" panel. The element itself is a fixed clipping frame (it keeps the size it was given,
    /// e.g. by UIManager.CreateNewWidget). Inside it, a UIPanel holds the background, border and content.
    /// Dragging the top knob down slides that inner panel down; nothing is resized, the frame simply cuts off
    /// whatever slides past its bottom edge.
    /// Add content with <see cref="InsertChild"/>, attach the knob with <see cref="AttachKnob"/>.
    /// </summary>
    internal class ResizeableSlidePanel : UIElement, IResizeable
    {
        /// <summary>Extra pixels below the knob that always stay visible, so the knob can always be grabbed.</summary>
        private const float MinVisiblePadding = 6f;

        private readonly UIPanel _slidingPanel;
        private ResizeKnob _topKnob;

        /// <summary>Slide amount as a fraction (0..1) of the frame height. Not saved, resets each session.</summary>
        private float _slideFraction = 0f;
        private float _dragStartSlidePixels;

        public ResizeEdge SupportedEdges => ResizeEdge.Top;

        private float FrameHeight => GetInnerDimensions().Height;

        private float MinVisibleHeight
        {
            get
            {
                float knobHeight = _topKnob?.Height.Pixels ?? ResizeKnob.KnobThickness;
                return knobHeight + MinVisiblePadding;
            }
        }

        public ResizeableSlidePanel()
        {
            // Clips children (the whole sliding panel, background included) to this frame's inner rectangle.
            OverflowHidden = true;

            _slidingPanel = new UIPanel();
            _slidingPanel.Width.Set(0f, 1f);
            _slidingPanel.Height.Set(0f, 1f);
            base.Append(_slidingPanel);
        }

        /// <summary>
        /// Dimensions are only valid after base.Recalculate, so the slide is re-applied here
        /// (also covers resolution / UI scale changes, because the slide is stored as a fraction).
        /// </summary>
        public override void Recalculate()
        {
            base.Recalculate();

            float frameHeight = FrameHeight;
            float slidePixels = MathHelper.Clamp(_slideFraction * frameHeight, 0f, MaxSlidePixels(frameHeight));
            _slidingPanel.Top.Set(slidePixels, 0f);
            _slidingPanel.Recalculate();
        }

        /// <summary>
        /// Only the visible strip of the sliding panel counts as "this element" for mouse hit tests,
        /// so clicks in the empty area above it (or on the clipped part below the frame) go through.
        /// </summary>
        public override bool ContainsPoint(Vector2 point)
        {
            return base.ContainsPoint(point) && _slidingPanel.ContainsPoint(point);
        }

        /// <summary>Adds content to the sliding panel. Content keeps its size and moves with the panel.</summary>
        public void InsertChild(UIElement element)
        {
            _slidingPanel.Append(element);
        }

        [Obsolete("Use InsertChild instead of Append on ResizeableSlidePanel.", true)]
        public new void Append(UIElement element)
        {
            throw new InvalidOperationException("Do not use Append() on a ResizeableSlidePanel. Use InsertChild() or AttachKnob() instead.");
        }

        public void AttachKnob(ResizeKnob knob)
        {
            if (knob.Edge != ResizeEdge.Top)
                throw new ArgumentException($"ResizeableSlidePanel only supports {ResizeEdge.Top} knobs, got {knob.Edge}.", nameof(knob));

            if (_topKnob != null)
                DetachKnob(_topKnob);

            _topKnob = knob;

            // Children are laid out inside the panel's padding; pull the knob up so it sits on the real top edge.
            knob.Top.Set(-_slidingPanel.PaddingTop, 0f);

            knob.DragStarted += OnKnobDragStarted;
            knob.Dragged += OnKnobDragged;
            _slidingPanel.Append(knob);
        }

        private void DetachKnob(ResizeKnob knob)
        {
            knob.DragStarted -= OnKnobDragStarted;
            knob.Dragged -= OnKnobDragged;
            _slidingPanel.RemoveChild(knob);
        }

        private void OnKnobDragStarted(ResizeKnob knob)
        {
            _dragStartSlidePixels = _slideFraction * FrameHeight;
        }

        private void OnKnobDragged(ResizeKnob knob, Vector2 totalDelta)
        {
            float frameHeight = FrameHeight;
            if (frameHeight <= 0f)
                return;

            float slidePixels = MathHelper.Clamp(_dragStartSlidePixels + totalDelta.Y, 0f, MaxSlidePixels(frameHeight));
            _slideFraction = slidePixels / frameHeight;
            Recalculate();
        }

        private float MaxSlidePixels(float frameHeight) => Math.Max(0f, frameHeight - MinVisibleHeight);
    }
}
