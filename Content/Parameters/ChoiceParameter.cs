using System;
using System.Collections.Generic;
using System.Linq;

namespace ZensLiveWorkshop.Content.Parameters
{
    /// <summary>One option of a <see cref="ChoiceParameter"/>: its stable key (the stored value), English label and optional explanation.</summary>
    public readonly struct ParameterChoice
    {
        public string Key { get; }

        public string Label { get; }

        /// <summary>Shown under the toggle while the option is selected; null for none.</summary>
        public string Description { get; }

        public ParameterChoice(string key, string label, string description = null)
        {
            Key = key;
            Label = label ?? key;
            Description = description;
        }
    }

    /// <summary>
    /// One of a list of options that is only known at run time, e.g. the registered Branch conditions
    /// (Behavior.Conditions.BehaviorConditionLoader): an <see cref="OptionParameter{TEnum}"/> for an open set. The value is
    /// the option's <see cref="ParameterChoice.Key"/> (a string, the stable value in save files and AI answers), shown as a
    /// row of option buttons (OptionToggle) like an enum option. The options are read from <c>choices</c> every time, so
    /// options registered after the descriptor was created (tModLoader loads content after static fields initialize)
    /// appear too. An unknown key normalizes to the default.
    /// </summary>
    public class ChoiceParameter : Parameter<string>, IOptionParameter
    {
        private readonly Func<IReadOnlyList<ParameterChoice>> _choices;

        public float OptionWidth { get; init; } = IOptionParameter.DefaultOptionWidth;

        public OptionPresentation Presentation { get; init; } = OptionPresentation.Toggle;

        /// <summary>Choices use the default text colour.</summary>
        public Microsoft.Xna.Framework.Color? OptionColor(int index) => null;

        /// <param name="defaultKey">The option selected by default. It need not be registered yet: until it is, every value normalizes to it.</param>
        /// <param name="choices">The current options, in menu order.</param>
        public ChoiceParameter(string key, string label, string defaultKey, Func<IReadOnlyList<ParameterChoice>> choices)
            : base(key, label, defaultKey)
        {
            _choices = choices ?? throw new ArgumentNullException(nameof(choices));
        }

        /// <summary>The options right now, in menu order.</summary>
        public IReadOnlyList<ParameterChoice> Choices => _choices() ?? Array.Empty<ParameterChoice>();

        public IReadOnlyList<string> OptionLabels => Choices.Select(choice => choice.Label).ToList();

        /// <summary>Keeps a registered key; anything else (unknown, null) becomes <see cref="Parameter{T}.Default"/>.</summary>
        public override string Normalize(string value) => Find(value, StringComparison.Ordinal) ?? Default;

        public int IndexIn(ParameterSet values)
        {
            string selected = values.Get(this);
            IReadOnlyList<ParameterChoice> choices = Choices;
            for (int i = 0; i < choices.Count; i++)
            {
                if (choices[i].Key == selected)
                    return i;
            }
            return 0;
        }

        public void SelectIndex(ParameterSet values, int index)
        {
            IReadOnlyList<ParameterChoice> choices = Choices;
            if (index >= 0 && index < choices.Count)
                values.Set(this, choices[index].Key);
        }

        public string DescriptionIn(ParameterSet values)
        {
            string selected = values.Get(this);
            return Choices.FirstOrDefault(choice => choice.Key == selected).Description;
        }

        /// <summary>Accepts a registered key in any case (stored with the registered spelling).</summary>
        protected override bool TryConvert(object value, out string converted, out string error)
        {
            if (value is string text && Find(text, StringComparison.OrdinalIgnoreCase) is string key)
            {
                converted = key;
                error = null;
                return true;
            }

            converted = Default;
            error = $"{Key} expects one of {string.Join(", ", Choices.Select(choice => choice.Key))}, not {Describe(value)}.";
            return false;
        }

        private string Find(string key, StringComparison comparison)
        {
            if (key == null)
                return null;

            foreach (ParameterChoice choice in Choices)
            {
                if (string.Equals(choice.Key, key, comparison))
                    return choice.Key;
            }
            return null;
        }
    }
}
