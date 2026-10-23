namespace ZensLiveWorkshop.Content.Behavior
{
    /// <summary>
    /// How often an event may run the action it is linked to, per projectile, and whether the projectile despawns on
    /// the last time. Lives on the event-to-action <see cref="GraphLink"/> (the "when"), not on the action (the "what").
    /// Mutable so the config menu can edit a copy (<see cref="Clone"/>).
    /// </summary>
    public sealed class TriggerLimit
    {
        /// <summary><see cref="MaxTriggers"/> value meaning "no limit" (the default).</summary>
        public const int Unlimited = 0;
        /// <summary>Highest limit the config slider offers.</summary>
        public const int MaxLimit = 20;

        /// <summary>How many times the action runs per projectile (<see cref="Unlimited"/> = every time the event fires).</summary>
        public int MaxTriggers { get; set; } = Unlimited;

        /// <summary>When true (and limited), the time that uses up the last trigger runs the action and then kills the projectile.</summary>
        public bool DespawnAfterMaxTriggers { get; set; }

        public bool IsLimited => MaxTriggers != Unlimited;

        public TriggerLimit Clone() => new TriggerLimit { MaxTriggers = MaxTriggers, DespawnAfterMaxTriggers = DespawnAfterMaxTriggers };

        /// <summary>
        /// One firing of the event for a projectile that already triggered this link <paramref name="triggerCount"/>
        /// times (updated in place). False when the limit is used up (the action must not run). Otherwise true, with
        /// <paramref name="despawnNow"/> set when this was the last trigger and despawn is on. The previewer
        /// (SimulatorProjectile) and the generated code (WeaponCompiler) apply the same rule.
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
