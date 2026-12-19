using ZensLiveWorkshop.Content.Behavior;
using Terraria.GameContent;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework;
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

        /// <summary>
        /// The repeats' ghosts, behind the real needles (drawn before the children): for every later run of a repeating
        /// block within the lifetime (<see cref="MaxValue"/>), a fainter needle (instant) or a fainter duration bar with a
        /// needle (timed), at the times TimelineRepeat.Schedule gives, the same rule the projectile runs. Not interactive:
        /// they follow the block. Closer than <see cref="BehaviourPanelLayout.GhostMinSpacing"/> pixels apart they become
        /// short thin ticks (and never more than one per pixel), so "every 0.1 s over 60 s" stays readable.
        /// </summary>
        protected override void DrawSelf(SpriteBatch spriteBatch)
        {
            base.DrawSelf(spriteBatch);

            CalculatedStyle inner = GetInnerDimensions();
            float range = MaxValue - MinValue;
            if (range <= 0f || inner.Width <= 0f)
                return;

            int lifetimeTicks = TickRule.RoundedTicks(MaxValue);
            float pixelsPerTick = inner.Width / (range * TickRule.TicksPerSecond);
            Texture2D pixel = TextureAssets.MagicPixel.Value;
            int needleWidth = (int)BehaviourPanelLayout.NeedleWidth;
            int fullHeight = (int)BehaviourPanelLayout.TrackInnerHeight;

            foreach (ActionBlock block in _blocks)
            {
                TimelineRepeat.Schedule schedule = block.TimelineSchedule;
                if (!schedule.IsRepeating)
                    continue;

                bool dense = schedule.Every * pixelsPerTick < BehaviourPanelLayout.GhostMinSpacing;
                TimelineBundle bundle = Workshop.WorkshopValues.Behavior.BundleOf(block);
                int windowWidth = (int)(schedule.Window * pixelsPerTick);
                int lastX = int.MinValue;
                bool first = true;
                foreach (int startTick in schedule.CycleStarts(lifetimeTicks))
                {
                    if (first)
                    {
                        first = false; // the real needle / bar
                        continue;
                    }

                    int x = (int)(inner.X + (FractionOf(startTick / (float)TickRule.TicksPerSecond) * inner.Width));
                    if (x == lastX)
                        continue;
                    lastX = x;

                    if (dense)
                    {
                        int tickHeight = (int)(fullHeight * BehaviourPanelLayout.GhostTickHeightFraction);
                        spriteBatch.Draw(pixel, new Rectangle(x, (int)inner.Y, BehaviourPanelLayout.GhostTickWidth, tickHeight), block.DisplayColor * BehaviourPanelLayout.GhostOpacity);
                        continue;
                    }

                    // A window running past the lifetime is cut at the track's end.
                    int barWidth = Math.Min(windowWidth, (int)(inner.X + inner.Width) - x);
                    if (barWidth > 0)
                        spriteBatch.Draw(pixel, new Rectangle(x, (int)inner.Y, barWidth, fullHeight), block.DisplayColor * BehaviourPanelLayout.GhostBarOpacity);
                    spriteBatch.Draw(pixel, new Rectangle(x - (needleWidth / 2), (int)inner.Y, needleWidth, fullHeight), block.DisplayColor * BehaviourPanelLayout.GhostOpacity);
                    if (bundle != null)
                    {
                        // The bundle's strip beside the ghost needle too, as faint as the ghost.
                        Rectangle strip = new Rectangle(x - (needleWidth / 2) + needleWidth + BehaviourPanelLayout.BundleStripGap, (int)inner.Y, BehaviourPanelLayout.BundleStripWidth, fullHeight);
                        spriteBatch.Draw(pixel, strip, BehaviourPanelLayout.BundleColor(bundle.ColorIndex) * BehaviourPanelLayout.GhostOpacity);
                    }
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
