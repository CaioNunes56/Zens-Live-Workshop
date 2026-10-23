namespace ZensLiveWorkshop.Content.Behavior
{
    /// <summary>
    /// A wire from one node's output pin to the next node: "when <see cref="From"/> happens (or takes this pin), run
    /// <see cref="To"/>". Links leaving the same pin run in the order they were added. A node has at most one link
    /// coming in, so every node traces back to exactly one event. A link from an event to an action may carry a
    /// <see cref="TriggerLimit"/>.
    /// </summary>
    public sealed class GraphLink
    {
        public GraphNode From { get; }

        /// <summary>The output pin of <see cref="From"/> (GraphNode.ThenPin, or BranchNode.TruePin / FalsePin).</summary>
        public int FromPin { get; }

        public GraphNode To { get; }

        /// <summary>The action this link runs, or null when it leads to another kind of node.</summary>
        public ActionBlocks.ActionBlock Action => (To as ActionNode)?.Action;

        /// <summary>Per-projectile limit on how often this link runs; null = always.</summary>
        public TriggerLimit Limit { get; set; }

        public GraphLink(GraphNode from, int fromPin, GraphNode to, TriggerLimit limit)
        {
            From = from;
            FromPin = fromPin;
            To = to;
            Limit = limit;
        }
    }
}
