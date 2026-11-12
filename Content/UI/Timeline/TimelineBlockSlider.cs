using System;
using System.Collections.Generic;
using Terraria.UI;
using ZensLiveWorkshop.Content.ActionBlocks;
using ZensLiveWorkshop.Content.UI.ControlPanels;

namespace ZensLiveWorkshop.Content.UI.Timeline
{
    /// <summary>
    /// Shows one marker per block of a lane. The blocks are a read-only view of WorkshopValues.Behavior
    /// (the single source of truth); deleting a marker is only requested through <see cref="BlockDeleteRequested"/>,
    /// the owner removes the block and rebuilds the lanes.
    /// <para>
    /// The element covers the whole track cell, so the markers' bubbles (which hang below the track's outline and, at
    /// 0 s and at the end, reach half a bubble past the time axis) stay inside it and receive the mouse. Its padding
    /// makes its INNER area the time axis: <see cref="MinValue"/>..<see cref="MaxValue"/> map to the inner width
    /// (GetInnerDimensions), which is what the markers' percent positions and drag math use.
    /// </para>
    /// </summary>
    internal class TimelineBlockSlider : UIElement
    {
        private readonly IReadOnlyList<ActionBlock> _blocks;

        public float MinValue { get; set; }

        public float MaxValue { get; set; }

        /// <summary>Raised when the user deletes a marker (right click). The block has not been removed yet.</summary>
        public event Action<ActionBlock> BlockDeleteRequested;

        /// <summary>Raised when the user double-clicks a marker to edit its block. Nothing has been changed yet.</summary>
        public event Action<ActionBlock> BlockEditRequested;

        public TimelineBlockSlider(float minValue, float maxValue, IReadOnlyList<ActionBlock> blocks)
        {
            _blocks = blocks;
            MinValue = minValue;
            MaxValue = maxValue;

            PaddingLeft = BehaviourPanelLayout.TrackPadding;
            PaddingRight = BehaviourPanelLayout.TrackPadding;
            PaddingTop = BehaviourPanelLayout.TrackPanelPadding;

            RefreshKnobs();
        }

        /// <summary>Where <paramref name="value"/> sits on the time axis, as a fraction of the inner width (0 without a range).</summary>
        public float FractionOf(float value)
        {
            float range = MaxValue - MinValue;
            return range > 0f ? (value - MinValue) / range : 0f;
        }

        public void RefreshKnobs()
        {
            RemoveAllChildren();

            foreach (ActionBlock block in _blocks)
            {
                if (block.UseType == BlockUseType.Timed && block is TimedActionBlock timedBlock)
                {
                    Append(new TimedBlockIndicator(timedBlock, this, KnobDeleteHandler, KnobEditHandler));
                }
                else if (block.UseType == BlockUseType.Instant)
                {
                    Append(new TimelineBlockIndicator(block, this, KnobDeleteHandler, KnobEditHandler, controlStartTime: true));
                }
            }
        }

        private void KnobDeleteHandler(ActionBlock blockToDelete)
        {
            BlockDeleteRequested?.Invoke(blockToDelete);
        }

        private void KnobEditHandler(ActionBlock blockToEdit)
        {
            BlockEditRequested?.Invoke(blockToEdit);
        }
    }
}
