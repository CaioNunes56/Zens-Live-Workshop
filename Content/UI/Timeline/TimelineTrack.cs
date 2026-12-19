using System;
using System.Collections.Generic;
using Terraria.UI;
using ZensLiveWorkshop.Content.ActionBlocks;
using ZensLiveWorkshop.Content.UI.ControlPanels;
using ZensLiveWorkshop.Content.Workshop;

namespace ZensLiveWorkshop.Content.UI.Timeline
{
    /// <summary>
    /// The inside of a lane's track: the time scale (ticks and labels, <see cref="TimelineScale"/>) and, over it, the
    /// <see cref="TimelineBlockSlider"/> with one needle per block. The owner sizes it to the whole track cell (the
    /// outlined panel plus the strip below it where the needles' bubbles hang). The time axis is inset by
    /// <see cref="BehaviourPanelLayout.TrackPadding"/> on both sides, so 0 s and the last tick sit inside the outline;
    /// the slider's inner area is that same axis.
    /// </summary>
    internal class TimelineTrack : UIElement
    {
        /// <summary>A label within this fraction of the axis' end counts as "on the end" and is right-aligned on its tick.</summary>
        private const float EndTolerance = 0.001f;

        private readonly UIElement _divisions;
        private readonly TimelineBlockSlider _blockSlider;

        /// <summary>Forwarded from the block slider: the user deleted this block's marker.</summary>
        public event Action<ActionBlock> BlockDeleteRequested;

        /// <summary>Forwarded from the block slider: the user double-clicked this block's marker.</summary>
        public event Action<ActionBlock> BlockEditRequested;

        public TimelineTrack(IReadOnlyList<ActionBlock> blocks)
        {
            float lifetime = WorkshopValues.Lifetime;

            _divisions = UIFactory.Create<UIElement>(Dim.Fill(-2f * BehaviourPanelLayout.TrackPadding), Dim.Px(BehaviourPanelLayout.TrackInnerHeight))
                .WithPosition(Dim.Px(BehaviourPanelLayout.TrackPadding), Dim.Px(BehaviourPanelLayout.TrackPanelPadding));
            _divisions.IgnoresMouseInteraction = true;
            AddTimeDivisions(lifetime);
            Append(_divisions);

            // Appended last: the needles are drawn over the scale and get the mouse.
            _blockSlider = new TimelineBlockSlider(0, lifetime, blocks).WithSize(Dim.Fill(), Dim.Fill());
            _blockSlider.BlockDeleteRequested += block => BlockDeleteRequested?.Invoke(block);
            _blockSlider.BlockEditRequested += block => BlockEditRequested?.Invoke(block);
            Append(_blockSlider);
        }

        private void AddTimeDivisions(float lifetime)
        {
            TimelineScale scale = TimelineScale.For(lifetime);
            int tickCount = scale.TickCount(lifetime);

            for (int index = 0; index < tickCount; index++)
            {
                float time = scale.TimeOf(index);
                float fraction = Math.Min(time / lifetime, 1f);

                if (!scale.IsMajor(index))
                {
                    _divisions.Append(new TimelineDivision(fraction));
                    continue;
                }

                float labelAlign = index == 0 ? 0f : fraction >= 1f - EndTolerance ? 1f : 0.5f;
                _divisions.Append(new TimelineDivision(fraction, TimelineScale.Label(time), labelAlign));
            }
        }
    }
}
