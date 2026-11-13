namespace ZensLiveWorkshop.Content.Behavior.Targets
{
    /// <summary>
    /// Where a block's target point is (<see cref="TargetSelector"/>). Each block declares its own option enum with the
    /// kinds it offers (HomingBlock: nearest enemy / cursor; MagnetBlock: all three; OrbitBlock: owner / where it
    /// started / cursor) and maps it here; keep those enums' member names equal to these (they are the stored values).
    /// </summary>
    public enum TargetKind
    {
        /// <summary>The owner's centre (<c>Main.player[Projectile.owner].Center</c>).</summary>
        Owner,
        /// <summary>The nearest enemy it may chase (<c>NPC.CanBeChasedBy</c>), within a range, optionally in line of sight.</summary>
        NearestEnemy,
        /// <summary>The owner's cursor (<c>Main.MouseWorld</c> on the owner's machine, kept in a Synced slot for the others).</summary>
        Cursor,
    }
}
