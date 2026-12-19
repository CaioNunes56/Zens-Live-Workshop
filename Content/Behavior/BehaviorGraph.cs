using System;
using System.Collections.Generic;
using System.Linq;
using ZensLiveWorkshop.Content.ActionBlocks;

namespace ZensLiveWorkshop.Content.Behavior
{
    /// <summary>
    /// The projectile's behaviour, as a graph: event nodes (roots, the "when") linked to action nodes (the "what"),
    /// optionally through flow nodes (Delay, Branch, Repeat) and chains (an action's "then" output). It is the single source
    /// of truth: the timeline lanes, the event strips and the graph view are views of it, and the previewer
    /// (SimulatorProjectile, through BehaviorRunner) and the code generator (WeaponCompiler) both run from it.
    /// <para>Rules, enforced by <see cref="CanConnect"/> so invalid graphs can't be built: every node has at most one
    /// incoming link (so it traces back to exactly one event), no cycles, and every node must suit the event it is
    /// reached from. Nodes without a path from an event are drafts: shown greyed in the graph view, never run, never
    /// generated.</para>
    /// </summary>
    public sealed class BehaviorGraph
    {
        private readonly List<GraphNode> _nodes = new();
        private readonly List<GraphLink> _links = new();
        private readonly List<TimelineBundle> _bundles = new();
        /// <summary>The next bundle's tag colour (never reused, so two bundles look different until the palette wraps).</summary>
        private int _nextBundleColor;
        /// <summary>The next stable id (nodes, links and bundles share the counter; never reused within the graph, saved with the project).</summary>
        private int _nextId = FirstId;

        /// <summary>The first id a graph gives out (0 = "in no graph yet").</summary>
        public const int FirstId = 1;

        /// <summary>The id the next node, link or bundle gets (saved with the project so ids are never reused).</summary>
        public int NextId => _nextId;

        /// <summary>The colour index the next bundle gets (saved with the project).</summary>
        public int NextBundleColor => _nextBundleColor;

        /// <summary>Restore's "no saved next colour": it is worked out from the bundles.</summary>
        public const int UnknownBundleColor = -1;

        public IReadOnlyList<GraphNode> Nodes => _nodes;

        public IReadOnlyList<GraphLink> Links => _links;

        /// <summary>The root node for <paramref name="eventType"/>, created the first time it is needed.</summary>
        public EventNode Event(GraphEventType eventType)
        {
            EventNode node = _nodes.OfType<EventNode>().FirstOrDefault(existing => existing.EventType == eventType);
            if (node == null)
            {
                node = new EventNode(eventType);
                AddNode(node);
            }
            return node;
        }

        /// <summary>Links leaving <paramref name="node"/>'s output <paramref name="pin"/>, in run order.</summary>
        public IEnumerable<GraphLink> LinksFrom(GraphNode node, int pin) =>
            _links.Where(link => link.From == node && link.FromPin == pin);

        /// <summary>The link coming into <paramref name="node"/>, or null (event nodes, drafts).</summary>
        public GraphLink LinkInto(GraphNode node) => _links.FirstOrDefault(link => link.To == node);

        /// <summary>
        /// Links from <paramref name="eventType"/>'s event straight to actions, in the order they run: what the
        /// timeline lanes and the event strips show (chained and flow nodes only appear in the graph view).
        /// </summary>
        public IEnumerable<GraphLink> ActionLinks(GraphEventType eventType) =>
            LinksFrom(Event(eventType), GraphNode.ThenPin).Where(link => link.To is ActionNode);

        /// <summary>The actions linked straight from <paramref name="eventType"/>, in order.</summary>
        public IEnumerable<ActionBlock> Actions(GraphEventType eventType) =>
            ActionLinks(eventType).Select(link => link.Action);

