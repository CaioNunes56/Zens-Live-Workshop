using System;
using Terraria.UI;
using ZensLiveWorkshop.Content.Parameters;

namespace ZensLiveWorkshop.Content.UI.Components
{
    /// <summary>
    /// Builds the standard control for one parameter, bound to a <see cref="ParameterSet"/>: FloatParameter =
    /// LinearSlider, IntParameter = LinearSlider without decimals (or IntStepper / NumberField / CoinPriceField, per its
    /// Control), BoolParameter = Checkbox, option = Dropdown when declared so and a popup host is given, else
    /// OptionToggle, DirectionParameter = CircularSlider. The control writes through the set, so every value is
    /// normalized (clamped, rounded) the same way as a value set by key. <see cref="ParameterEditor"/> lays a whole set
    /// out; custom layouts (e.g. the trigger-limit row) call <see cref="Create"/> per parameter.
    /// </summary>
    internal static class ParameterControls
    {
        public const float OptionToggleHeight = 30f;
        public const float DialRadius = 30f;
        /// <summary>Space above a CircularSlider, which draws its label above itself.</summary>
        public const float DialLabelSpace = 24f;

        /// <summary>
        /// The control for <paramref name="parameter"/>, or null for parameters without a standard control
        /// (<see cref="CustomParameter{T}"/>). <paramref name="userChanged"/> runs after the user changed the stored value.
        /// <paramref name="popupHost"/> shows a dropdown's list (<see cref="OptionPresentation.Dropdown"/>); without one,
        /// such an option is shown as the usual row of buttons.
        /// </summary>
        public static UIElement Create(Parameter parameter, ParameterSet values, Action<Parameter> userChanged = null, IPopupHost popupHost = null)
        {
            UIElement control = CreateControl(parameter, values, userChanged, popupHost);
            if (control == null)
                return null;

            // An automatable parameter's control greys out while an automation lane drives it (and shows its hint otherwise).
            if (parameter.Automatable)
                AutomationLock.AttachTo(control, values, parameter, parameter.Hint);
            else if (parameter.Hint != null)
                HoverHint.AttachTo(control, parameter.Hint);
            return control;
        }

        private static UIElement CreateControl(Parameter parameter, ParameterSet values, Action<Parameter> userChanged, IPopupHost popupHost)
        {
            switch (parameter)
            {
                case FloatParameter number:
                    LinearSlider slider = new LinearSlider(0f, 0f, number.Min, number.Max, number.Label);
                    if (number.DisplayDecimals.HasValue)
                        slider.Decimals = number.DisplayDecimals.Value;
                    slider.Value = values.Get(number);
                    slider.ValueChanged += value => Write(values, parameter, () => values.Set(number, value), userChanged);
                    return slider;

                case IntParameter whole when whole.Control == IntControl.Stepper:
                    IntStepper stepper = new IntStepper(whole.Label, values.Get(whole), whole.Min, whole.Max);
                    stepper.ValueChanged += value => Write(values, parameter, () => values.Set(whole, value), userChanged);
                    return stepper;

                case IntParameter whole when whole.Control == IntControl.Field:
                    NumberField field = new NumberField(whole.Label, values.Get(whole), whole.Min, whole.Max);
                    field.ValueChanged += value => Write(values, parameter, () => values.Set(whole, value), userChanged);
                    return field;

                case IntParameter whole when whole.Control == IntControl.Coins:
                    CoinPriceField coins = new CoinPriceField(whole.Label, values.Get(whole));
                    coins.ValueChanged += value => Write(values, parameter, () => values.Set(whole, value), userChanged);
                    return coins;

                case IntParameter whole:
                    LinearSlider wholeSlider = new LinearSlider(0f, 0f, whole.Min, whole.Max, whole.Label);
                    wholeSlider.Decimals = 0;
                    wholeSlider.Value = values.Get(whole);
                    wholeSlider.ValueChanged += value => Write(values, parameter, () => values.Set(whole, (int)MathF.Round(value)), userChanged);
                    return wholeSlider;

                case TextParameter text:
                    TextField textField = new TextField(text.Label, values.Get(text), text.MaxLength, text.AllowedCharacter);
                    textField.ValueChanged += value =>
                    {
                        Write(values, parameter, () => values.Set(text, value), userChanged);
                        // Show what was kept (trimmed, cut to length, or the default for nothing usable).
                        textField.SetValue(values.Get(text));
                    };
                    return textField;

                case BoolParameter flag:
                    Checkbox checkbox = new Checkbox(flag.Label, values.Get(flag));
                    checkbox.CheckedChanged += isChecked => Write(values, parameter, () => values.Set(flag, isChecked), userChanged);
                    return checkbox;

                case IOptionParameter option when option.Presentation == OptionPresentation.Dropdown && popupHost != null:
                    Dropdown dropdown = new Dropdown(parameter.Label, option.OptionLabels, option.IndexIn(values), option.OptionWidth, popupHost, option.OptionColor);
                    dropdown.SelectionChanged += index => Write(values, parameter, () => option.SelectIndex(values, index), userChanged);
                    return dropdown;

                case IOptionParameter option:
                    OptionToggle toggle = new OptionToggle(option.OptionLabels, option.IndexIn(values), option.OptionWidth, OptionToggleHeight);
                    toggle.SelectionChanged += index => Write(values, parameter, () => option.SelectIndex(values, index), userChanged);
                    return toggle;

                case DirectionParameter direction:
                    CircularSlider dial = new CircularSlider(0f, 0f, DialRadius, direction.Label, values.Get(direction));
                    dial.AngleChanged += angle => Write(values, parameter, () => values.Set(direction, angle), userChanged);
                    return dial;

                default:
                    return null;
            }
        }

        private static void Write(ParameterSet values, Parameter parameter, Action write, Action<Parameter> userChanged)
        {
            object before = values.GetValue(parameter);
            write();
            if (!Equals(before, values.GetValue(parameter)))
                userChanged?.Invoke(parameter);
        }
    }
}
