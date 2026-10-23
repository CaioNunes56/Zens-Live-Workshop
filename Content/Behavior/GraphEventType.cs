namespace ZensLiveWorkshop.Content.Behavior
{
    /// <summary>
    /// The "when" of the projectile's behaviour: every graph starts at one of these events. Each maps 1:1 to the
    /// tModLoader hook its actions are generated into.
    /// </summary>
    public enum GraphEventType
    {
        /// <summary>From the moment the projectile spawns, on the timeline: ModProjectile.AI(), guarded by elapsed ticks.</summary>
        Spawn,

        /// <summary>Every time the projectile hits a tile: ModProjectile.OnTileCollide(Vector2 oldVelocity).</summary>
        TileImpact,
    }
}
