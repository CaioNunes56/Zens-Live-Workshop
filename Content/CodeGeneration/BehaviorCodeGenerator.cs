using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using ZensLiveWorkshop.Content.ActionBlocks;
using ZensLiveWorkshop.Content.Behavior;
using ZensLiveWorkshop.Content.Workshop;

namespace ZensLiveWorkshop.Content.CodeGeneration
{
    /// <summary>
    /// Writes the behaviour graph (WorkshopValues.Behavior) into the generated ModProjectile: the per-projectile state
    /// fields, the parts of AI() (spawn-time flow nodes, delay timers, timeline actions with what is chained after
    /// them), OnTileCollide, OnHitNPC and OnKill. It walks the graph exactly like the previewer
    /// (SimulatorProjectile.RunNode): an action's statements then what follows it; a delay sets its timer (counted
    /// down at the start of AI()); a branch becomes if/else. Draft nodes (not reached from an event) are skipped.
    /// <para>Per-projectile state is one instance field per (owner, slot) that the graph's links and nodes declare
    /// (<see cref="GeneratedStateFields"/>, allocated in BehaviorGraph.LinksInRunOrder): Delay timers, Branch "first N"
    /// counters, trigger-limit counters and blocks' own slots. Synced slots also get SendExtraAI / ReceiveExtraAI.</para>
    /// </summary>
    internal sealed class BehaviorCodeGenerator
    {
        /// <summary>Generated OnTileCollide local: true once an impact block (which keeps the projectile alive) ran this hit.</summary>
        public const string ImpactBlockRanVariable = "impactBlockRan";
        /// <summary>Generated OnTileCollide local: true when an action that ran votes to kill the projectile.</summary>
        public const string ImpactKillVariable = "killProjectile";
        public const string SpawnFlowRanField = "spawnFlowRan";
        /// <summary>Ticks since spawn, usable in every hook (AI's elapsedTicks local only exists in AI()).</summary>
        private const string ElapsedTicksExpression = "(LifeTime - Projectile.timeLeft)";

        private const string Indent3 = "\t\t\t";

        /// <summary>Names the generated class already uses for members and locals: a state field never takes one.</summary>
        private static readonly string[] ReservedNames =
        {
            SpawnFlowRanField, ImpactBlockRanVariable, ImpactKillVariable, WeaponCompiler.ElapsedTimeVariable, "LifeTime", "blockIsActiveThisFrame",
        };

        private readonly BehaviorGraph _graph;
        private readonly GeneratedStateFields _state = new GeneratedStateFields(ReservedNames);
        private readonly List<GraphLink> _spawnFlowLinks;

        public BehaviorCodeGenerator(BehaviorGraph graph)
        {
            _graph = graph;

            // One field per declared slot of every reached link and node, in run order (also the multiplayer sync order).
            foreach (GraphLink link in graph.LinksInRunOrder())
            {
                _state.Allocate(link, (link.From is EventNode eventNode ? eventNode.EventType.ToString() : string.Empty) + "Link");
                switch (link.To)
                {
                    case ActionNode actionNode:
                        _state.Allocate(actionNode.Action, actionNode.Action.BlockName);
                        actionNode.Action.GeneratedState = _state;
                        break;
                    case FlowNode flowNode:
                        _state.Allocate(flowNode, flowNode.DisplayName);
                        break;
                }
            }

            _spawnFlowLinks = graph.LinksFrom(graph.Event(GraphEventType.Spawn), GraphNode.ThenPin)
                .Where(link => link.To is FlowNode)
                .ToList();
        }

        /// <summary>Usings the connected actions need (drafts don't count).</summary>
        public IEnumerable<string> RequiredUsings()
        {
            List<string> usings = new List<string>();
            foreach (GraphNode node in _graph.Nodes)
            {
                if (node is ActionNode actionNode && _graph.RootEvent(node) != null)
                {
                    foreach (string required in actionNode.Action.RequiredUsings)
                    {
                        if (!usings.Contains(required))
                            usings.Add(required);
                    }
                }
            }
            foreach (string required in _state.RequiredUsings)
            {
                if (!usings.Contains(required))
                    usings.Add(required);
            }
            return usings;
        }

