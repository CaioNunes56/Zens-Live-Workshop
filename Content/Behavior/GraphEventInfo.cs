namespace ZensLiveWorkshop.Content.Behavior
{
    /// <summary>User-facing facts about each <see cref="GraphEventType"/>, shared by the config menu, the event strips and the graph view.</summary>
    public static class GraphEventInfo
    {
        /// <summary>Short name, e.g. for the "Runs on" choice in the config menu.</summary>
        public static string DisplayName(GraphEventType eventType) => eventType switch
        {
            GraphEventType.Spawn => "Timeline",
            GraphEventType.TileImpact => "On impact",
            GraphEventType.HitNPC => "On hit NPC",
            GraphEventType.Death => "On death",
            _ => eventType.ToString(),
        };

        /// <summary>The tModLoader hook the event's actions are generated into (shown to modders in the graph view).</summary>
        public static string HookName(GraphEventType eventType) => eventType switch
        {
            GraphEventType.Spawn => "AI()",
            GraphEventType.TileImpact => "OnTileCollide()",
            GraphEventType.HitNPC => "OnHitNPC()",
            GraphEventType.Death => "OnKill()",
            _ => string.Empty,
        };

        /// <summary>One sentence saying when the event's actions run.</summary>
        public static string Description(GraphEventType eventType) => eventType switch
        {
            GraphEventType.Spawn => "Runs at its time on the timeline, counted from when the projectile spawns",
            GraphEventType.TileImpact => "Runs every time the projectile hits a tile",
            GraphEventType.HitNPC => "Runs when the projectile hits an NPC (it pierces 1 NPC, so it then dies)",
            GraphEventType.Death => "Runs once, when the projectile dies (lifetime over, or killed on impact)",
            _ => string.Empty,
        };

        /// <summary>
        /// False when the previewer can't show the event: it has no NPCs, so OnHitNPC actions only run in-game.
        /// The views say so instead of silently doing nothing.
        /// </summary>
        public static bool IsSimulatedInPreviewer(GraphEventType eventType) => eventType != GraphEventType.HitNPC;

        public const string NotSimulatedHint = "Not shown in the previewer (it has no NPCs); runs in-game";

        /// <summary>
        /// Whether a Delay or a Repeat (FlowNode.RunsFollowingNodesLater) may follow the event: their timers are counted
        /// down in AI(), which stops when the projectile dies, so not after OnKill or OnHitNPC (the projectile pierces 1
        /// NPC and dies on that hit).
        /// </summary>
        public static bool AllowsDelay(GraphEventType eventType) =>
            eventType == GraphEventType.Spawn || eventType == GraphEventType.TileImpact;

        /// <summary>
        /// True for events that can fire several times per projectile, so their links take a trigger limit.
        /// HitNPC fires once: the generated projectile pierces 1 NPC (Projectile.penetrate = 1) and dies on its first hit.
        /// </summary>
        public static bool CanRepeat(GraphEventType eventType) => eventType == GraphEventType.TileImpact;
    }
}
