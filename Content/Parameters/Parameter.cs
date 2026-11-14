using System;

namespace ZensLiveWorkshop.Content.Parameters
{
    /// <summary>
    /// One setting a block, flow node or trigger limit declares: a stable key, an English label, a default and the rule
    /// that keeps values valid. Descriptors are immutable and shared (declare them <c>static readonly</c>); the values
    /// live in each owner's <see cref="ParameterSet"/>. The config menu builds its controls from them
    /// (UI.Components.ParameterEditor), and save/load, Tween and AI tuning read and write values by <see cref="Key"/>.
    /// See the parameters pattern (DRAFT).
    /// </summary>
    public abstract class Parameter
    {
        /// <summary>
        /// Stable identifier, unique within its owner: the name in save files, the Tween / AI field name and the base of
        /// the future localization key (Mods.ZensLiveWorkshop.{owner}.{Key}.Label). Never rename one that shipped.
        /// </summary>
        public string Key { get; }

        /// <summary>English label shown next to the control. Kept as the fallback once labels are localized by <see cref="Key"/>.</summary>
        public string Label { get; }

        /// <summary>When set, the parameter is only shown (and only matters) while this returns true for the owner's values, e.g. "only in By offset mode".</summary>
        public Func<ParameterSet, bool> VisibleWhen { get; init; }

        /// <summary>
        /// Optional text shown while the mouse is over the parameter's control (ParameterControls): a warning or an
        /// explanation that doesn't need room in the layout, e.g. what changing the lifetime does to the timeline.
        /// </summary>
        public string Hint { get; init; }

        private readonly bool _automatable;

        /// <summary>
        /// Whether an automation lane can bind this parameter (Plans/AutomationTracks.md): its value then follows the lane's
        /// points over the projectile's age (<see cref="Automation.AutomationCurve"/>). True by default for the kinds that
        /// can be automated (<see cref="CanBeAutomated"/>: numbers), false for the others; a declaration opts out with
        /// <c>Automatable = false</c> (the lifetime, use time...). Setting it to true on a kind that can't be automated
        /// leaves it false.
        /// </summary>
        public bool Automatable
        {
            get => _automatable;
            init => _automatable = value && CanBeAutomated;
        }

        /// <summary>Whether this kind of parameter has a range a lane can map onto (<see cref="AutomationMin"/> / <see cref="AutomationMax"/>).</summary>
        protected virtual bool CanBeAutomated => false;

        /// <summary>The value a lane's bottom (level 0) stands for. Only meaningful when <see cref="CanBeAutomated"/>.</summary>
        public virtual float AutomationMin => 0f;

        /// <summary>The value a lane's top (level 1) stands for. Only meaningful when <see cref="CanBeAutomated"/>.</summary>
        public virtual float AutomationMax => 0f;

        /// <summary>
        /// A lane's raw value (<see cref="Automation.AutomationCurve.RawValueAt"/>) as this parameter stores it: rounded and
        /// clamped by the parameter's own rule, so an automated value is always one the control could have set. The
        /// generated helper does the same (CodeGeneration.GeneratedAutomation).
        /// </summary>
        public virtual object NormalizeAutomated(float raw) =>
            throw new InvalidOperationException($"{Key} can't be automated.");

        public abstract Type ValueType { get; }

        public abstract object DefaultValue { get; }

        protected Parameter(string key, string label)
        {
            if (!IsValidKey(key))
                throw new ArgumentException($"Parameter key \"{key}\" must be a C#-style identifier (letters, digits, '_', not starting with a digit).", nameof(key));

            Key = key;
            Label = label ?? key;
            // A virtual call in the constructor: the overrides only return constants.
            _automatable = CanBeAutomated;
        }

        /// <summary>
        /// Converts <paramref name="value"/> (e.g. a double or string from a save file or an AI answer) to this parameter's
        /// type and makes it valid (clamped, rounded). False with a user-readable <paramref name="error"/> when it can't.
        /// </summary>
        public abstract bool TryNormalize(object value, out object normalized, out string error);

        /// <summary>A C#-style identifier: letters, digits and '_', not starting with a digit (also used for state slot keys).</summary>
        internal static bool IsValidKey(string key)
        {
            if (string.IsNullOrEmpty(key) || char.IsDigit(key[0]))
                return false;

            foreach (char c in key)
            {
                if (!char.IsLetterOrDigit(c) && c != '_')
                    return false;
            }
            return true;
        }
    }

    /// <summary>A parameter whose values are of type <typeparamref name="T"/>. Subclasses define conversion and the validity rule.</summary>
    public abstract class Parameter<T> : Parameter
    {
        public T Default { get; }

        public override Type ValueType => typeof(T);

        public override object DefaultValue => Default;

        /// <param name="defaultValue">Must already be valid (<see cref="Normalize"/> must not change it): checked when the owner's set is created.</param>
        protected Parameter(string key, string label, T defaultValue)
            : base(key, label)
        {
            Default = defaultValue;
        }

        /// <summary>Makes a value of the right type valid: clamped into range, rounded, wrapped... Never throws.</summary>
        public abstract T Normalize(T value);

        public sealed override bool TryNormalize(object value, out object normalized, out string error)
        {
            if (!TryConvert(value, out T converted, out error))
            {
                normalized = null;
                return false;
            }

            normalized = Normalize(converted);
            return true;
        }

        /// <summary>By default only accepts a <typeparamref name="T"/> (or null for reference types). Number and enum parameters also accept other numbers and names.</summary>
        protected virtual bool TryConvert(object value, out T converted, out string error)
        {
            if (value is T typed || (value == null && default(T) == null))
            {
                converted = value == null ? default : (T)value;
                error = null;
                return true;
            }

            converted = default;
            error = $"{Key} expects a {typeof(T).Name}, not {Describe(value)}.";
            return false;
        }

        protected static string Describe(object value) => value == null ? "nothing" : $"{value.GetType().Name} \"{value}\"";
    }
}
