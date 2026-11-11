namespace ZensLiveWorkshop.Content.Workshop.Definitions
{
    /// <summary>
    /// The one object the in-world interpreter reads the user's work through (ARCHITECTURE_REVIEW.md decision 5): the
    /// weapon item's stats (<see cref="Weapon"/>) and the projectile it shoots (<see cref="Projectile"/>). Today both
    /// are live views of the <see cref="WorkshopValues"/> statics the menu workshop edits (the world runs in the same
    /// process, so it sees the current workshop state); later the project document (section 7) replaces them, fed by
    /// save/load and, in multiplayer, by the server. Code running in a world reads <see cref="Current"/> and never
    /// WorkshopValues directly, so that swap stays in this folder.
    /// <para>
    /// Singleplayer only for now. Multiplayer (decision 3/5): every client and the server must read the SAME project,
    /// so <see cref="Current"/> must come from the synced project document, not from each machine's own statics.
    /// </para>
    /// </summary>
    public sealed class WorkshopProject
    {
        /// <summary>The project the world uses: today the menu workshop's state (a single item shooting a single projectile).</summary>
        public static WorkshopProject Current { get; } = new WorkshopProject();

        /// <summary>The weapon item (RuntimeItem in a world).</summary>
        public ItemDefinition Weapon { get; } = new ItemDefinition();

        /// <summary>The projectile the weapon shoots (the interpreter projectile in a world).</summary>
        public ProjectileDefinition Projectile { get; } = new ProjectileDefinition();

        /// <summary>The arena stage's setup: where the player and the dummies stand (stage mode).</summary>
        public StageDefinition Stage { get; } = new StageDefinition();
    }
}
