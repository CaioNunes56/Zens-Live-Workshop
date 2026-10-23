namespace ZensLiveWorkshop.Content.Behavior
{
    /// <summary>
    /// A wire from one node to the next: "when <see cref="From"/> happens, run <see cref="To"/>". Links leaving a
    /// node run in the order they were added. A link may carry a <see cref="TriggerLimit"/>.
    /// </summary>
    public sealed class GraphLink
    {
        public GraphNode From { get; }

        public GraphNode To { get; }

        /// <summary>The action this link runs, or null when it leads to another kind of node.</summary>
        public ActionBlocks.ActionBlock Action => (To as ActionNode)?.Action;

        /// <summary>Per-projectile limit on how often this link runs; null = always (timeline links).</summary>
        public TriggerLimit Limit { get; set; }

        public GraphLink(GraphNode from, GraphNode to, TriggerLimit limit)
        {
            From = from;
            To = to;
            Limit = limit;
        }
    }
}
