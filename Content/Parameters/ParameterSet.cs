using System;
using System.Collections.Generic;
using ZensLiveWorkshop.Content.Parameters.Automation;

namespace ZensLiveWorkshop.Content.Parameters
{
    /// <summary>One value change in a <see cref="ParameterSet"/>: enough to undo it (set <see cref="OldValue"/> back on <see cref="Set"/>).</summary>
    public readonly struct ParameterChange
    {
        public ParameterSet Set { get; }

        public Parameter Parameter { get; }

        public object OldValue { get; }

        public object NewValue { get; }

        public ParameterChange(ParameterSet set, Parameter parameter, object oldValue, object newValue)
        {
            Set = set;
            Parameter = parameter;
            OldValue = oldValue;
            NewValue = newValue;
        }
    }

    /// <summary>
    /// The values of one owner's declared <see cref="Parameter"/>s (a block, a flow node, a trigger limit), in
    /// declaration order. Every write goes through the parameter's rule (clamp, round...), and a write that changes a
    /// value raises <see cref="Changed"/>. Typed access (<see cref="Get{T}"/> / <see cref="Set{T}"/>) backs the owner's
    /// C# properties; access by key (<see cref="GetValue(string)"/> / <see cref="TrySetValue(string, object, out string)"/>)
    /// is for save/load, Tween and AI tuning. <see cref="Clone"/> gives the config menu its draft.
    /// </summary>
    public sealed class ParameterSet
    {
        private readonly IReadOnlyList<Parameter> _parameters;
        /// <summary>Key -> index in <see cref="_parameters"/>; shared between a set and its clones (the parameter list never changes).</summary>
        private readonly Dictionary<string, int> _indexByKey;
        private readonly object[] _values;
        /// <summary>The automation lane of each parameter (null = none); allocated with the first lane.</summary>
        private AutomationCurve[] _automation;

        /// <summary>
        /// Raised after a value actually changed (not when a write leaves it as it was). Not copied by <see cref="Clone"/>.
        /// The hook for undo/redo and for anything that must follow a setting.
        /// </summary>
        public event Action<ParameterChange> Changed;

        /// <summary>The declared parameters, in declaration (menu) order.</summary>
        public IReadOnlyList<Parameter> Parameters => _parameters;

        /// <summary>Starts with every parameter at its default. Throws on a duplicate key or an invalid default (a declaration bug).</summary>
        public ParameterSet(IReadOnlyList<Parameter> parameters)
        {
            _parameters = parameters ?? Array.Empty<Parameter>();
            _indexByKey = new Dictionary<string, int>(StringComparer.Ordinal);
            _values = new object[_parameters.Count];

            for (int i = 0; i < _parameters.Count; i++)
            {
                Parameter parameter = _parameters[i];
                if (!_indexByKey.TryAdd(parameter.Key, i))
                    throw new ArgumentException($"Two parameters share the key \"{parameter.Key}\".", nameof(parameters));

                if (!parameter.TryNormalize(parameter.DefaultValue, out object normalizedDefault, out string error) || !Equals(normalizedDefault, parameter.DefaultValue))
                    throw new ArgumentException($"The default of \"{parameter.Key}\" is not a valid value for it. {error}", nameof(parameters));

                _values[i] = parameter.DefaultValue;
            }
        }

        private ParameterSet(ParameterSet source)
        {
            _parameters = source._parameters;
            _indexByKey = source._indexByKey;
            _values = (object[])source._values.Clone();
            if (source._automation != null)
            {
                _automation = new AutomationCurve[source._automation.Length];
                for (int i = 0; i < _automation.Length; i++)
                {
                    _automation[i] = source._automation[i]?.Clone();
                }
            }
        }

        /// <summary>
        /// The value a reader sees: the base value, or, while an <see cref="AutomationClock"/> is set (a projectile's code
        /// is running) and the parameter is automated, the lane's value at that projectile's age.
        /// </summary>
        public T Get<T>(Parameter<T> parameter) => (T)ValueAt(IndexOf(parameter));

        /// <summary>The value the user set (the control's value), ignoring automation even inside a clock (e.g. the base a launch value is scaled by).</summary>
        public T GetBase<T>(Parameter<T> parameter) => (T)_values[IndexOf(parameter)];

        /// <summary><see cref="GetBase{T}"/> without the type: what a saved project stores (never a lane's value).</summary>
        public object GetBaseValue(Parameter parameter) => _values[IndexOf(parameter)];

        // ---------------------------------------------------------------- automation (Plans/AutomationTracks.md)

        /// <summary>Whether an automation lane is bound to <paramref name="parameter"/>.</summary>
        public bool IsAutomated(Parameter parameter) => GetAutomation(parameter) != null;

        /// <summary>The lane bound to <paramref name="parameter"/>, or null.</summary>
        public AutomationCurve GetAutomation(Parameter parameter) => _automation?[IndexOf(parameter)];

        /// <summary>Binds a lane to <paramref name="parameter"/> (null removes it). Throws for a parameter that isn't <see cref="Parameter.Automatable"/>.</summary>
        public void SetAutomation(Parameter parameter, AutomationCurve curve)
        {
            int index = IndexOf(parameter);
            if (curve != null && !parameter.Automatable)
                throw new ArgumentException($"The parameter \"{parameter.Key}\" can't be automated.", nameof(parameter));

            if (curve == null && _automation == null)
                return;

            _automation ??= new AutomationCurve[_values.Length];
            _automation[index] = curve;
        }