        /// <summary>
        /// Every link reached from an event, depth first: the events in <see cref="GraphEventType"/> order, each node's
        /// output pins in order, the links of a pin in run order, a link before what follows its target. Drafts are
        /// left out. The one order both sides use for per-projectile state: the generated fields (and their multiplayer
        /// sync) are declared in it, and Delay and Repeat timers are counted down in it, in the previewer and in the generated AI().
        /// Events that were never created are skipped (this doesn't create them).
        /// </summary>
        public IEnumerable<GraphLink> LinksInRunOrder()
        {
            List<GraphLink> ordered = new List<GraphLink>();
            foreach (GraphEventType eventType in Enum.GetValues<GraphEventType>())
            {
                EventNode eventNode = _nodes.OfType<EventNode>().FirstOrDefault(existing => existing.EventType == eventType);
                if (eventNode != null)
                    AddLinksInRunOrder(eventNode, ordered);
            }
            return ordered;
        }

        private void AddLinksInRunOrder(GraphNode node, List<GraphLink> ordered)
        {
            for (int pin = 0; pin < node.OutputPinCount; pin++)
            {
                foreach (GraphLink link in LinksFrom(node, pin).ToList())
                {
                    // The graph has no cycles and one link into each node (CanConnect); the check only guards a corrupt graph.
                    if (ordered.Contains(link))
                        continue;
                    ordered.Add(link);
                    AddLinksInRunOrder(link.To, ordered);
                }
            }
        }

        /// <summary>The action node holding <paramref name="action"/>, or null.</summary>
        public ActionNode NodeOf(ActionBlock action) =>
            _nodes.OfType<ActionNode>().FirstOrDefault(node => node.Action == action);

        /// <summary>The link that runs <paramref name="action"/>, or null when it isn't in the graph or is a draft.</summary>
        public GraphLink LinkInto(ActionBlock action)
        {
            ActionNode node = NodeOf(action);
            return node == null ? null : LinkInto(node);
        }

        /// <summary>The event <paramref name="node"/> is reached from (following links back), or null for a draft.</summary>
        public GraphEventType? RootEvent(GraphNode node)
        {
            GraphNode current = node;
            for (int guard = 0; guard <= _nodes.Count && current != null; guard++)
            {
                if (current is EventNode eventNode)
                    return eventNode.EventType;
                current = LinkInto(current)?.From;
            }
            return null;
        }

        /// <summary>The event that runs <paramref name="action"/>, or null when it isn't in the graph or is a draft.</summary>
        public GraphEventType? EventOf(ActionBlock action)
        {
            ActionNode node = NodeOf(action);
            return node == null ? null : RootEvent(node);
        }

        /// <summary>
        /// True when a node that runs what follows it later (Delay, Repeat: <see cref="FlowNode.RunsFollowingNodesLater"/>)
        /// lies between <paramref name="node"/> and its event, so it (also) runs later, from AI().
        /// </summary>
        public bool IsDelayed(GraphNode node)
        {
            GraphNode current = LinkInto(node)?.From;
            for (int guard = 0; guard <= _nodes.Count && current != null; guard++)
            {
                if (RunsFollowingLater(current))
                    return true;
                current = LinkInto(current)?.From;
            }
            return false;
        }

        /// <summary>
        /// Adds <paramref name="action"/> as a new action node, linked (last) straight from <paramref name="eventType"/>'s
        /// event. <paramref name="limit"/> is the link's trigger limit (null = none). Throws when the action doesn't
        /// support the event, so an invalid combination can never be built.
        /// </summary>
        public GraphLink AddAction(ActionBlock action, GraphEventType eventType, TriggerLimit limit) => AddAction(action, eventType, limit, null);

        /// <summary><see cref="AddAction(ActionBlock, GraphEventType, TriggerLimit)"/> with the link's timeline repeat (Spawn only; null = none).</summary>
        public GraphLink AddAction(ActionBlock action, GraphEventType eventType, TriggerLimit limit, TimelineRepeat repeat)
        {
            if (!action.Supports(eventType))
                throw new InvalidOperationException($"{action.BlockName} does not support the {eventType} event.");

            ActionNode node = new ActionNode(action);
            AddNode(node);
            GraphLink link = new GraphLink(Event(eventType), GraphNode.ThenPin, node, limit) { Repeat = repeat };
            AddLink(link);
            SyncTimelineRepeats();
            return link;
        }

