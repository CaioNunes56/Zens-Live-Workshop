using System;
using System.Globalization;
using ZensLiveWorkshop.Content.UI.ControlPanels;

namespace ZensLiveWorkshop.Content.UI.Timeline
{
    /// <summary>
    /// Which ticks a timeline track shows for a lifetime: the labelled (major) step in seconds and how many minor steps
    /// divide it. Up to <see cref="BehaviourPanelLayout.WholeSecondsUpTo"/> seconds: a label every whole second
    /// ("0s 1s 2s 3s") with quarter-second minors; longer: the lifetime split in five labelled steps of five minors each.
    /// </summary>
    internal readonly struct TimelineScale
    {
        /// <summary>Keeps the tick that falls exactly on the lifetime despite float rounding (in minor steps).</summary>
        private const float RoundingTolerance = 0.001f;

        /// <summary>Seconds between two labelled ticks.</summary>
        public float MajorStep { get; }

        /// <summary>Minor steps in one major step (a tick is major when its index is a multiple of this).</summary>
        public int MinorsPerMajor { get; }

        /// <summary>Seconds between two ticks.</summary>
        public float MinorStep => MajorStep / MinorsPerMajor;

        private TimelineScale(float majorStep, int minorsPerMajor)
        {
            MajorStep = majorStep;
            MinorsPerMajor = minorsPerMajor;
        }

        public static TimelineScale For(float lifetimeSeconds)
        {
            if (lifetimeSeconds <= BehaviourPanelLayout.WholeSecondsUpTo)
                return new TimelineScale(1f, BehaviourPanelLayout.WholeSecondsMinorsPerMajor);

            return new TimelineScale(lifetimeSeconds / BehaviourPanelLayout.LongLifetimeMajors, BehaviourPanelLayout.LongLifetimeMinorsPerMajor);
        }

        /// <summary>Number of ticks from 0 s up to and including the last one that is not past the lifetime (0 without a lifetime).</summary>
        public int TickCount(float lifetimeSeconds)
        {
            if (lifetimeSeconds <= 0f)
                return 0;

            return (int)MathF.Floor((lifetimeSeconds / MinorStep) + RoundingTolerance) + 1;
        }

        /// <summary>Time of tick <paramref name="index"/>, in seconds.</summary>
        public float TimeOf(int index) => index * MinorStep;

        public bool IsMajor(int index) => index % MinorsPerMajor == 0;

        /// <summary>A major tick's label: seconds with up to two decimals and the unit ("2s", "7.5s"), culture-independent.</summary>
        public static string Label(float seconds) => seconds.ToString("0.##", CultureInfo.InvariantCulture) + "s";
    }
}
