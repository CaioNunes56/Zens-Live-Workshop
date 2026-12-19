using System;
using System.Globalization;
using ZensLiveWorkshop.Content.CodeGeneration;
using ZensLiveWorkshop.Content.Parameters;

namespace ZensLiveWorkshop.Content.Behavior
{
    /// <summary>How long a repeating timeline block keeps repeating. Member names are the stored values: never rename one.</summary>
    public enum RepeatUntil
    {
        /// <summary>Until the projectile dies.</summary>
        Forever,
        /// <summary>A number of runs in all (the first one included).</summary>
        Times,
    }

    /// <summary>
    /// A timeline block's repeat (Plans/TimelineRepeat.md): WHEN it runs again, so it belongs to the block's placement, the
    /// link from the Spawn event (<see cref="GraphLink.Repeat"/>, next to the trigger limit), not to the block's options.
    /// BehaviorGraph mirrors it onto the action (<c>ActionBlock.TimelineRepeat</c>) so the block's own tick rules
    /// (RunsOnTimelineTick, the generated guards) follow it. The run rule is stateless arithmetic, the same on every side
    /// (<see cref="Schedule"/>): nothing to count, nothing to sync. See the timeline-repeat pattern (DRAFT).
    /// </summary>
    public sealed class TimelineRepeat : IConfigurable
    {
        public const float DefaultEverySeconds = 1f;
        public const float MinEverySeconds = 0.05f;
        public const float MaxEverySeconds = 10f;
        public const int DefaultTimes = 3;
        /// <summary>At least two runs in all (one run is no repeat).</summary>
        public const int MinTimes = 2;
        public const int MaxTimes = 50;

        public static readonly BoolParameter RepeatsParameter = new("Repeats", "Repeats", defaultValue: false);

        public static readonly FloatParameter EverySecondsParameter =
            new("EverySeconds", "Every (seconds)", DefaultEverySeconds, MinEverySeconds, MaxEverySeconds) { StoredDecimals = 2, DisplayDecimals = 2, Automatable = false };

        public static readonly OptionParameter<RepeatUntil> UntilParameter =
            new("Until", "Until", RepeatUntil.Forever, "Until it dies", "N times");

        /// <summary>The number of runs IN ALL, the first one included ("3" = the first run and 2 repeats).</summary>
        public static readonly IntParameter TimesParameter = new("Times", "Runs in all", DefaultTimes, MinTimes, MaxTimes) { Automatable = false };

        private static readonly Parameter[] Declared = { RepeatsParameter, EverySecondsParameter, UntilParameter, TimesParameter };

        public ParameterSet Settings { get; }

        public TimelineRepeat()
            : this(new ParameterSet(Declared))
        {
        }

        private TimelineRepeat(ParameterSet settings)
        {
            Settings = settings;
        }

        public bool Repeats
        {
            get => Settings.Get(RepeatsParameter);
            set => Settings.Set(RepeatsParameter, value);
        }

        public float EverySeconds
        {
            get => Settings.Get(EverySecondsParameter);
            set => Settings.Set(EverySecondsParameter, value);
        }

        public RepeatUntil Until
        {
            get => Settings.Get(UntilParameter);
            set => Settings.Set(UntilParameter, value);
        }

        public int Times
        {
            get => Settings.Get(TimesParameter);
            set => Settings.Set(TimesParameter, value);
        }

        public TimelineRepeat Clone() => new TimelineRepeat(Settings.Clone());

        /// <summary>
        /// The block's schedule for a first run on <paramref name="startTick"/> lasting <paramref name="windowTicks"/> ticks
        /// after it (0 for an instant block; a timed block's EndTick - StartTick), or a single run when this doesn't repeat.
        /// </summary>
        public static Schedule ScheduleFor(TimelineRepeat repeat, int startTick, int windowTicks) =>
            repeat != null && repeat.Repeats
                ? new Schedule(startTick, windowTicks, EffectiveEveryTicks(repeat.EverySeconds, windowTicks), repeat.Until == RepeatUntil.Times ? repeat.Times : Schedule.Forever)
                : new Schedule(startTick, windowTicks, 0, 1);

        /// <summary>
        /// "Every" in ticks: <see cref="TickRule.WaitTicks"/> (rounded, at least 1), and for a timed block at least its window
        /// plus 2 ticks (<see cref="MinEveryTicks"/>), so cycles never overlap and the window's end moment (the tick after the
        /// window) never falls inside the next cycle.
        /// </summary>
        public static int EffectiveEveryTicks(float everySeconds, int windowTicks) => Math.Max(TickRule.WaitTicks(everySeconds), MinEveryTicks(windowTicks));

