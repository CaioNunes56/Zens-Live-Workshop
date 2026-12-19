namespace ZensLiveWorkshop.Content.Behavior
{
    /// <summary>
    /// Told by a <see cref="BehaviorRunner"/> which graph nodes it runs, for display only (the previewer lights them in
    /// the graph view: Previewer.BehaviorActivity.Listener). Never changes what runs, and nothing here reaches the
    /// generated code. A runner without a listener (an exported or in-world projectile) runs the same.
    /// </summary>
    public interface IBehaviorRunListener
    {
        /// <summary>
        /// <paramref name="node"/> ran: an event fired (Spawn when the projectile spawns, TileImpact, HitNPC, Death), a
        /// node was reached through a link, a timeline action ran on this tick, or a repeat made a later run. Never null.
        /// </summary>
        void NodeRan(GraphNode node);
    }
}