        /// <summary>Per-projectile state fields: one per declared (owner, slot), then the spawn-flow flag.</summary>
        public void AppendFields(StringBuilder builder)
        {
            _state.AppendDeclarations(builder);
            if (_spawnFlowLinks.Count > 0)
                builder.AppendLine($"\t\tprivate bool {SpawnFlowRanField};");
        }

        /// <summary>
        /// Start of AI(), after the launch setup: the flow nodes linked straight from Spawn (once, on the first tick),
        /// then every delay timer counted down, running what follows a delay when it reaches 0. Same order as
        /// SimulatorProjectile.AI. Writes nothing without flow nodes.
        /// </summary>
        public void AppendAIFlow(StringBuilder builder)
        {
            if (_spawnFlowLinks.Count > 0)
            {
                builder.AppendLine($"{Indent3}if (!{SpawnFlowRanField})");
                builder.AppendLine($"{Indent3}{{");
                builder.AppendLine($"{Indent3}\t{SpawnFlowRanField} = true;");
                StringBuilder body = new StringBuilder();
                foreach (GraphLink link in _spawnFlowLinks)
                {
                    body.Append(EmitNode(link.To, GraphEventType.Spawn, inImpact: false));
                }
                builder.Append(GeneratedCodeFormat.Indent(body.ToString()));
                builder.AppendLine($"{Indent3}}}");
                builder.AppendLine();
            }

            // In run order, like SimulatorProjectile.TickDelays.
            foreach (GraphLink link in _graph.LinksInRunOrder())
            {
                if (link.To is not DelayNode delay || !_state.TryGetName(delay, DelayNode.TimerSlot, out string timer))
                    continue;

                GraphEventType root = _graph.RootEvent(delay) ?? GraphEventType.Spawn;
                builder.AppendLine($"{Indent3}// Delay: {Seconds(delay.DelaySeconds)} later");
                builder.AppendLine($"{Indent3}if ({timer} > 0 && --{timer} == 0)");
                builder.AppendLine($"{Indent3}{{");
                builder.Append(GeneratedCodeFormat.Indent(EmitChildren(delay, GraphNode.ThenPin, root, inImpact: false)));
                builder.AppendLine($"{Indent3}}}");
                builder.AppendLine();
            }
        }

        /// <summary>
        /// Code of one action sitting straight on the timeline. Instant actions: their tick guard, with what is chained
        /// after them inside it (identical to the block's ToString() when nothing is chained). Timed: ToString().
        /// </summary>
        public string TimelineActionCode(ActionBlock action)
        {
            if (action is not InstantActionBlock instant)
                return action.ToString();

            ActionNode node = _graph.NodeOf(action);
            string body = instant.GenerateStatements(GraphEventType.Spawn) + EmitChildren(node, GraphNode.ThenPin, GraphEventType.Spawn, inImpact: false);
            return instant.TimelineGuard + $"{Indent3}{{\n" + GeneratedCodeFormat.Indent(body) + $"{Indent3}}}\n";
        }

