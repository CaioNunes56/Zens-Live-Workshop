using System;

namespace ZensLiveWorkshop.Content.Behavior
{
    /// <summary>
    /// The one tick rule the previewer and the generated code share. Time is a whole number of AI ticks
    /// (<c>elapsedTicks = LifeTime - Projectile.timeLeft</c>, 0 during the first AI() call, 60 per second), never
    /// accumulated seconds. Every time setting becomes ticks here, and both sides compare those tick numbers:
    /// <list type="bullet">
    /// <item>A point on the timeline (an action's start, a timed action's end) falls on <see cref="TimelineTick"/>
    /// (truncated). A block's effect, its motion stage included, applies on exactly the ticks it runs.</item>
    /// <item>A wait (Delay, Repeat interval) is <see cref="WaitTicks"/> (rounded, at least 1). A wait of N ticks started
    /// on tick T runs what follows on tick T + N (<see cref="FireTick"/>), whoever started it (the spawn-time flow, the
    /// timeline, another delay or repeat, an impact): the tick to fire on is stored and compared once per AI tick
    /// (<see cref="IsDue"/>), so the order things run in within a tick can't shorten or lengthen a wait.</item>
    /// <item>A span or threshold (the lifetime, "after N seconds") is <see cref="RoundedTicks"/>.</item>
    /// </list>
    /// </summary>
    public static class TickRule
    {
        public const int TicksPerSecond = 60;

        /// <summary>A stored fire tick that is not waiting for anything (no tick is negative).</summary>
        public const int NotScheduled = -1;

        /// <summary>The tick a time on the timeline falls on: <c>(int)(seconds * 60)</c>, as the generated time guards write it.</summary>
        public static int TimelineTick(float seconds) => (int)(seconds * TicksPerSecond);

        /// <summary>A wait in ticks (Delay, Repeat interval): rounded, at least 1, so what follows never runs on the tick the wait started.</summary>
        public static int WaitTicks(float seconds) => Math.Max(1, (int)MathF.Round(seconds * TicksPerSecond));

        /// <summary>A span or threshold in ticks (lifetime, "after N seconds"): rounded.</summary>
        public static int RoundedTicks(float seconds) => (int)MathF.Round(seconds * TicksPerSecond);

        /// <summary>The tick a wait of <paramref name="waitTicks"/> started on tick <paramref name="startedOnTick"/> fires on.</summary>
        public static int FireTick(int startedOnTick, int waitTicks) => startedOnTick + waitTicks;

        /// <summary>Whether a stored fire tick is due on tick <paramref name="elapsedTicks"/> (generated: <c>fireTick == elapsedTicks</c>).</summary>
        public static bool IsDue(int fireTick, int elapsedTicks) => fireTick == elapsedTicks;

        /// <summary>Whether <paramref name="elapsedTicks"/> is inside an inclusive tick window (generated: <c>elapsedTicks &gt;= start &amp;&amp; elapsedTicks &lt;= end</c>).</summary>
        public static bool InWindow(int elapsedTicks, int startTick, int endTick) => elapsedTicks >= startTick && elapsedTicks <= endTick;
    }
}
