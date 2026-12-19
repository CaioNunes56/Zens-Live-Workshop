using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ZensLiveWorkshop.Content.Parameters
{
    /// <summary>What the config menu needs from any <see cref="OptionParameter{TEnum}"/> without knowing its enum type.</summary>
    public interface IOptionParameter
    {
        /// <summary>Default <see cref="OptionWidth"/> (pixels).</summary>
        public const float DefaultOptionWidth = 120f;

        /// <summary>One label per option, in the enum's declaration order.</summary>
        IReadOnlyList<string> OptionLabels { get; }

        /// <summary>Width of one option button in the toggle row (pixels). A layout hint, so each menu looks as designed.</summary>
        float OptionWidth { get; }

        int IndexIn(ParameterSet values);

        void SelectIndex(ParameterSet values, int index);

        /// <summary>A line explaining the selected option, shown under the toggle; null when it needs none.</summary>
        string DescriptionIn(ParameterSet values);

        /// <summary>How the menus show the options: a row of buttons (default) or a dropdown list (many options).</summary>
        OptionPresentation Presentation { get; }

        /// <summary>The colour of an option's text (e.g. a rarity's colour), read every frame; null = the default text colour.</summary>
        Color? OptionColor(int index);
    }

    /// <summary>How an option parameter's choices are shown (UI.Components.ParameterControls).</summary>
    public enum OptionPresentation
    {
        /// <summary>A row of option buttons (OptionToggle): every option visible, for a few options.</summary>
        Toggle,

        /// <summary>A button showing the selected option that opens the list (Dropdown), for many options.</summary>
        Dropdown,
    }

    /// <summary>
    /// One of the values of <typeparamref name="TEnum"/>, shown as a row of option buttons (OptionToggle). The enum
    /// member names are the stable values in save files and AI answers (and the future localization keys of the
    /// options), so never rename one that shipped; the labels are the English text.
    /// </summary>
    public class OptionParameter<TEnum> : Parameter<TEnum>, IOptionParameter where TEnum : struct, Enum
    {
        /// <summary>Default <see cref="OptionWidth"/>.</summary>
        public const float DefaultOptionWidth = IOptionParameter.DefaultOptionWidth;

        private static readonly TEnum[] Values = Enum.GetValues<TEnum>();

        private readonly string[] _labels;
        private readonly string[] _descriptions = Array.Empty<string>();

        public IReadOnlyList<string> OptionLabels => _labels;

        public float OptionWidth { get; init; } = DefaultOptionWidth;

        public OptionPresentation Presentation { get; init; } = OptionPresentation.Toggle;

        /// <summary>Optional text colour per option (e.g. the rarity colours), called every frame; null = default text colour.</summary>
        public Func<TEnum, Color> OptionColors { get; init; }

        public Color? OptionColor(int index) =>
            OptionColors != null && index >= 0 && index < Values.Length ? OptionColors(Values[index]) : null;

        /// <summary>Optional explanation per option (same order as the labels; null entries for none).</summary>
        public IReadOnlyList<string> OptionDescriptions
        {
            get => _descriptions;
            init
            {
                if (value.Count != Values.Length)
                    throw new ArgumentException($"{Key}: one description (or null) per option.");
                _descriptions = new List<string>(value).ToArray();
            }
        }

        /// <param name="optionLabels">One per enum member, in <c>Enum.GetValues</c> order: declaration order when the
        /// members are numbered 0, 1, 2... (it sorts by the unsigned value, so a negative member comes last).</param>
        public OptionParameter(string key, string label, TEnum defaultValue, params string[] optionLabels)
            : base(key, label, defaultValue)
        {
            if (optionLabels.Length != Values.Length)
                throw new ArgumentException($"{key}: one label per {typeof(TEnum).Name} member ({Values.Length}), got {optionLabels.Length}.");
            _labels = optionLabels;
        }

        /// <summary>Visibility rule: "the owner's value of this parameter is one of <paramref name="options"/>".</summary>
        public Func<ParameterSet, bool> IsAnyOf(params TEnum[] options) =>
            values => Array.IndexOf(options, values.Get(this)) >= 0;

        public override TEnum Normalize(TEnum value) => Enum.IsDefined(value) ? value : Default;

        public int IndexIn(ParameterSet values) => Math.Max(0, Array.IndexOf(Values, values.Get(this)));

        public void SelectIndex(ParameterSet values, int index)
        {
            if (index >= 0 && index < Values.Length)
                values.Set(this, Values[index]);
        }

        public string DescriptionIn(ParameterSet values)
        {
            int index = IndexIn(values);
            return index < _descriptions.Length ? _descriptions[index] : null;
        }

        /// <summary>Also accepts the member name (any case) or the member's number, as long as it is a defined member.</summary>
        protected override bool TryConvert(object value, out TEnum converted, out string error)
        {
            error = null;
            if (value is TEnum typed && Enum.IsDefined(typed))
            {
                converted = typed;
                return true;
            }
            // Names only: Enum.TryParse would also take "1" or "Mode1, Mode2".
            if (value is string name && name.Length > 0 && char.IsLetter(name[0]) && !name.Contains(',')
                && Enum.TryParse(name, true, out converted) && Enum.IsDefined(converted))
                return true;
            if (value is not string && NumberConversion.TryToDouble(value, out double number) && number == Math.Floor(number))
            {
                converted = (TEnum)Enum.ToObject(typeof(TEnum), (long)number);
                if (Enum.IsDefined(converted))
                    return true;
            }

            converted = Default;
            error = $"{Key} expects one of {string.Join(", ", Enum.GetNames<TEnum>())}, not {Describe(value)}.";
            return false;
        }
    }
}
