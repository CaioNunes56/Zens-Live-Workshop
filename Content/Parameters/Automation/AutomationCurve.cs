using System;
using System.Collections.Generic;

namespace ZensLiveWorkshop.Content.Parameters.Automation
{
    /// <summary>
    /// The points of one automation lane (Plans/AutomationTracks.md): a parameter's value as a function of the
    /// projectile's age. <see cref="PointCount"/> points joined by straight lines; each point has a
    /// <see cref="TimeOf">time</see> (a fraction of the lifetime, 0..1, so a lifetime change keeps the shape) and a
    /// <see cref="LevelOf">level</see> (0 = the parameter's minimum, 1 = its maximum). The first point stays at time 0
    /// and the last at time 1; the others can't pass their neighbours (<see cref="MovePoint"/>).
    /// <para>Lives in the owner's <see cref="ParameterSet"/> (<see cref="ParameterSet.SetAutomation"/>). The value at an
    /// age is <see cref="ValueAt"/>, the one rule the previewer, the in-world interpreter and the generated helper
    /// (CodeGeneration.GeneratedAutomation, same float operations) follow. See the automation-tracks pattern (DRAFT).</para>
    /// </summary>
    public sealed class AutomationCurve
    {
        /// <summary>Points of a lane (the prototype has no adding or removing).</summary>
        public const int PointCount = 5;

        private static int _nextOrder;

        private readonly float[] _times = new float[PointCount];
        private readonly float[] _levels = new float[PointCount];

        /// <summary>When the lane was added, compared with other lanes: the lanes are listed in this order.</summary>
        public int Order { get; }

        /// <summary>A new lane: the points evenly spread over the lifetime, all at <paramref name="level"/> (a flat line at the current value).</summary>
        public AutomationCurve(float level)
        {
            Order = _nextOrder++;
            float clamped = ClampLevel(level);
            for (int i = 0; i < PointCount; i++)
            {
                _times[i] = i / (float)(PointCount - 1);
                _levels[i] = clamped;
            }
        }

        private AutomationCurve(AutomationCurve source)
        {
            Order = source.Order;
            Array.Copy(source._times, _times, PointCount);
            Array.Copy(source._levels, _levels, PointCount);
        }

        /// <summary>
        /// A lane from saved points (Plans/ProjectSaveLoad.md), normalized like <see cref="MovePoint"/>: levels clamped into
        /// 0..1 (not a number = 0), the first time 0 and the last 1, each time between the previous one and 1 (not a number
        /// = the previous one). Gets the next <see cref="Order"/>, so lanes restored in their saved order keep it.
        /// <see cref="MovePoint"/> can't do this point by point: it holds each time between its current neighbours.
        /// Throws when the arrays don't hold exactly <see cref="PointCount"/> values (the reader checks first).
        /// </summary>
        public static AutomationCurve FromPoints(IReadOnlyList<float> times, IReadOnlyList<float> levels)
        {
            if (times == null || levels == null || times.Count != PointCount || levels.Count != PointCount)
                throw new ArgumentException($"A lane has exactly {PointCount} points.");

            AutomationCurve curve = new AutomationCurve(0f);
            for (int i = 0; i < PointCount; i++)
            {
                curve._levels[i] = ClampLevel(levels[i]);
                float earliest = i == 0 ? 0f : curve._times[i - 1];
                curve._times[i] = i == 0 ? 0f : i == PointCount - 1 ? 1f : float.IsFinite(times[i]) ? Math.Clamp(times[i], earliest, 1f) : earliest;
            }
            return curve;
        }

        /// <summary>Point <paramref name="index"/>'s time, as a fraction of the lifetime (0..1).</summary>
        public float TimeOf(int index) => _times[index];

        /// <summary>Point <paramref name="index"/>'s level, 0 (the parameter's minimum) to 1 (its maximum).</summary>
        public float LevelOf(int index) => _levels[index];

        /// <summary>
        /// Moves a point: the level is clamped into 0..1; the first and last points keep their time (0 and 1), the others
        /// stay between their neighbours' times.
        /// </summary>
        public void MovePoint(int index, float time, float level)
        {
            _levels[index] = ClampLevel(level);
            if (index == 0 || index == PointCount - 1)
                return;

            float earliest = _times[index - 1];
            float latest = _times[index + 1];
            _times[index] = float.IsFinite(time) ? Math.Clamp(time, earliest, latest) : _times[index];
        }

        /// <summary>A copy with the same points and the same <see cref="Order"/> (a block's config draft keeps its lane's place).</summary>
        public AutomationCurve Clone() => new AutomationCurve(this);

        /// <summary>
        /// Point <paramref name="index"/>'s value before the parameter's rounding: <c>min + level * (max - min)</c>. The
        /// generated helper's value table holds exactly these numbers.
        /// </summary>
        public float PointValue(int index, float min, float max) => min + (_levels[index] * (max - min));

        /// <summary>
        /// The raw (not yet rounded or clamped) value at <paramref name="progress"/> (age / lifetime): linear between the
        /// two points around it, the first point's value before it and the last point's after it. Twin of the generated
        /// <c>AutomationAt</c> helper (CodeGeneration.GeneratedAutomation): change both together.
        /// </summary>
        public float RawValueAt(float progress, float min, float max)
        {
            if (progress <= _times[0])
                return PointValue(0, min, max);

            for (int i = 1; i < PointCount; i++)
            {
                if (progress > _times[i])
                    continue;

                float span = _times[i] - _times[i - 1];
                float after = PointValue(i, min, max);
                if (span <= 0f)
                    return after;

                float before = PointValue(i - 1, min, max);
                float t = (progress - _times[i - 1]) / span;
                return before + ((after - before) * t);
            }
            return PointValue(PointCount - 1, min, max);
        }

        /// <summary>A projectile's progress through its life: <c>ageTicks / (float)lifetimeTicks</c> (generated: <c>ageTicks / (float)LifeTime</c>).</summary>
        public static float Progress(int ageTicks, int lifetimeTicks) => lifetimeTicks > 0 ? ageTicks / (float)lifetimeTicks : 0f;

        /// <summary>The parameter's value at an age, normalized by the parameter (clamped, rounded): what a projectile of that age reads.</summary>
        public object ValueAt(Parameter parameter, int ageTicks, int lifetimeTicks)
        {
            float raw = RawValueAt(Progress(ageTicks, lifetimeTicks), parameter.AutomationMin, parameter.AutomationMax);
            return parameter.NormalizeAutomated(raw);
        }

        private static float ClampLevel(float level) => float.IsFinite(level) ? Math.Clamp(level, 0f, 1f) : 0f;
    }
}
