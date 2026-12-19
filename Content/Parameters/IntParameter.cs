using System;

namespace ZensLiveWorkshop.Content.Parameters
{
    /// <summary>Which control the config menus build for an <see cref="IntParameter"/> (UI.Components.ParameterControls).</summary>
    public enum IntControl
    {
        /// <summary>A LinearSlider without decimals.</summary>
        Slider,

        /// <summary>"- value +" buttons (IntStepper), for small ranges.</summary>
        Stepper,

        /// <summary>A box the number is typed into (NumberField), for large ranges and exact values.</summary>
        Field,

        /// <summary>An amount of copper typed as platinum / gold / silver / copper boxes (CoinPriceField), for prices.</summary>
        Coins,
    }

    /// <summary>A whole number in [<see cref="Min"/>, <see cref="Max"/>], shown with the control chosen by <see cref="Control"/>.</summary>
    public class IntParameter : Parameter<int>
    {
        public int Min { get; }

        public int Max { get; }

        /// <summary>The control the menus show: a slider by default.</summary>
        public IntControl Control { get; init; } = IntControl.Slider;

        public IntParameter(string key, string label, int defaultValue, int min, int max)
            : base(key, label, defaultValue)
        {
            Min = min;
            Max = Math.Max(min, max);
        }

        public override int Normalize(int value) => Math.Clamp(value, Min, Max);

        protected override bool CanBeAutomated => true;

        public override float AutomationMin => Min;

        public override float AutomationMax => Max;

        /// <summary>Rounded to the nearest whole number (MathF.Round, as the slider does), then clamped.</summary>
        public override object NormalizeAutomated(float raw) => Normalize((int)MathF.Round(raw));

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
