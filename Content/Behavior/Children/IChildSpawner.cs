namespace ZensLiveWorkshop.Content.Behavior.Children
{
    /// <summary>
    /// Something in the behaviour that spawns child projectiles (Plans/EffectBlocks.md): the Wave Block today; later the
    /// Spawn projectile block and the after-death timeline. Each child projectile gets its own <see cref="ChildBehavior"/>
    /// from <see cref="CreateChild"/>, which says what it does tick by tick, how it hits and how it is drawn. The menu
    /// previewer (Previewer.PreviewChildren) and the in-world interpreter (Projectiles.ChildProjectile) both host it; a
    /// generated mod gets one ModProjectile class per spawner instead (CodeGeneration.ChildCodeGenerator).
    /// Other machines find a child's spawner by its index in <see cref="ChildSpawners.InRunOrder"/>.
    /// See the child-projectiles pattern (DRAFT).
    /// </summary>
    public interface IChildSpawner
    {
        /// <summary>A new behaviour for one child projectile, holding this spawner's settings as they are now.</summary>
        ChildBehavior CreateChild();
    }
}