        /// <summary>The shortest repeat for a window: 1 tick for an instant block; window + 2 ticks for a timed one.</summary>
        public static int MinEveryTicks(int windowTicks) => windowTicks > 0 ? windowTicks + 2 : 1;

        /// <summary>
        /// When a timeline block runs (stateless: the tick alone decides). Cycle k (k = 0.. , or 0..N-1) starts on
        /// <c>Start + k * Every</c>; an instant block runs on that tick, a timed block on every tick from it to
        /// <c>+ Window</c>, and a timed block's end moment is the tick after (<c>+ Window + 1</c>). A non-repeating block is
        /// one cycle (Every 0). The generated guards (<see cref="Condition"/>, <see cref="EndCondition"/>) are the same tests.
        /// </summary>
        public readonly struct Schedule
        {
            /// <summary><see cref="Count"/> of a block that repeats until the projectile dies.</summary>
            public const int Forever = -1;

            public int Start { get; }
            /// <summary>Ticks after <see cref="Start"/> the window lasts (0 = instant: one tick).</summary>
            public int Window { get; }
            /// <summary>Ticks between two cycle starts (0 = doesn't repeat).</summary>
            public int Every { get; }
            /// <summary>Runs in all, or <see cref="Forever"/>.</summary>
            public int Count { get; }

            public Schedule(int start, int window, int every, int count)
            {
                Start = start;
                Window = window;
                Every = every;
                Count = count;
            }

            public bool IsRepeating => Every > 0;

            /// <summary>The cycle whose window (or end moment, with <paramref name="offset"/>) holds <paramref name="tick"/>, or -1.</summary>
            private int CycleAt(int tick, int offset)
            {
                int sinceStart = tick - Start - offset;
                if (sinceStart < 0)
                    return -1;
                if (!IsRepeating)
                    return 0;
                int cycle = sinceStart / Every;
                return Count == Forever || cycle < Count ? cycle : -1;
            }

            /// <summary>Whether the block runs on <paramref name="tick"/> (instant: the cycle's first tick; timed: any tick of a cycle's window).</summary>
            public bool RunsOn(int tick)
            {
                int cycle = CycleAt(tick, 0);
                if (cycle < 0)
                    return false;
                int inCycle = tick - Start - (IsRepeating ? cycle * Every : 0);
                return inCycle <= Window;
            }

            /// <summary>Whether <paramref name="tick"/> is a cycle's end moment (the tick after its window; timed blocks).</summary>
            public bool IsEndTick(int tick)
            {
                int cycle = CycleAt(tick, Window + 1);
                if (cycle < 0)
                    return false;
                return tick - Start - Window - 1 - (IsRepeating ? cycle * Every : 0) == 0;
            }

            /// <summary>The cycle starts within <paramref name="lifetimeTicks"/> (the lane's ghost markers), the first one included.</summary>
            public System.Collections.Generic.IEnumerable<int> CycleStarts(int lifetimeTicks)
            {
                for (int cycle = 0; ; cycle++)
                {
                    if (!IsRepeating && cycle > 0)
                        yield break;
                    if (Count != Forever && cycle >= Count)
                        yield break;
                    int start = Start + (IsRepeating ? cycle * Every : 0);
                    if (start >= lifetimeTicks)
                        yield break;
                    yield return start;
                }
            }

            /// <summary>
            /// The generated test of <see cref="RunsOn"/> on <paramref name="tickVariable"/> (no parentheses around it). Not
            /// repeating: <c>t == S</c> (instant) / <c>t &gt;= S &amp;&amp; t &lt;= S + W</c> (timed), as before repeats existed.
            /// </summary>
            public string Condition(string tickVariable) => Test(tickVariable, 0, Window, instantForm: Window == 0);

            /// <summary>The generated test of <see cref="IsEndTick"/>.</summary>
            public string EndCondition(string tickVariable) => Test(tickVariable, Window + 1, 0, instantForm: true);

            private string Test(string t, int offset, int window, bool instantForm)
            {
                string first = Int(Start + offset);
                if (!IsRepeating)
                {
                    return instantForm
                        ? $"{t} == {first}"
                        : $"{t} >= {first} && {t} <= {Int(Start + offset + window)}";
                }

                string inCycle = $"({t} - {first}) % {Int(Every)}";
                string test = instantForm ? $"{t} >= {first} && {inCycle} == 0" : $"{t} >= {first} && {inCycle} <= {Int(window)}";
                if (Count != Forever)
                    test += $" && {t} < {Int(Start + offset + (Count * Every))}";
                return test;
            }

            private static string Int(int value) => value.ToString(CultureInfo.InvariantCulture);
        }
    }
}