        /// <summary>
        /// What the user calls a placed block: its Label when it has one, otherwise its block name, with "#2", "#3"... (its
        /// place among the blocks of its type in the graph) when the type is placed more than once. The automation picker
        /// and lanes, the timeline needles' and the strip buttons' hovers show it.
        /// </summary>
        public string DisplayNameOf(ActionBlock block)
        {
            if (!string.IsNullOrEmpty(block.Label))
                return block.Label;

            List<ActionBlock> sameType = _nodes.OfType<ActionNode>().Select(node => node.Action).Where(action => action.Type == block.Type).ToList();
            int place = sameType.IndexOf(block);
            return sameType.Count > 1 && place >= 0 ? $"{block.BlockName} #{place + 1}" : block.BlockName;
        }

        /// <summary>Adds an unconnected flow node (a draft until the user wires it).</summary>
        public void AddFlowNode(FlowNode node)
        {
            AddNode(node);
        }

        /// <summary>Adds a node, giving it the next id when it has none.</summary>
        private void AddNode(GraphNode node)
        {
            if (node.Id < FirstId)
                node.Id = _nextId++;
            _nodes.Add(node);
        }

        /// <summary>Adds a link (last), giving it the next id when it has none.</summary>
        private void AddLink(GraphLink link)
        {
            if (link.Id < FirstId)
                link.Id = _nextId++;
            _links.Add(link);
        }

        /// <summary>
        /// Puts <paramref name="edited"/> in place of <paramref name="original"/> and sets the trigger limit of the link
        /// into it. On another event the node (with what follows it) is moved there, linked last; children that don't
        /// suit the new event are disconnected. Does nothing when <paramref name="original"/> isn't in the graph.
        /// </summary>
        public void ReplaceAction(ActionBlock original, ActionBlock edited, GraphEventType eventType, TriggerLimit limit) =>
            ReplaceAction(original, edited, eventType, limit, LinkInto(original)?.Repeat);

        /// <summary><see cref="ReplaceAction(ActionBlock, ActionBlock, GraphEventType, TriggerLimit)"/> with the link's timeline repeat.</summary>
        public void ReplaceAction(ActionBlock original, ActionBlock edited, GraphEventType eventType, TriggerLimit limit, TimelineRepeat repeat)
        {
            ActionNode node = NodeOf(original);
            if (node == null)
                return;

            node.Action = edited;
            GraphLink link = LinkInto(node);
            if (link != null && link.From is EventNode eventNode && eventNode.EventType == eventType)
            {
                link.Limit = limit;
                link.Repeat = repeat;
                SyncTimelineRepeats();
                return;
            }

            if (link != null)
                _links.Remove(link);
            AddLink(new GraphLink(Event(eventType), GraphNode.ThenPin, node, limit) { Repeat = repeat });
            DisconnectInvalidDescendants(node);
            SyncTimelineRepeats();
        }

        /// <summary>Sets the timeline repeat of the link into <paramref name="action"/> (null = none).</summary>
        public void SetRepeat(ActionBlock action, TimelineRepeat repeat)
        {
            GraphLink link = LinkInto(action);
            if (link == null)
                return;
            link.Repeat = repeat;
            SyncTimelineRepeats();
        }

        /// <summary>The timeline repeat that applies to <paramref name="action"/> (its link is from Spawn and repeats), or null.</summary>
        public TimelineRepeat RepeatOf(ActionBlock action)
        {
            GraphLink link = LinkInto(action);
            return link != null && link.IsTimelineLink ? link.Repeat : null;
        }

        /// <summary>
        /// Mirrors every link's <see cref="GraphLink.Repeat"/> onto its action (ActionBlock.TimelineRepeat: the block's own
        /// tick rules read it), only for links from the Spawn event; every other action gets none. Called by every method
        /// that changes links or replaces actions.
        /// </summary>
        private void SyncTimelineRepeats()
        {
            SyncBundles();
            foreach (ActionNode node in _nodes.OfType<ActionNode>())
            {
                GraphLink link = LinkInto(node);
                node.Action.TimelineRepeat = link != null && link.IsTimelineLink ? link.Repeat : null;
            }
        }

