using System;
using System.Globalization;

namespace ZensLiveWorkshop.Content.Parameters
{
    /// <summary>
    /// A number in [<see cref="Min"/>, <see cref="Max"/>], shown as a slider. Values are clamped and, with
    /// <see cref="StoredDecimals"/>, rounded when stored, so the previewer and the generated code read the same number.
    /// </summary>
    public class FloatParameter : Parameter<float>
    {
        private readonly float _max;

        public float Min { get; }

        /// <summary>Upper bound: the declared maximum, or <see cref="DynamicMax"/> when that is larger.</summary>
        public float Max => DynamicMax != null ? Math.Max(_max, DynamicMax()) : _max;

        /// <summary>
        /// Upper bound that follows other workshop settings (e.g. the projectile's lifetime), read each time a value is
        /// stored or a control is built. The declared maximum stays the smallest upper bound.
        /// </summary>
        public Func<float> DynamicMax { get; init; }

        /// <summary>Decimals the stored value is rounded to (0 = whole numbers); null = not rounded.</summary>
        public int? StoredDecimals { get; init; }

        /// <summary>Decimals the slider shows; null = the slider's default. Display only.</summary>
        public int? DisplayDecimals { get; init; }

        public FloatParameter(string key, string label, float defaultValue, float min, float max)
            : base(key, label, defaultValue)
        {
            Min = min;
            _max = max;
        }

        protected override bool CanBeAutomated => true;

        public override float AutomationMin => Min;

        public override float AutomationMax => Max;

        /// <summary>Clamped into [Min, Max], then rounded to <see cref="StoredDecimals"/> (<see cref="Normalize"/>).</summary>
        public override object NormalizeAutomated(float raw) => Normalize(raw);

        public override float Normalize(float value)
        {
            if (!float.IsFinite(value))
                return Default;

            value = Math.Clamp(value, Min, Max);
            return StoredDecimals.HasValue ? Round(value, StoredDecimals.Value) : value;
        }

        /// <summary>Rounds to <paramref name="decimals"/> (MathF.Round, to even) and turns -0 into 0, so generated code never shows "-0f".</summary>
        public static float Round(float value, int decimals)
        {
            float rounded = MathF.Round(value, decimals);
            return rounded == 0f ? 0f : rounded;
        }

        protected override bool TryConvert(object value, out float converted, out string error)
        {
            if (NumberConversion.TryToDouble(value, out double number) && double.IsFinite(number))
            {
                converted = (float)number;
                error = null;
                return true;
            }

            converted = 0f;
            error = $"{Key} expects a number, not {Describe(value)}.";
            return false;
        }
    }

    /// <summary>Reads numbers that arrive as any numeric type or as invariant text (save files, AI answers).</summary>
    internal static class NumberConversion
    {
        public static bool TryToDouble(object value, out double number)
        {
            switch (value)
            {
                case float f: number = f; return true;
                case double d: number = d; return true;
                case int i: number = i; return true;
                case long l: number = l; return true;
                case short s: number = s; return true;
                case byte b: number = b; return true;
                case decimal m: number = (double)m; return true;
                case string text: return double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out number);
                default: number = 0d; return false;
            }
        }
    }
}
