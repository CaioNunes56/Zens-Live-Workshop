using System;
using System.Collections.Generic;
using System.Linq;
using ZensLiveWorkshop.Content.Parameters;

namespace ZensLiveWorkshop.Content.Behavior.Conditions
{
    /// <summary>
    /// The registered <see cref="BehaviorCondition"/>s: one template per condition class, added by
    /// <see cref="BehaviorCondition"/>'s Register while tModLoader loads the mod, kept in menu order. Hosts (BranchNode)
    /// create their own instances from the templates by <see cref="BehaviorCondition.Key"/>.
    /// </summary>
    public static class BehaviorConditionLoader
    {
        private static readonly List<BehaviorCondition> _templates = new();
        private static List<ParameterChoice> _choices;

        /// <summary>Every registered condition template, in menu order (<see cref="BehaviorCondition.MenuOrder"/>, then key).</summary>
        public static IReadOnlyList<BehaviorCondition> Templates => _templates;

        /// <summary>The templates as options of a <see cref="ChoiceParameter"/> (key, display name; no description line).</summary>
        public static IReadOnlyList<ParameterChoice> Choices() =>
            _choices ??= _templates.Select(template => new ParameterChoice(template.Key, template.DisplayName)).ToList();

        public static bool TryGet(string key, out BehaviorCondition template)
        {
            template = _templates.FirstOrDefault(candidate => candidate.Key == key);
            return template != null;
        }

        /// <summary>The template of condition class <typeparamref name="T"/>; throws when it isn't registered.</summary>
        public static T Get<T>() where T : BehaviorCondition =>
            _templates.OfType<T>().FirstOrDefault() ?? throw new InvalidOperationException($"The condition {typeof(T).Name} is not registered (has the mod loaded?).");

        /// <summary>Adds a template (BehaviorCondition.Register). Throws for a second condition with the same key.</summary>
        internal static void Register(BehaviorCondition template)
        {
            if (TryGet(template.Key, out _))
                throw new InvalidOperationException($"A condition with the key \"{template.Key}\" is already registered.");

            int index = _templates.FindIndex(existing => Compare(template, existing) < 0);
            _templates.Insert(index < 0 ? _templates.Count : index, template);
            _choices = null;
        }

        /// <summary>Call this inside the mod's Unload(), like ActionBlockLoader.Unload.</summary>
        public static void Unload()
        {
            _templates.Clear();
            _choices = null;
        }

        private static int Compare(BehaviorCondition a, BehaviorCondition b)
        {
            int order = a.MenuOrder.CompareTo(b.MenuOrder);
            return order != 0 ? order : string.CompareOrdinal(a.Key, b.Key);
        }
    }
}