        /// <summary>
        /// Puts <paramref name="edited"/> in place of <paramref name="original"/> without touching any link: for actions
        /// edited from the graph view that are chained after another node, or drafts (where they run is set by wiring).
        /// </summary>
        public void ReplaceActionInPlace(ActionBlock original, ActionBlock edited)
        {
            ActionNode node = NodeOf(original);
            if (node != null)
                node.Action = edited;
            SyncTimelineRepeats();
        }

        /// <summary>True when <paramref name="action"/> sits straight on an event (timeline lane or event strip), not chained or a draft.</summary>
        public bool IsDirectlyOnEvent(ActionBlock action) => LinkInto(action)?.From is EventNode;

        /// <summary>
        /// Whether <paramref name="to"/> may be linked from <paramref name="from"/>'s <paramref name="pin"/>; when not,
        /// <paramref name="reason"/> says why in user-facing words. An existing link into <paramref name="to"/> would be
        /// replaced, so it doesn't count against it.
        /// </summary>
        public bool CanConnect(GraphNode from, int pin, GraphNode to, out string reason)
        {
            reason = null;
            if (from == null || to == null || from == to)
            {
                reason = "A node can't run itself";
                return false;
            }
            if (!to.HasInputPin)
            {
                reason = "Events are where behaviour starts: nothing can run them";
                return false;
            }
            if (pin < 0 || pin >= from.OutputPinCount)
            {
                reason = "That node has no such output";
                return false;
            }
            if (IsReachable(to, from))
            {
                reason = "That would make a loop";
                return false;
            }

            GraphEventType? root = RootEvent(from);
            if (root == null)
            {
                reason = "Connect this node to an event first";
                return false;
            }

            bool delayed = RunsFollowingLater(from) || IsDelayed(from);
            return SuitsContext(to, from, root.Value, delayed, out reason)
                && SubtreeSuits(to, root.Value, delayed || RunsFollowingLater(to), out reason);
        }

        /// <summary>Links <paramref name="to"/> from <paramref name="from"/>'s <paramref name="pin"/> (replacing its incoming link) when allowed.</summary>
        public bool Connect(GraphNode from, int pin, GraphNode to, out string reason)
        {
            if (!CanConnect(from, pin, to, out reason))
                return false;

            GraphLink existing = LinkInto(to);
            if (existing != null)
                _links.Remove(existing);
            // The repeat travels with the action (it only applies while the action sits on the timeline).
            AddLink(new GraphLink(from, pin, to, null) { Repeat = existing?.Repeat });
            SyncTimelineRepeats();
            return true;
        }

        /// <summary>Removes the link into <paramref name="node"/>: it and what follows it become a draft.</summary>
        public void Disconnect(GraphNode node)
        {
            GraphLink link = LinkInto(node);
            if (link != null)
                _links.Remove(link);
            SyncTimelineRepeats();
        }

        /// <summary>Removes a node (not an event) and every link touching it; what followed it becomes a draft.</summary>
        public void RemoveNode(GraphNode node)
        {
            if (node is EventNode)
                return;

            _nodes.Remove(node);
            _links.RemoveAll(link => link.From == node || link.To == node);
            SyncTimelineRepeats();
        }

        /// <summary>Removes the action nodes whose block matches, with every link touching them.</summary>
        public void RemoveActions(Predicate<ActionBlock> match)
        {
            List<ActionNode> removed = _nodes.OfType<ActionNode>().Where(node => match(node.Action)).ToList();
            foreach (ActionNode node in removed)
            {
                RemoveNode(node);
            }
        }

        public void RemoveAction(ActionBlock action) => RemoveActions(candidate => candidate == action);

        public void Clear()
        {
            _nodes.Clear();
            _links.Clear();
            _bundles.Clear();
            _nextId = FirstId;
        }

        // ---------------------------------------------------------------- timeline bundles (Plans/Bundles.md)

        /// <summary>The timeline's bundles, in the order they were made.</summary>
        public IReadOnlyList<TimelineBundle> Bundles => _bundles;

        /// <summary>"Bundle 1", "Bundle 2"...: the first number no bundle uses yet.</summary>
        public string NextBundleName()
        {
            for (int number = 1; ; number++)
            {
                string name = TimelineBundle.NamePrefix + number.ToString(System.Globalization.CultureInfo.InvariantCulture);
                if (!_bundles.Any(bundle => bundle.Name == name))
                    return name;
            }
        }

