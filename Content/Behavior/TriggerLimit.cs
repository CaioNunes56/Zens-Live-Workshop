using ZensLiveWorkshop.Content.Parameters;
using ZensLiveWorkshop.Content.State;

namespace ZensLiveWorkshop.Content.Behavior
{
    /// <summary>
    /// How often an event may run the action it is linked to, per projectile, and whether the projectile despawns on
    /// the last time. Lives on the event-to-action <see cref="GraphLink"/> (the "when"), not on the action (the "what").
    /// Its two settings are parameters (<see cref="Settings"/>); the config menu edits a copy (<see cref="Clone"/>).
    /// </summary>
    public sealed class TriggerLimit : IConfigurable
    {
        /// <summary><see cref="MaxTriggers"/> value meaning "no limit" (the default).</summary>
        public const int Unlimited = 0;
        /// <summary>Highest limit the config slider offers.</summary>
        public const int MaxLimit = 20;

        /// <summary>How many times the action runs per projectile (<see cref="Unlimited"/> = every time the event fires).</summary>
        public static readonly IntParameter MaxTriggersParameter =
            new("MaxTriggers", "Max triggers (0 = unlimited)", defaultValue: Unlimited, min: Unlimited, max: MaxLimit) { Automatable = false };

        /// <summary>When true (and limited), the time that uses up the last trigger runs the action and then kills the projectile.</summary>
        public static readonly BoolParameter DespawnParameter = new("DespawnAfterMaxTriggers", "Despawn after max", defaultValue: false);

        private static readonly Parameter[] Declared = { MaxTriggersParameter, DespawnParameter };

        /// <summary>
        /// Per projectile: how many times the link already ran (owner: the <see cref="GraphLink"/>, see
        /// <see cref="GraphLink.StateSlots"/>). Local: OnTileCollide runs on every machine, so each counts its own impacts
        /// (as ExampleMod's ExampleBullet counts bounces with Projectile.penetrate, unsynced). It is written inside
        /// generated expressions, so it can't simply be switched to Synced (see the state-slots pattern).
        /// </summary>
        public static readonly StateSlot<int> TriggerCountSlot = new("Triggers");

        /// <summary>The slots of a limited link (none without a limit).</summary>
        internal static readonly StateSlot[] LimitedSlots = { TriggerCountSlot };

        public ParameterSet Settings { get; }

        public TriggerLimit()
            : this(new ParameterSet(Declared))
        {
        }

        private TriggerLimit(ParameterSet settings)
        {
            Settings = settings;
        }

        public int MaxTriggers
        {
            get => Settings.Get(MaxTriggersParameter);
            set => Settings.Set(MaxTriggersParameter, value);
        }

        public bool DespawnAfterMaxTriggers
        {
            get => Settings.Get(DespawnParameter);
            set => Settings.Set(DespawnParameter, value);
        }

        public bool IsLimited => MaxTriggers != Unlimited;

        public TriggerLimit Clone() => new TriggerLimit(Settings.Clone());

        /// <summary>
        /// One firing of the event for a projectile that already triggered this link <paramref name="triggerCount"/>
        /// times (updated in place). False when the limit is used up (the action must not run). Otherwise true, with
        /// <paramref name="despawnNow"/> set when this was the last trigger and despawn is on. The runner
        /// (BehaviorRunner.OnTileCollide, used by the previewer) and the generated code (WeaponCompiler) apply the same rule.
        /// </summary>
        public bool TryTrigger(ref int triggerCount, out bool despawnNow)
        {
            despawnNow = false;
            if (IsLimited && triggerCount >= MaxTriggers)
                return false;

            triggerCount++;
            despawnNow = IsLimited && DespawnAfterMaxTriggers && triggerCount >= MaxTriggers;
            return true;
        }
    }
}
