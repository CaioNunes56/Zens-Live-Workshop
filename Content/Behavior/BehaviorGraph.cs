using System;
using System.Collections.Generic;
using System.Linq;
using ZensLiveWorkshop.Content.ActionBlocks;

namespace ZensLiveWorkshop.Content.Behavior
{
    /// <summary>
    /// The projectile's behaviour, as a graph: event nodes (roots, the "when") linked to action nodes (the "what").
    /// It is the single source of truth: the timeline lanes, the impact strip and the graph view are views of it, and
    /// the previewer (SimulatorProjectile) and the code generator (WeaponCompiler) both run from it.
    /// <para>Every action is reached from an event: actions are only added through <see cref="AddAction"/>, which
    /// links them to an event they support, so there is no free-floating logic.</para>
    /// </summary>
    public sealed class BehaviorGraph
    {
        private readonly List<GraphNode> _nodes = new();
        private readonly List<GraphLink> _links = new();

        public IReadOnlyList<GraphNode> Nodes => _nodes;

        public IReadOnlyList<GraphLink> Links => _links;

        /// <summary>The root node for <paramref name="eventType"/>, created the first time it is needed.</summary>
        public EventNode Event(GraphEventType eventType)
        {
            EventNode node = _nodes.OfType<EventNode>().FirstOrDefault(existing => existing.EventType == eventType);
            if (node == null)
            {
                node = new EventNode(eventType);
                _nodes.Add(node);
            }
            return node;
        }

        /// <summary>Links leaving <paramref name="eventType"/>'s event node to actions, in the order they run.</summary>
        public IEnumerable<GraphLink> ActionLinks(GraphEventType eventType)
        {
            EventNode eventNode = Event(eventType);
            return _links.Where(link => link.From == eventNode && link.To is ActionNode);
        }

        /// <summary>The actions run by <paramref name="eventType"/>, in order.</summary>
        public IEnumerable<ActionBlock> Actions(GraphEventType eventType) =>
            ActionLinks(eventType).Select(link => ((ActionNode)link.To).Action);

        /// <summary>
        /// Adds <paramref name="action"/> as a new action node linked from the event it runs on (its
        /// <see cref="ActionBlock.DefaultEvent"/>). <paramref name="limit"/> is the link's trigger limit (null = none).
        /// </summary>
        public GraphLink AddAction(ActionBlock action, TriggerLimit limit)
        {
            if (!action.Supports(action.DefaultEvent))
                throw new InvalidOperationException($"{action.BlockName} does not support its own default event {action.DefaultEvent}.");

            ActionNode node = new ActionNode(action);
            _nodes.Add(node);
            GraphLink link = new GraphLink(Event(action.DefaultEvent), node, limit);
            _links.Add(link);
            return link;
        }

        /// <summary>The link that runs <paramref name="action"/>, or null when it isn't in the graph.</summary>
        public GraphLink LinkInto(ActionBlock action) =>
            _links.FirstOrDefault(link => link.To is ActionNode node && node.Action == action);

        /// <summary>
        /// Puts <paramref name="edited"/> in place of <paramref name="original"/> (same node and link, so the order is
        /// kept) and sets the link's trigger limit. Does nothing when <paramref name="original"/> isn't in the graph.
        /// </summary>
        public void ReplaceAction(ActionBlock original, ActionBlock edited, TriggerLimit limit)
        {
            GraphLink link = LinkInto(original);
            if (link == null)
                return;

            ((ActionNode)link.To).Action = edited;
            link.Limit = limit;
        }

        /// <summary>Removes the action nodes whose block matches, with every link touching them.</summary>
        public void RemoveActions(Predicate<ActionBlock> match)
        {
            List<ActionNode> removed = _nodes.OfType<ActionNode>().Where(node => match(node.Action)).ToList();
            foreach (ActionNode node in removed)
            {
                _nodes.Remove(node);
                _links.RemoveAll(link => link.From == node || link.To == node);
            }
        }

        public void RemoveAction(ActionBlock action) => RemoveActions(candidate => candidate == action);

        public void Clear()
        {
            _nodes.Clear();
            _links.Clear();
        }
    }
}