        /// <summary>
        /// The OnTileCollide override running the TileImpact event's links in order. Mirrors
        /// SimulatorProjectile.HandleImpact and TriggerLimit.TryTrigger: an action whose link limit is used up is
        /// skipped; only impact blocks (Bounce) can keep the projectile alive (<c>impactBlockRan</c>); it dies when an
        /// action that ran votes to kill (KillsProjectile, or the link's last trigger with despawn on), or when no
        /// impact block ran (tModLoader's default). Empty string when nothing is linked from the event.
        /// </summary>
        public string GenerateOnTileCollide()
        {
            List<GraphLink> links = _graph.LinksFrom(_graph.Event(GraphEventType.TileImpact), GraphNode.ThenPin).ToList();
            if (links.Count == 0)
                return string.Empty;

            StringBuilder builder = new StringBuilder();
            builder.AppendLine();
            builder.AppendLine($"\t\t{GeneratedCodeConstants.ModProjectileOnTileCollideSignature}");
            builder.AppendLine("\t\t{");
            builder.AppendLine($"{Indent3}bool {ImpactBlockRanVariable} = false;");
            builder.AppendLine($"{Indent3}bool {ImpactKillVariable} = false;");

            foreach (GraphLink link in links)
            {
                builder.AppendLine();
                if (link.To is not ActionNode actionNode)
                {
                    builder.AppendLine($"{Indent3}// {NodeName(link.To)}");
                    builder.Append(EmitNode(link.To, GraphEventType.TileImpact, inImpact: true));
                    continue;
                }

                ActionBlock action = actionNode.Action;
                bool isImpactBlock = action is ImpactActionBlock;
                bool killsProjectile = action is ImpactActionBlock impactAction && impactAction.KillsProjectile;
                string code = action.GenerateStatements(GraphEventType.TileImpact);
                string chain = EmitChildren(actionNode, GraphNode.ThenPin, GraphEventType.TileImpact, inImpact: true);

                if (!_state.TryGetName(link, TriggerLimit.TriggerCountSlot, out string counter))
                {
                    builder.AppendLine($"{Indent3}// {action.BlockName}: every impact");
                    if (isImpactBlock)
                        builder.AppendLine($"{Indent3}{ImpactBlockRanVariable} = true;");
                    builder.Append(code);
                    if (killsProjectile)
                        builder.AppendLine($"{Indent3}{ImpactKillVariable} = true;");
                    builder.Append(chain);
                    continue;
                }

                TriggerLimit triggerLimit = link.Limit;
                string limit = triggerLimit.MaxTriggers.ToString(CultureInfo.InvariantCulture);
                builder.AppendLine($"{Indent3}// {action.BlockName}: first {limit} impacts{(triggerLimit.DespawnAfterMaxTriggers ? ", then the projectile despawns" : "")}");
                builder.AppendLine($"{Indent3}if ({counter} < {limit})");
                builder.AppendLine($"{Indent3}{{");
                if (isImpactBlock)
                    builder.AppendLine($"{Indent3}\t{ImpactBlockRanVariable} = true;");
                builder.Append(GeneratedCodeFormat.Indent(code));
                builder.AppendLine($"{Indent3}\t{counter}++;");
                if (killsProjectile)
                {
                    builder.AppendLine($"{Indent3}\t{ImpactKillVariable} = true;");
                }
                else if (triggerLimit.DespawnAfterMaxTriggers)
                {
                    builder.AppendLine($"{Indent3}\tif ({counter} >= {limit})");
                    builder.AppendLine($"{Indent3}\t{{");
                    builder.AppendLine($"{Indent3}\t\t{ImpactKillVariable} = true;");
                    builder.AppendLine($"{Indent3}\t}}");
                }
                builder.Append(GeneratedCodeFormat.Indent(chain));
                builder.AppendLine($"{Indent3}}}");
            }

            builder.AppendLine();
            builder.AppendLine($"{Indent3}return {ImpactKillVariable} || !{ImpactBlockRanVariable};");
            builder.AppendLine("\t\t}");

            return builder.ToString();
        }

        /// <summary>
        /// An event hook without trigger limits or return value (OnHitNPC, OnKill): each node linked from the event, in
        /// order, with what follows it. Empty string when nothing is linked (the hook isn't overridden).
        /// </summary>
        public string GenerateEventMethod(string signature, GraphEventType eventType)
        {
            List<GraphLink> links = _graph.LinksFrom(_graph.Event(eventType), GraphNode.ThenPin).ToList();
            if (links.Count == 0)
                return string.Empty;

            StringBuilder builder = new StringBuilder();
            builder.AppendLine();
            builder.AppendLine($"\t\t{signature}");
            builder.AppendLine("\t\t{");
            for (int i = 0; i < links.Count; i++)
            {
                if (i > 0)
                    builder.AppendLine();
                builder.AppendLine($"{Indent3}// {NodeName(links[i].To)}");
                builder.Append(EmitNode(links[i].To, eventType, inImpact: false));
            }
            builder.AppendLine("\t\t}");
            return builder.ToString();
        }

        /// <summary>
        /// SendExtraAI / ReceiveExtraAI for the synced state fields (empty without any). Every built-in slot (counters,
        /// timers) is local, so today only a block declaring a synced slot adds them.
        /// </summary>
        public string GenerateNetSyncMethods() => _state.GenerateNetSyncMethods();

