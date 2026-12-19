namespace ZensLiveWorkshop.Content.Workshop
{
    /// <summary>How the projectile moves when no action block is controlling it.</summary>
    public enum ProjectilePhysicsMode
    {
        /// <summary>A point that always faces where it's going, slowed by a flat air drag multiplier.</summary>
        Simple,

        /// <summary>
        /// A 2D rigid body: drag depends on how much of the sprite faces the airflow, and drag acting away from the
        /// center of mass makes it turn (arrows straighten out, unbalanced shapes tumble).
        /// </summary>
        RigidBody,
    }
}