        /// <summary>Every automated parameter of this set with its lane, in declaration order.</summary>
        public IEnumerable<(Parameter Parameter, AutomationCurve Curve)> Automations
        {
            get
            {
                if (_automation == null)
                    yield break;

                for (int i = 0; i < _automation.Length; i++)
                {
                    if (_automation[i] != null)
                        yield return (_parameters[i], _automation[i]);
                }
            }
        }

        private object ValueAt(int index)
        {
            if (_ruleReads != null)
                _ruleReads[index] = true;

            AutomationCurve curve = _automation?[index];
            if (curve != null && AutomationClock.TryGet(out int ageTicks, out int lifetimeTicks))
                return curve.ValueAt(_parameters[index], ageTicks, lifetimeTicks);

            return _values[index];
        }

        /// <summary>Stores the normalized value (clamped, rounded...) and raises <see cref="Changed"/> if it differs from the current one.</summary>
        public void Set<T>(Parameter<T> parameter, T value) => Store(IndexOf(parameter), parameter.Normalize(value));

        /// <summary>The value a reader sees, like <see cref="Get{T}"/> (automated inside an <see cref="AutomationClock"/>).</summary>
        public object GetValue(Parameter parameter) => ValueAt(IndexOf(parameter));

        /// <summary>The current value of the parameter with <paramref name="key"/> (like <see cref="Get{T}"/>); throws for an unknown key.</summary>
        public object GetValue(string key) =>
            _indexByKey.TryGetValue(key, out int index) ? ValueAt(index) : throw new KeyNotFoundException($"No parameter with the key \"{key}\".");

        /// <summary>Converts and normalizes <paramref name="value"/> (see <see cref="Parameter.TryNormalize"/>), then stores it. False with a reason when the parameter can't take it.</summary>
        public bool TrySetValue(Parameter parameter, object value, out string error)
        {
            int index = IndexOf(parameter);
            if (!parameter.TryNormalize(value, out object normalized, out error))
                return false;

            Store(index, normalized);
            return true;
        }

        /// <summary>Same, by key (save/load, Tween, AI). False for an unknown key or a value the parameter can't take; out-of-range numbers are clamped, not refused.</summary>
        public bool TrySetValue(string key, object value, out string error)
        {
            if (!TryFind(key, out Parameter parameter))
            {
                error = $"No parameter with the key \"{key}\".";
                return false;
            }
            return TrySetValue(parameter, value, out error);
        }

        public bool TryFind(string key, out Parameter parameter)
        {
            if (key != null && _indexByKey.TryGetValue(key, out int index))
            {
                parameter = _parameters[index];
                return true;
            }
            parameter = null;
            return false;
        }

        /// <summary>
        /// Whether the parameter currently applies (its <see cref="Parameter.VisibleWhen"/> rule; always true without one).
        /// A rule that reads an automated parameter of this set (Plans/AutomationTracks.md) counts as "it could be anything":
        /// the parameter is shown whatever the rule says, since the automated value changes during the flight (Particles'
        /// aim shows while its spread follows a lane). The reads are recorded while the rule runs.
        /// </summary>
        public bool IsVisible(Parameter parameter)
        {
            if (parameter.VisibleWhen == null)
                return true;

            bool[] previousReads = _ruleReads;
            _ruleReads = new bool[_values.Length];
            try
            {
                bool visible = parameter.VisibleWhen(this);
                for (int i = 0; i < _ruleReads.Length; i++)
                {
                    if (_ruleReads[i] && _automation?[i] != null)
                        return true;
                }
                return visible;
            }
            finally
            {
                _ruleReads = previousReads;
            }
        }

        /// <summary>While a VisibleWhen rule runs (<see cref="IsVisible"/>): which of this set's values it read.</summary>
        private bool[] _ruleReads;

        /// <summary>A copy with the same parameters, values and automation lanes (copied, same order), and no <see cref="Changed"/> subscribers.</summary>
        public ParameterSet Clone() => new ParameterSet(this);

        /// <summary>Takes every value of <paramref name="source"/>, which must come from the same declaration; raises <see cref="Changed"/> for each one that differs.</summary>
        public void CopyFrom(ParameterSet source)
        {
            if (!ReferenceEquals(source._parameters, _parameters))
                throw new ArgumentException("Can only copy values between sets of the same declared parameters.", nameof(source));

            for (int i = 0; i < _values.Length; i++)
            {
                Store(i, source._values[i]);
            }
        }

        public void ResetToDefaults()
        {
            for (int i = 0; i < _values.Length; i++)
            {
                Store(i, _parameters[i].DefaultValue);
            }
        }

        private void Store(int index, object value)
        {
            object oldValue = _values[index];
            if (Equals(oldValue, value))
                return;

            _values[index] = value;
            Changed?.Invoke(new ParameterChange(this, _parameters[index], oldValue, value));
        }

        private int IndexOf(Parameter parameter)
        {
            if (parameter != null && _indexByKey.TryGetValue(parameter.Key, out int index) && ReferenceEquals(_parameters[index], parameter))
                return index;

            throw new ArgumentException($"The parameter \"{parameter?.Key}\" is not declared by this set's owner.", nameof(parameter));
        }
    }
}