        /// <summary>A new bundle at <paramref name="startTime"/> with a copy of <paramref name="repeat"/> (null = runs once), added to the list.</summary>
        public TimelineBundle AddBundle(float startTime, TimelineRepeat repeat)
        {
            TimelineBundle bundle = new TimelineBundle(NextBundleName(), startTime, repeat?.Clone() ?? new TimelineRepeat(), _nextBundleColor++);
            bundle.Id = _nextId++;
            _bundles.Add(bundle);
            return bundle;
        }

        /// <summary>Deletes a bundle; its members stay where they are, unbundled (their start and repeat are kept).</summary>
        public void RemoveBundle(TimelineBundle bundle)
        {
            foreach (GraphLink link in _links.Where(link => link.Bundle == bundle))
            {
                link.Bundle = null;
            }
            _bundles.Remove(bundle);
            SyncTimelineRepeats();
        }

        /// <summary>The bundle <paramref name="action"/> belongs to (its Spawn link's), or null.</summary>
        public TimelineBundle BundleOf(ActionBlock action)
        {
            GraphLink link = LinkInto(action);
            return link != null && link.IsTimelineLink ? link.Bundle : null;
        }

        /// <summary>The timeline actions in <paramref name="bundle"/>, in timeline order.</summary>
        public IEnumerable<ActionBlock> MembersOf(TimelineBundle bundle) =>
            _links.Where(link => link.Bundle == bundle && link.IsTimelineLink && link.Action != null).Select(link => link.Action);

        /// <summary>
        /// Puts <paramref name="action"/> (sitting straight on the timeline) in <paramref name="bundle"/>, taking its start
        /// and repeat, or takes it out (null: it keeps its current start and repeat). Unknown bundles and actions off the
        /// timeline are ignored.
        /// </summary>
        public void SetBundle(ActionBlock action, TimelineBundle bundle)
        {
            GraphLink link = LinkInto(action);
            if (link == null || !link.IsTimelineLink || (bundle != null && !_bundles.Contains(bundle)))
                return;
            link.Bundle = bundle;
            SyncTimelineRepeats();
        }

        /// <summary>Moves a bundle to <paramref name="startTime"/>: every member follows (a lane drag of any member's start needle).</summary>
        public void MoveBundle(TimelineBundle bundle, float startTime)
        {
            bundle.StartTime = startTime;
            SyncTimelineRepeats();
        }

        /// <summary>
        /// After a bundle's start or repeat changed outside the graph's own methods (the bundles popup, TimelineFit): every
        /// member takes them again.
        /// </summary>
        public void ApplyBundles() => SyncTimelineRepeats();

        /// <summary>
        /// The bundles onto their members: a link that no longer comes from the Spawn event leaves its bundle; every
        /// member's action gets the bundle's start time and its link a copy of the bundle's repeat (copies, so scaling one
        /// member's repeat can never scale another's). Called first by SyncTimelineRepeats, so by every link change.
        /// </summary>
        private void SyncBundles()
        {
            foreach (GraphLink link in _links)
            {
                if (link.Bundle == null)
                    continue;
                if (!link.IsTimelineLink || link.Action == null || !_bundles.Contains(link.Bundle))
                {
                    link.Bundle = null;
                    continue;
                }
                link.Action.StartTime = link.Bundle.StartTime;
                link.Repeat = link.Bundle.Repeat.Clone();
            }
        }

        // ---------------------------------------------------------------- restoring a saved graph (Plans/ProjectSaveLoad.md)

