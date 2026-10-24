using System;

namespace ZensLiveWorkshop.Content.Parameters
{
    /// <summary>A whole number in [<see cref="Min"/>, <see cref="Max"/>]: a slider without decimals, or an IntStepper with <see cref="UseStepper"/>.</summary>
    public class IntParameter : Parameter<int>
    {
        public int Min { get; }

        public int Max { get; }

        /// <summary>Shown as "- value +" buttons (IntStepper) instead of a slider.</summary>
        public bool UseStepper { get; init; }

        public IntParameter(string key, string label, int defaultValue, int min, int max)
            : base(key, label, defaultValue)
        {
            Min = min;
            Max = Math.Max(min, max);
        }

        public override int Normalize(int value) => Math.Clamp(value, Min, Max);

        /// <summary>Accepts any number; a fractional one is rounded to the nearest whole number (MathF.Round, as the slider does).</summary>
        protected override bool TryConvert(object value, out int converted, out string error)
        {
            if (NumberConversion.TryToDouble(value, out double number) && double.IsFinite(number))
            {
                converted = (int)Math.Clamp(Math.Round(number), int.MinValue, int.MaxValue);
                error = null;
                return true;
            }

            converted = 0;
            error = $"{Key} expects a whole number, not {Describe(value)}.";
            return false;
        }
    }
}