        /// <summary>Code for what is linked from <paramref name="node"/>'s <paramref name="pin"/>, in order (3-tab base indent).</summary>
        private string EmitChildren(GraphNode node, int pin, GraphEventType eventType, bool inImpact)
        {
            if (node == null)
                return string.Empty;

            StringBuilder builder = new StringBuilder();
            foreach (GraphLink link in _graph.LinksFrom(node, pin))
            {
                builder.Append(EmitNode(link.To, eventType, inImpact));
            }
            return builder.ToString();
        }

        /// <summary>
        /// One reached node, like SimulatorProjectile.RunNode: an action's statements then what follows it (inside
        /// OnTileCollide an impact block also sets impactBlockRan / killProjectile); a delay sets its timer; a branch
        /// becomes if/else.
        /// </summary>
        private string EmitNode(GraphNode node, GraphEventType eventType, bool inImpact)
        {
            StringBuilder builder = new StringBuilder();
            switch (node)
            {
                case ActionNode actionNode:
                    ActionBlock action = actionNode.Action;
                    bool impactBlock = inImpact && action is ImpactActionBlock;
                    if (impactBlock)
                        builder.AppendLine($"{Indent3}{ImpactBlockRanVariable} = true;");
                    builder.Append(action.GenerateStatements(eventType));
                    if (impactBlock && ((ImpactActionBlock)action).KillsProjectile)
                        builder.AppendLine($"{Indent3}{ImpactKillVariable} = true;");
                    builder.Append(EmitChildren(actionNode, GraphNode.ThenPin, eventType, inImpact));
                    break;

                case DelayNode delayNode:
                    if (_state.TryGetName(delayNode, DelayNode.TimerSlot, out string timer))
                        builder.AppendLine($"{Indent3}{timer} = {delayNode.DelayTicks.ToString(CultureInfo.InvariantCulture)}; // {Seconds(delayNode.DelaySeconds)}");
                    break;

                case BranchNode branchNode:
                    string whenTrue = EmitChildren(branchNode, BranchNode.TruePin, eventType, inImpact);
                    string whenFalse = EmitChildren(branchNode, BranchNode.FalsePin, eventType, inImpact);
                    builder.AppendLine($"{Indent3}if ({Condition(branchNode)})");
                    builder.AppendLine($"{Indent3}{{");
                    builder.Append(GeneratedCodeFormat.Indent(whenTrue));
                    builder.AppendLine($"{Indent3}}}");
                    if (whenFalse.Length > 0)
                    {
                        builder.AppendLine($"{Indent3}else");
                        builder.AppendLine($"{Indent3}{{");
                        builder.Append(GeneratedCodeFormat.Indent(whenFalse));
                        builder.AppendLine($"{Indent3}}}");
                    }
                    break;
            }
            return builder.ToString();
        }

        /// <summary>Same checks as SimulatorProjectile.EvaluateBranch.</summary>
        private string Condition(BranchNode branch)
        {
            switch (branch.Condition)
            {
                case BranchCondition.FirstTimes:
                    int times = (int)System.MathF.Round(branch.Threshold);
                    return $"{_state.Name(branch, BranchNode.TimesReachedSlot)}++ < {times.ToString(CultureInfo.InvariantCulture)}";
                case BranchCondition.ElapsedAtLeast:
                    int ticks = (int)System.MathF.Round(branch.Threshold * WeaponCompiler.TicksPerSecond);
                    return $"{ElapsedTicksExpression} >= {ticks.ToString(CultureInfo.InvariantCulture)}";
                case BranchCondition.SpeedAtLeast:
                default:
                    return $"{WeaponCompiler.ProjectileVelocityVariable}.Length() >= {GeneratedCodeFormat.Float(branch.Threshold)}";
            }
        }

        private static string NodeName(GraphNode node) => node switch
        {
            ActionNode actionNode => actionNode.Action.BlockName,
            FlowNode flowNode => flowNode.DisplayName,
            _ => string.Empty,
        };

        private static string Seconds(float seconds) => seconds.ToString("0.##", CultureInfo.InvariantCulture) + "s";
    }
}
