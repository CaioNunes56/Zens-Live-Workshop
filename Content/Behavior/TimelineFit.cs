using System;
using System.Collections.Generic;
using System.Linq;
using ZensLiveWorkshop.Content.ActionBlocks;

namespace ZensLiveWorkshop.Content.Behavior
{
    /// <summary>
    /// Keeps the timeline's blocks inside the projectile's lifetime, so no needle ends up past the track's end where it
    /// can't be dragged back. The rule (the user, 2026-11-13): when the lifetime becomes shorter than where the blocks
    /// reach, every timeline block shrinks by the same factor, so the latest one ends exactly at the new lifetime and they
    /// keep their proportions to each other. Applying it again for a shorter lifetime gives the same result as applying it
    /// once (the factor is new lifetime / latest end), so a slider dragged in many small steps and one typed value agree.
    /// A longer lifetime leaves the blocks where they are.
    /// </summary>
    public static class TimelineFit
    {
        /// <summary>Below this a block counts as inside the lifetime (float rounding of the stored seconds).</summary>
        private const float Tolerance = 0.0001f;

        /// <summary>Where <paramref name="block"/> reaches on the timeline, in seconds: its end for a timed block, else its start.</summary>
        public static float LatestTime(ActionBlock block) =>
            block is TimedActionBlock timed ? timed.StartTime + timed.Duration : block.StartTime;

        /// <summary>
        /// Shrinks every block on <paramref name="graph"/>'s timeline (the actions linked straight from Spawn) in
        /// proportion when the latest one reaches past <paramref name="lifetimeSeconds"/>. Returns true when it moved them.
        /// </summary>
        public static bool FitTimeline(BehaviorGraph graph, float lifetimeSeconds)
        {
            List<ActionBlock> blocks = graph.Actions(GraphEventType.Spawn).ToList();
            if (blocks.Count == 0)
                return false;

            float latest = blocks.Max(LatestTime);
            if (latest <= lifetimeSeconds + Tolerance)
                return false;

            float factor = lifetimeSeconds / latest;
            Scale(blocks, factor);
            // Repeats keep their shape too (Plans/TimelineRepeat.md): "every" shrinks by the same factor (clamped to its
            // minimum by the parameter; a timed block's repeat is also kept at least its window by the run rule).
            foreach (ActionBlock block in blocks)
            {
                TimelineRepeat repeat = graph.RepeatOf(block);
                if (repeat != null && repeat.Repeats)
                    repeat.EverySeconds *= Math.Max(0f, factor);
            }
            // Bundles (Plans/Bundles.md) move as one: each bundle's start and repeat are scaled once, then every member
            // takes them again (the members' own scaled copies above are replaced by the same values).
            foreach (TimelineBundle bundle in graph.Bundles)
            {
                bundle.StartTime *= Math.Max(0f, factor);
                if (bundle.Repeat.Repeats)
                    bundle.Repeat.EverySeconds *= Math.Max(0f, factor);
            }
            graph.ApplyBundles();
            return true;
        }

        /// <summary>
        /// A block about to be placed on the timeline whose default times reach past the lifetime (a 1.5 s Speed Block
        /// on a 1 s projectile) is shrunk the same way on its own, so it starts inside the track. Returns true when it moved.
        /// </summary>
        public static bool FitBlock(ActionBlock block, float lifetimeSeconds)
        {
            float latest = LatestTime(block);
            if (latest <= lifetimeSeconds + Tolerance)
                return false;

            Scale(new[] { block }, lifetimeSeconds / latest);
            return true;
        }

        private static void Scale(IEnumerable<ActionBlock> blocks, float factor)
        {
            factor = Math.Max(0f, factor);
            foreach (ActionBlock block in blocks)
            {
                block.StartTime *= factor;
                if (block is TimedActionBlock timed)
                    timed.Duration *= factor;
            }
        }
    }
}
