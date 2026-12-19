using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using System;
using Terraria.GameContent;
using Terraria.UI;
using ZensLiveWorkshop.Content.ActionBlocks;
using ZensLiveWorkshop.Content.UI.ControlPanels;

namespace ZensLiveWorkshop.Content.UI.Timeline
{
    /// <summary>
    /// A timed block on a lane's track: a translucent bar from its start to its end with a needle
    /// (<see cref="TimelineBlockIndicator"/>) on each. The element is half a bubble wider than the bar on both sides,
    /// so the needles' bubbles lie inside it (a child outside its parent's rectangle gets no mouse). The end needle is
    /// appended last: where the two bubbles overlap (a short duration) it is on top and it is the one the mouse grabs;
    /// the start needle is reached by dragging the end away first.
    /// </summary>
    internal class TimedBlockIndicator : UIElement
    {
        private readonly TimedActionBlock _connectedBlock;
        private readonly TimelineBlockSlider _parentSlider;
        private readonly TimelineBlockIndicator _startTimeIndicator;
        private readonly TimelineBlockIndicator _endTimeIndicator;
        private readonly Action<ActionBlock> _editHandler;

        public TimedBlockIndicator(TimedActionBlock connectedBlock, TimelineBlockSlider parentSlider, Action<ActionBlock> deleteHandler, Action<ActionBlock> editHandler)
        {
            _connectedBlock = connectedBlock;
            _parentSlider = parentSlider;
            _editHandler = editHandler;

            this.WithHeight(Dim.Fill());
            // A UIElement's MaxWidth defaults to 100 % of its parent, and this element is a bubble wider than the
            // duration: a long duration (bubble + nearly the whole axis) was clamped, so the end needle stopped short
            // of the track's end. The widest it can need is a bubble plus the whole axis.
            MaxWidth.Set(BehaviourPanelLayout.BubbleWidth, 1f);
            FollowBlock();

            _startTimeIndicator = new(connectedBlock, parentSlider, deleteHandler, editHandler, controlStartTime: true, timedBar: this);
            _endTimeIndicator = new(connectedBlock, parentSlider, deleteHandler, editHandler, controlStartTime: false, timedBar: this);

            Append(_startTimeIndicator);
            Append(_endTimeIndicator);
        }

        /// <summary>
        /// Sizes the element from the block's start and duration on the slider's time axis: from half a bubble before
        /// the start to half a bubble after the end. Runtime layout; the caller recalculates.
        /// </summary>
        public void FollowBlock()
        {
            float totalRange = _parentSlider.MaxValue - _parentSlider.MinValue;
            if (totalRange <= 0f)
                return;

            Left.Set(-BehaviourPanelLayout.BubbleWidth / 2f, _connectedBlock.StartTime / totalRange);
            Width.Set(BehaviourPanelLayout.BubbleWidth, _connectedBlock.Duration / totalRange);
        }

        public override void Update(GameTime gameTime)
        {
            base.Update(gameTime);
            FollowBlock();
            Recalculate();
        }

        /// <summary>Double-clicking the bar (between the needles) opens the config menu. Needle double-clicks are handled by the needles.</summary>
        public override void LeftDoubleClick(UIMouseEvent evt)
        {
            base.LeftDoubleClick(evt);

            if (evt.Target == this)
            {
                _editHandler?.Invoke(_connectedBlock);
            }
        }

        protected override void DrawSelf(SpriteBatch spriteBatch)
        {
            // The bar itself: between the two needles, over the track's inner height.
            Rectangle area = GetDimensions().ToRectangle();
            int halfBubble = (int)(BehaviourPanelLayout.BubbleWidth / 2f);
            Rectangle bar = new Rectangle(area.X + halfBubble, area.Y, Math.Max(0, area.Width - (2 * halfBubble)), (int)BehaviourPanelLayout.TrackInnerHeight);

            Color barColor = _connectedBlock.DisplayColor * BehaviourPanelLayout.DurationBarOpacity;
            spriteBatch.Draw(TextureAssets.MagicPixel.Value, bar, barColor);
        }
    }
}
