using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using ZensLiveWorkshop.Content.Parameters;
using ZensLiveWorkshop.Content.Parameters.Automation;
using ZensLiveWorkshop.Content.Workshop;

namespace ZensLiveWorkshop.Content.CodeGeneration
{
    /// <summary>
    /// The automation lanes of the projectile file being generated (Plans/AutomationTracks.md). One per
    /// <see cref="WeaponCompiler.GenerateProjectileCode"/> (<see cref="Begin"/>); <see cref="GeneratedParameterValue"/>, the one
    /// emitter for parameter values, asks it for the call of an automated parameter (<see cref="Call"/>), so each
    /// automated parameter gets one helper method, <c>{Key}Automation{n}(int ageTicks)</c>, however many places use it.
    /// The helpers (<see cref="Helpers"/>, written once by WeaponCompiler after the other helpers) hold the lane's points as
    /// constants and compute exactly what <see cref="AutomationCurve.ValueAt"/> computes: the progress
    /// <c>ageTicks / (float)LifeTime</c>, the shared <c>AutomationAt</c> interpolation (twin of
    /// <see cref="AutomationCurve.RawValueAt"/>), then the parameter's clamp and rounding.
    /// <para>The age argument follows the hook being written (<see cref="InHook"/>): AI's <c>elapsedTicks</c>, OnKill's
    /// <see cref="GeneratedCodeConstants.ElapsedTicksInOnKill"/>, otherwise <see cref="GeneratedCodeConstants.ElapsedTicksInAnyHook"/>.
    /// Without automation nothing here is written, so the file is the same as before automation existed.</para>
    /// </summary>
    internal sealed class GeneratedAutomation
    {
        /// <summary>The shared interpolation helper's name.</summary>
        public const string InterpolationMethod = "AutomationAt";
        private const string MethodSuffix = "Automation";
        private const string TimesSuffix = "Times";
        private const string ValuesSuffix = "Values";
        private const string AgeParameter = "ageTicks";

        [ThreadStatic]
        private static GeneratedAutomation _current;
        [ThreadStatic]
        private static string _ageExpression;

        private readonly List<Lane> _lanes = new List<Lane>();

        /// <summary>The file being generated, or null outside <see cref="WeaponCompiler.GenerateProjectileCode"/> (every value is then a literal).</summary>
        public static GeneratedAutomation Current => _current;

        /// <summary>The projectile's age in the hook being written (see <see cref="InHook"/>).</summary>
        public static string AgeExpression => _ageExpression ?? GeneratedCodeConstants.ElapsedTicksInAnyHook;

        /// <summary>Whether any parameter of this file is automated (some call was made).</summary>
        public bool HasLanes => _lanes.Count > 0;

        /// <summary>Starts collecting the lanes of one generated file, until the scope is disposed.</summary>
        public static Session Begin()
        {
            Session previous = new Session(_current, _ageExpression);
            _current = new GeneratedAutomation();
            _ageExpression = null;
            return previous;
        }

        /// <summary>While the scope lives, automated values are called with <paramref name="ageExpression"/> (the hook's age).</summary>
        public static AgeScope InHook(string ageExpression)
        {
            AgeScope previous = new AgeScope(_ageExpression);
            _ageExpression = ageExpression;
            return previous;
        }

        /// <summary>
        /// The call that gives <paramref name="parameter"/>'s automated value (of <paramref name="settings"/>) at the current
        /// hook's age, e.g. <c>SplashRadiusAutomation0(elapsedTicks)</c>; registers its helper the first time.
        /// </summary>
        public string Call(ParameterSet settings, Parameter parameter)
        {
            Lane lane = _lanes.FirstOrDefault(existing => ReferenceEquals(existing.Settings, settings) && ReferenceEquals(existing.Parameter, parameter));
            if (lane == null)
            {
                AutomationCurve curve = settings.GetAutomation(parameter)
                    ?? throw new InvalidOperationException($"{parameter.Key} is not automated.");
                lane = new Lane(settings, parameter, curve, parameter.Key + MethodSuffix + _lanes.Count.ToString(CultureInfo.InvariantCulture));
                _lanes.Add(lane);
            }
            return $"{lane.Method}({Argument(AgeExpression)})";
        }

        /// <summary>The shared interpolation, then one helper per lane (values, clamp and rounding); empty without lanes.</summary>
        public IEnumerable<GeneratedHelper> Helpers()
        {
            if (_lanes.Count == 0)
                yield break;

            yield return new GeneratedHelper(InterpolationMethod, Lines(
                "",
                "/// <summary>An automation lane's value at a progress through the lifetime (0..1): linear between the two points around it.</summary>",
                $"private static float {InterpolationMethod}(float[] times, float[] values, float progress)",
                "{",
                "\tif (progress <= times[0])",
                "\t{",
                "\t\treturn values[0];",
                "\t}",
                "\tfor (int i = 1; i < times.Length; i++)",
                "\t{",
                "\t\tif (progress > times[i])",
                "\t\t{",
                "\t\t\tcontinue;",
                "\t\t}",
                "\t\tfloat span = times[i] - times[i - 1];",
                "\t\tif (span <= 0f)",
                "\t\t{",
                "\t\t\treturn values[i];",
                "\t\t}",
                "\t\tfloat t = (progress - times[i - 1]) / span;",
                "\t\treturn values[i - 1] + ((values[i] - values[i - 1]) * t);",
                "\t}",
                "\treturn values[values.Length - 1];",
                "}"));

            foreach (Lane lane in _lanes)
            {
                yield return new GeneratedHelper(lane.Method, LaneSource(lane));
            }
        }