        /// <summary>
        /// Replaces the whole graph with saved parts (the project reader): <paramref name="nodes"/> with their ids, then
        /// <paramref name="bundles"/>, then <paramref name="links"/> in saved order (their Bundle pointing at one of
        /// <paramref name="bundles"/> or null), each checked structurally (both ends here, an output pin the node has, one
        /// link into a node, no loop). Then every link reached from an event is checked with CanConnect's placement rules
        /// (the event supports the action, timed blocks straight on the timeline, nothing delayed before an impact block,
        /// no Delay / Repeat after an event AI doesn't follow). What fails is left out (the link's target becomes a draft)
        /// and described to <paramref name="report"/> in user-facing words. Links aren't replayed through Connect: a chain
        /// wired before its parent reached an event would fail "connect this node to an event first" in saved order.
        /// Ends with SyncTimelineRepeats (a bundle wins over its members' saved start and repeat).
        /// </summary>
        internal void Restore(IReadOnlyList<GraphNode> nodes, IReadOnlyList<TimelineBundle> bundles, IReadOnlyList<GraphLink> links,
            int nextId, int nextBundleColor, Action<string> report)
        {
            Clear();
            HashSet<int> usedIds = new HashSet<int>();
            List<GraphNode> nodesWithoutId = new List<GraphNode>();
            foreach (GraphNode node in nodes)
            {
                if (node == null || _nodes.Contains(node))
                    continue;
                if (node is EventNode eventNode && _nodes.OfType<EventNode>().Any(existing => existing.EventType == eventNode.EventType))
                {
                    report?.Invoke($"Skipped a second \"{GraphEventInfo.DisplayName(eventNode.EventType)}\" event.");
                    continue;
                }
                if (node.Id < FirstId || !usedIds.Add(node.Id))
                {
                    node.Id = 0;
                    nodesWithoutId.Add(node);
                }
                _nodes.Add(node);
            }

            foreach (TimelineBundle bundle in bundles)
            {
                if (bundle == null || _bundles.Contains(bundle))
                    continue;
                if (bundle.Id < FirstId || !usedIds.Add(bundle.Id))
                    bundle.Id = 0;
                _bundles.Add(bundle);
            }

            List<GraphLink> linksWithoutId = new List<GraphLink>();
            foreach (GraphLink link in links)
            {
                if (link == null)
                    continue;
                if (!_nodes.Contains(link.From) || !_nodes.Contains(link.To) || link.From == link.To || !link.To.HasInputPin
                    || link.FromPin < 0 || link.FromPin >= link.From.OutputPinCount || LinkInto(link.To) != null || IsReachable(link.To, link.From))
                {
                    if (_nodes.Contains(link.To))
                        report?.Invoke($"Left out a connection into {NodeName(link.To)} that doesn't fit the graph's rules: it is unconnected now (Graph view).");
                    continue;
                }
                if (link.Bundle != null && !_bundles.Contains(link.Bundle))
                    link.Bundle = null;
                if (link.Id < FirstId || !usedIds.Add(link.Id))
                {
                    link.Id = 0;
                    linksWithoutId.Add(link);
                }
                _links.Add(link);
            }

            // The saved counter, never below an id in use; then whatever had no id (or a duplicate) gets a new one.
            _nextId = Math.Max(Math.Max(nextId, FirstId), usedIds.Count > 0 ? usedIds.Max() + 1 : FirstId);
            foreach (GraphNode node in nodesWithoutId)
            {
                node.Id = _nextId++;
            }
            foreach (TimelineBundle bundle in _bundles.Where(bundle => bundle.Id < FirstId))
            {
                bundle.Id = _nextId++;
            }
            foreach (GraphLink link in linksWithoutId)
            {
                link.Id = _nextId++;
            }
            // The saved next colour as it was (the user may have picked colours since); recomputed only when it is missing (negative).
            _nextBundleColor = nextBundleColor >= 0 ? nextBundleColor : _bundles.Count > 0 ? _bundles.Max(bundle => bundle.ColorIndex) + 1 : 0;

            foreach (EventNode eventNode in _nodes.OfType<EventNode>().ToList())
            {
                RemoveMisplacedLinks(eventNode, eventNode.EventType, false, report);
            }
            SyncTimelineRepeats();
        }

        /// <summary>Restore's placement check: drops each link below <paramref name="node"/> whose target doesn't suit its place (CanConnect's rules).</summary>
        private void RemoveMisplacedLinks(GraphNode node, GraphEventType root, bool delayed, Action<string> report)
        {
            foreach (GraphLink link in _links.Where(link => link.From == node).ToList())
            {
                if (!SuitsContext(link.To, node, root, delayed, out string reason))
                {
                    _links.Remove(link);
                    report?.Invoke($"{NodeName(link.To)} is unconnected now (Graph view). {reason}.");
                    continue;
                }
                RemoveMisplacedLinks(link.To, root, delayed || RunsFollowingLater(link.To), report);
            }
        }

