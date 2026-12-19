using System;
using System.Collections.Generic;
using ZensLiveWorkshop.Content.State;

namespace ZensLiveWorkshop.Content.Behavior
{
    /// <summary>
    /// A wire from one node's output pin to the next node: "when <see cref="From"/> happens (or takes this pin), run
    /// <see cref="To"/>". Links leaving the same pin run in the order they were added. A node has at most one link
    /// coming in, so every node traces back to exactly one event. A link from an event to an action may carry a
    /// <see cref="TriggerLimit"/>, whose per-projectile counter this link owns (<see cref="StateSlots"/>).
    /// </summary>
    public sealed class GraphLink : IStateOwner
    {
        /// <summary>The link's stable id in its graph (given by BehaviorGraph when it adds the link, never reused; a re-wired link gets a new one). Saved with the project.</summary>
        public int Id { get; internal set; }

        public GraphNode From { get; }

        /// <summary>The output pin of <see cref="From"/> (GraphNode.ThenPin, or BranchNode.TruePin / FalsePin).</summary>
        public int FromPin { get; }

        public GraphNode To { get; }

        /// <summary>The action this link runs, or null when it leads to another kind of node.</summary>
        public ActionBlocks.ActionBlock Action => (To as ActionNode)?.Action;

        /// <summary>Per-projectile limit on how often this link runs; null = always.</summary>
        public TriggerLimit Limit { get; set; }

        /// <summary>
        /// The timeline repeat of the action this link runs (Plans/TimelineRepeat.md): only meaningful on a link from the
        /// Spawn event (a timeline lane); null = runs once. BehaviorGraph mirrors it onto the action (ActionBlock.TimelineRepeat).
        /// </summary>
        public TimelineRepeat Repeat { get; set; }

        /// <summary>
        /// The timeline bundle this Spawn link's action belongs to (Plans/Bundles.md), or null. BehaviorGraph.SyncBundles
        /// keeps the action's start time and this link's <see cref="Repeat"/> equal to the bundle's, and drops it when the
        /// link no longer comes from the Spawn event.
        /// </summary>
        public TimelineBundle Bundle { get; set; }

        /// <summary>Whether this link puts its action on the timeline (from the Spawn event), where <see cref="Repeat"/> applies.</summary>
        public bool IsTimelineLink => From is EventNode eventNode && eventNode.EventType == GraphEventType.Spawn;

        /// <summary>
        /// The trigger counter (<see cref="TriggerLimit.TriggerCountSlot"/>) when the link is limited and leaves an event
        /// that can fire several times (GraphEventInfo.CanRepeat: tile impacts); nothing otherwise. The link, not the
        /// limit, owns the counter: editing the limit replaces the TriggerLimit, and flying projectiles keep their count.
        /// </summary>
        public IReadOnlyList<StateSlot> StateSlots =>
            Limit != null && Limit.IsLimited && From is EventNode eventNode && GraphEventInfo.CanRepeat(eventNode.EventType)
                ? TriggerLimit.LimitedSlots
                : Array.Empty<StateSlot>();

        public GraphLink(GraphNode from, int fromPin, GraphNode to, TriggerLimit limit)
        {
            From = from;
            FromPin = fromPin;
            To = to;
            Limit = limit;
        }
    }
}