        /// <summary>Writes <see cref="Helpers"/> (nothing without lanes).</summary>
        public void AppendHelpers(StringBuilder builder)
        {
            foreach (GeneratedHelper helper in Helpers())
            {
                builder.Append(helper.Source);
            }
        }

        private static string LaneSource(Lane lane)
        {
            Parameter parameter = lane.Parameter;
            string label = AutomationTargets.LabelOf(lane.Settings, parameter);
            float min = parameter.AutomationMin;
            float max = parameter.AutomationMax;
            string times = string.Join(", ", Enumerable.Range(0, AutomationCurve.PointCount).Select(i => GeneratedCodeFormat.Float(lane.Curve.TimeOf(i))));
            string values = string.Join(", ", Enumerable.Range(0, AutomationCurve.PointCount).Select(i => GeneratedCodeFormat.Float(lane.Curve.PointValue(i, min, max))));
            string timesField = lane.Method + TimesSuffix;
            string valuesField = lane.Method + ValuesSuffix;
            string interpolation = $"{InterpolationMethod}({timesField}, {valuesField}, {AgeParameter} / (float)LifeTime)";

            List<string> lines = new List<string>
            {
                "",
                $"// Automation lane \"{label}\": points over the lifetime (fractions of it) and their values, joined by straight lines.",
                $"private static readonly float[] {timesField} = {{ {times} }};",
                $"private static readonly float[] {valuesField} = {{ {values} }};",
                "",
                $"/// <summary>\"{label}\" at the projectile's age, in ticks (the workshop's automation lane).</summary>",
            };

            switch (parameter)
            {
                case IntParameter whole:
                    lines.Add($"private int {lane.Method}(int {AgeParameter})");
                    lines.Add("{");
                    lines.Add($"\tfloat value = {interpolation};");
                    lines.Add($"\treturn Math.Clamp((int)MathF.Round(value), {Int(whole.Min)}, {Int(whole.Max)});");
                    lines.Add("}");
                    break;

                case FloatParameter number:
                    string clamped = $"Math.Clamp(value, {GeneratedCodeFormat.Float(number.Min)}, {GeneratedCodeFormat.Float(number.Max)})";
                    lines.Add($"private float {lane.Method}(int {AgeParameter})");
                    lines.Add("{");
                    lines.Add($"\tfloat value = {interpolation};");
                    lines.Add(number.StoredDecimals.HasValue
                        ? $"\treturn MathF.Round({clamped}, {Int(number.StoredDecimals.Value)});"
                        : $"\treturn {clamped};");
                    lines.Add("}");
                    break;

                default:
                    throw new InvalidOperationException($"{parameter.Key}: only number parameters can be automated.");
            }
            return Lines(lines.ToArray());
        }

        /// <summary>The age as a method argument: "(LifeTime - Projectile.timeLeft)" loses its outer parentheses.</summary>
        private static string Argument(string ageExpression)
        {
            if (ageExpression.Length > 1 && ageExpression[0] == '(' && ageExpression[^1] == ')' && ageExpression.IndexOf(')') == ageExpression.Length - 1)
                return ageExpression.Substring(1, ageExpression.Length - 2);
            return ageExpression;
        }

        private static string Int(int value) => value.ToString(CultureInfo.InvariantCulture);

        /// <summary>Class-member lines (2 tabs), a blank line stays empty: the GeneratedHelper source format.</summary>
        private static string Lines(params string[] lines)
        {
            StringBuilder builder = new StringBuilder();
            foreach (string line in lines)
            {
                builder.AppendLine(line.Length == 0 ? string.Empty : "\t\t" + line);
            }
            return builder.ToString();
        }

        private sealed class Lane
        {
            public ParameterSet Settings { get; }
            public Parameter Parameter { get; }
            public AutomationCurve Curve { get; }
            public string Method { get; }

            public Lane(ParameterSet settings, Parameter parameter, AutomationCurve curve, string method)
            {
                Settings = settings;
                Parameter = parameter;
                Curve = curve;
                Method = method;
            }
        }

        /// <summary>Ends a <see cref="Begin"/>: puts back the previous file (none) and hook age.</summary>
        public readonly struct Session : IDisposable
        {
            private readonly GeneratedAutomation _previous;
            private readonly string _previousAge;

            internal Session(GeneratedAutomation previous, string previousAge)
            {
                _previous = previous;
                _previousAge = previousAge;
            }

            public void Dispose()
            {
                _current = _previous;
                _ageExpression = _previousAge;
            }
        }

        /// <summary>Ends an <see cref="InHook"/>.</summary>
        public readonly struct AgeScope : IDisposable
        {
            private readonly string _previousAge;

            internal AgeScope(string previousAge)
            {
                _previousAge = previousAge;
            }

            public void Dispose()
            {
                _ageExpression = _previousAge;
            }
        }
    }
}
