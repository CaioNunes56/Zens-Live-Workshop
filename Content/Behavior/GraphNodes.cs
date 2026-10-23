using ZensLiveWorkshop.Content.ActionBlocks;

namespace ZensLiveWorkshop.Content.Behavior
{
    /// <summary>A node of the <see cref="BehaviorGraph"/>. Nodes only connect through <see cref="GraphLink"/>s.</summary>
    public abstract class GraphNode
    {
    }

    /// <summary>A root of the graph: the event that starts everything linked from it. One per event type.</summary>
    public sealed class EventNode : GraphNode
    {
        public GraphEventType EventType { get; }

        public EventNode(GraphEventType eventType)
        {
            EventType = eventType;
        }
    }

    /// <summary>
    /// The "what": one action (an existing action block, with its own options, previewer behaviour and generated
    /// code). It only runs when an event reaches it through a link.
    /// </summary>
    public sealed class ActionNode : GraphNode
    {
        /// <summary>The block. Replaced (not edited in place) when the user confirms the config menu.</summary>
        public ActionBlock Action { get; set; }

        public ActionNode(ActionBlock action)
        {
            Action = action;
        }
    }
}