        /// <summary>What the user calls a node in a report line.</summary>
        private string NodeName(GraphNode node) => node switch
        {
            ActionNode actionNode when actionNode.Action != null => DisplayNameOf(actionNode.Action),
            FlowNode flowNode => flowNode.DisplayName,
            EventNode eventNode => GraphEventInfo.DisplayName(eventNode.EventType),
            _ => "a node",
        };

        private static bool RunsFollowingLater(GraphNode node) => node is FlowNode flowNode && flowNode.RunsFollowingNodesLater;

        /// <summary>True when <paramref name="target"/> can be reached from <paramref name="start"/> by following links.</summary>
        private bool IsReachable(GraphNode start, GraphNode target)
        {
            Stack<GraphNode> pending = new Stack<GraphNode>();
            HashSet<GraphNode> seen = new HashSet<GraphNode>();
            pending.Push(start);
            while (pending.Count > 0)
            {
                GraphNode current = pending.Pop();
                if (current == target)
                    return true;
                if (!seen.Add(current))
                    continue;
                foreach (GraphLink link in _links.Where(link => link.From == current))
                {
                    pending.Push(link.To);
                }
            }
            return false;
        }

        /// <summary>Whether <paramref name="node"/> may sit right after <paramref name="parent"/> in a <paramref name="root"/> chain.</summary>
        private static bool SuitsContext(GraphNode node, GraphNode parent, GraphEventType root, bool delayed, out string reason)
        {
            reason = null;
            switch (node)
            {
                case ActionNode actionNode:
                    ActionBlock action = actionNode.Action;
                    if (!action.Supports(root))
                    {
                        reason = $"{action.BlockName} can't run {GraphEventInfo.DisplayName(root).ToLowerInvariant()}";
                        return false;
                    }
                    if (action is TimedActionBlock && !(parent is EventNode))
                    {
                        reason = $"{action.BlockName} lasts a while: it can only sit straight on the timeline";
                        return false;
                    }
                    if (action is ImpactActionBlock && delayed)
                    {
                        reason = $"{action.BlockName} needs the impact itself: it can't come after a delay or a repeat";
                        return false;
                    }
                    return true;

                case FlowNode flowNode when flowNode.RunsFollowingNodesLater:
                    if (!GraphEventInfo.AllowsDelay(root))
                    {
                        reason = $"A {flowNode.DisplayName.ToLowerInvariant()} can't follow {GraphEventInfo.DisplayName(root).ToLowerInvariant()}: the projectile is gone by then";
                        return false;
                    }
                    return true;

                default:
                    return true;
            }
        }

        /// <summary>Whether everything already following <paramref name="node"/> still suits the new context.</summary>
        private bool SubtreeSuits(GraphNode node, GraphEventType root, bool delayed, out string reason)
        {
            reason = null;
            foreach (GraphLink link in _links.Where(link => link.From == node).ToList())
            {
                bool childDelayed = delayed || RunsFollowingLater(link.To);
                if (!SuitsContext(link.To, node, root, delayed, out reason) || !SubtreeSuits(link.To, root, childDelayed, out reason))
                    return false;
            }
            return true;
        }

        /// <summary>After a move to another event: disconnects the children that no longer suit it (they become drafts).</summary>
        private void DisconnectInvalidDescendants(GraphNode node)
        {
            GraphEventType? root = RootEvent(node);
            if (root == null)
                return;

            bool delayed = RunsFollowingLater(node) || IsDelayed(node);
            foreach (GraphLink link in _links.Where(link => link.From == node).ToList())
            {
                bool childDelayed = delayed || RunsFollowingLater(link.To);
                if (!SuitsContext(link.To, node, root.Value, delayed, out _) || !SubtreeSuits(link.To, root.Value, childDelayed, out _))
                {
                    _links.Remove(link);
                }
            }
        }
    }
}
