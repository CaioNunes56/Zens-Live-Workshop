using System;
using System.Collections.Generic;
using System.Linq;
using ZensLiveWorkshop.Content.ActionBlocks;
using ZensLiveWorkshop.Content.Behavior;
using ZensLiveWorkshop.Content.Parameters;
using ZensLiveWorkshop.Content.Parameters.Automation;
using ZensLiveWorkshop.Content.Workshop.ControlPanelSettings;

namespace ZensLiveWorkshop.Content.Workshop
{
    /// <summary>One parameter an automation lane can bind or has bound: its owner's settings, the parameter and a label.</summary>
    public sealed class AutomationTarget
    {
        public ParameterSet Settings { get; }

        public Parameter Parameter { get; }

        /// <summary>Who owns it, as the user knows it: "Projectile", "Weapon", "Motion" or the block's display name (its Label, or "Speed Block", "Speed Block #2": BehaviorGraph.DisplayNameOf).</summary>
        public string OwnerName { get; }

        /// <summary>"Speed Block: Speed": what the picker and the lane show.</summary>
        public string Label => $"{OwnerName}: {Parameter.Label}";

        /// <summary>The bound lane, or null.</summary>
        public AutomationCurve Curve => Settings.GetAutomation(Parameter);

        public AutomationTarget(ParameterSet settings, Parameter parameter, string ownerName)
        {
            Settings = settings;
            Parameter = parameter;
            OwnerName = ownerName;
        }
    }

    /// <summary>
    /// What the automation lanes can bind (Plans/AutomationTracks.md), in the picker's order: the projectile's stats
    /// (<see cref="ProjectileStatsSettings"/>), the weapon's Damage and Knockback only, the Motion panel's values
    /// (<see cref="MotionSettings"/>) and every placed block's parameters, each only where
    /// <see cref="Parameter.Automatable"/>. The previewer controls are never offered. The lanes themselves are not stored
    /// here: a lane is an automated parameter of one of these owners (<see cref="ParameterSet.GetAutomation"/>), so a
    /// removed block takes its lane with it. UI side (reads WorkshopValues); world code reads automation through the
    /// parameters themselves.
    /// </summary>
    public static class AutomationTargets
    {
        public const string ProjectileOwner = "Projectile";
        public const string WeaponOwner = "Weapon";
        public const string MotionOwner = "Motion";

        /// <summary>The only weapon stats a lane may bind (the user's choice): the projectile's own damage and knockback.</summary>
        private static readonly Parameter[] WeaponParameters = { WeaponStateSettings.DamageParameter, WeaponStateSettings.KnockbackParameter };

        /// <summary>Every parameter that can be automated, bound or not, in picker order.</summary>
        public static IEnumerable<AutomationTarget> All()
        {
            foreach (AutomationTarget target in Of(WorkshopValues.ProjectileSettings.Settings, ProjectileOwner, null))
                yield return target;
            foreach (AutomationTarget target in Of(WorkshopValues.CurrentWeapon.Settings, WeaponOwner, WeaponParameters))
                yield return target;
            foreach (AutomationTarget target in Of(WorkshopValues.Motion.Settings, MotionOwner, null))
                yield return target;

            BehaviorGraph graph = WorkshopValues.Behavior;
            foreach (ActionBlock block in graph.Nodes.OfType<ActionNode>().Select(node => node.Action).ToList())
            {
                foreach (AutomationTarget target in Of(block.Settings, graph.DisplayNameOf(block), null))
                    yield return target;
            }
        }

        /// <summary>What the "+ Automation" picker offers: automatable, not bound yet, and currently shown by its owner (VisibleWhen).</summary>
        public static List<AutomationTarget> Candidates() =>
            All().Where(target => target.Curve == null && target.Settings.IsVisible(target.Parameter)).ToList();

        /// <summary>The bound lanes, in the order they were added.</summary>
        public static List<AutomationTarget> Lanes() =>
            All().Where(target => target.Curve != null).OrderBy(target => target.Curve.Order).ToList();

        /// <summary>Binds a new lane to <paramref name="target"/>: 5 points, flat at the parameter's current value.</summary>
        public static void Bind(AutomationTarget target)
        {
            float value = Convert.ToSingle(target.Settings.GetValue(target.Parameter));
            float min = target.Parameter.AutomationMin;
            float max = target.Parameter.AutomationMax;
            float level = max > min ? (value - min) / (max - min) : 0f;
            target.Settings.SetAutomation(target.Parameter, new AutomationCurve(level));
        }

        /// <summary>Removes the lane: the parameter goes back to the value its control shows.</summary>
        public static void Unbind(AutomationTarget target) => target.Settings.SetAutomation(target.Parameter, null);

        /// <summary>The lane's label for a bound parameter of <paramref name="settings"/> (generated comments), or the parameter's own label.</summary>
        public static string LabelOf(ParameterSet settings, Parameter parameter) =>
            All().FirstOrDefault(target => ReferenceEquals(target.Settings, settings) && ReferenceEquals(target.Parameter, parameter))?.Label ?? parameter.Label;

        private static IEnumerable<AutomationTarget> Of(ParameterSet settings, string ownerName, IReadOnlyList<Parameter> only)
        {
            IEnumerable<Parameter> parameters = only ?? settings.Parameters;
            foreach (Parameter parameter in parameters)
            {
                if (parameter.Automatable)
                    yield return new AutomationTarget(settings, parameter, ownerName);
            }
        }

        /// <summary>
        /// The two-step picker's first list: one entry per owner that still has something to bind (Projectile, Weapon,
        /// Motion, then each placed block by its display name), with those values, in picker order.
        /// </summary>
        public static List<(string OwnerName, List<AutomationTarget> Targets)> CandidatesByOwner()
        {
            List<(string, List<AutomationTarget>)> owners = new List<(string, List<AutomationTarget>)>();
            ParameterSet current = null;
            foreach (AutomationTarget target in Candidates())
            {
                if (!ReferenceEquals(target.Settings, current))
                {
                    current = target.Settings;
                    owners.Add((target.OwnerName, new List<AutomationTarget>()));
                }
                owners[^1].Item2.Add(target);
            }
            return owners;
        }
    }
}
