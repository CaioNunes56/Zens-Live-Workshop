using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using ZensLiveWorkshop.Content.ActionBlocks;
using ZensLiveWorkshop.Content.Behavior;
using ZensLiveWorkshop.Content.Behavior.Conditions;
using ZensLiveWorkshop.Content.Behavior.Motion;
using ZensLiveWorkshop.Content.State;
using ZensLiveWorkshop.Content.Workshop;

namespace ZensLiveWorkshop.Content.CodeGeneration
{
    /// <summary>
    /// Writes the behaviour graph (WorkshopValues.Behavior) into the generated ModProjectile: the per-projectile state
    /// fields, the parts of AI() (spawn-time flow nodes, delay and repeat checks, timeline actions with what is chained
    /// after them), OnTileCollide, OnHitNPC and OnKill. It walks the graph exactly like the shared runner the previewer
    /// uses (Behavior.BehaviorRunner.RunNode): an action's statements then what follows it; a delay stores the tick it fires on
    /// (checked at the start of AI()); a repeat runs what follows it and stores its next run's tick (and count), checked
    /// with the delays; a branch becomes if/else. Draft nodes (not reached from an event) are skipped.
    /// <para>Per-projectile state is one instance field per (owner, slot) that the graph's links, nodes and the nodes'
    /// conditions declare (<see cref="GeneratedStateFields"/>, allocated in BehaviorGraph.LinksInRunOrder): Delay and Repeat fire ticks,
    /// Branch condition state ("first N" counters), trigger-limit counters and blocks' own slots. Synced slots also get
    /// SendExtraAI / ReceiveExtraAI.</para>
    /// </summary>
    internal sealed class BehaviorCodeGenerator
    {
        /// <summary>Which generated hook a node's code is written into (what locals exist there).</summary>
        private enum HookContext
        {
            /// <summary>AI(): the spawn-time flow, the delay and repeat checks, the timeline (velocitySet exists).</summary>
            AI,
            /// <summary>OnTileCollide: impact blocks vote with impactBlockRan / killProjectile.</summary>
            OnTileCollide,
            /// <summary>OnHitNPC, OnKill.</summary>
            OtherHook,
        }

        /// <summary>Generated OnTileCollide local: true once an impact block (which keeps the projectile alive) ran this hit.</summary>
        public const string ImpactBlockRanVariable = "impactBlockRan";
        /// <summary>Generated OnTileCollide local: true when an action that ran votes to kill the projectile.</summary>
        public const string ImpactKillVariable = "killProjectile";
        public const string SpawnFlowRanField = "spawnFlowRan";

        private const string Indent3 = "\t\t\t";

        /// <summary>Names the generated class already uses for members and locals: a state field never takes one.</summary>
        private static readonly string[] ReservedNames =
        {
            SpawnFlowRanField, ImpactBlockRanVariable, ImpactKillVariable, WeaponCompiler.ElapsedTimeVariable, "LifeTime",
            MotionPipelineCodeGenerator.VelocitySetVariable, MotionPipelineCodeGenerator.ApplyDefaultForcesVariable,
            MotionPipelineCodeGenerator.HeldVariable, MotionPipelineCodeGenerator.HeldOnEnemyVariable, MotionPipelineCodeGenerator.HeldEnemyCenterVariable,
            // Generated helper methods (GeneratedHelper keys).
            Behavior.Targets.TargetSelector.FindNearestEnemyMethod,
            Behavior.Targets.SplashDamage.HelperMethod, Behavior.Targets.SplashDamage.RadiusField,
        };

        private readonly BehaviorGraph _graph;
        private readonly GeneratedStateFields _state = new GeneratedStateFields(ReservedNames);
        private readonly List<GraphLink> _spawnFlowLinks;

        public BehaviorCodeGenerator(BehaviorGraph graph)
        {
            _graph = graph;

            // One field per declared slot of every reached link and node, in run order, then the motion pipeline's shared
            // owners when needed (BehaviorStateOwners: also the multiplayer sync order the in-world interpreter uses).
            foreach ((IStateOwner owner, string baseName) in BehaviorStateOwners.InRunOrder(graph))
            {
                _state.Allocate(owner, baseName);
                if (owner is ActionBlock action)
                    action.GeneratedState = _state;
                else if (owner is BehaviorCondition condition)
                    condition.GeneratedState = _state;
            }

            _spawnFlowLinks = graph.LinksFrom(graph.Event(GraphEventType.Spawn), GraphNode.ThenPin)
                .Where(link => link.To is FlowNode)
                .ToList();
        }

        /// <summary>
        /// The field holding this projectile's <see cref="MotionPipeline.GravityOnSlot"/>, or null when no connected block
        /// changes the default forces (gravity is then always on and the generated code doesn't test it).
        /// </summary>
        public string GravityOnField => _state.TryGetName(MotionPipeline.DefaultForces, MotionPipeline.GravityOnSlot, out string name) ? name : null;

        /// <summary>The field holding <see cref="MotionPipeline.HoldUntilTickSlot"/>, or null when no connected block starts a hold.</summary>
        public string HoldUntilTickField => _state.TryGetName(MotionPipeline.Hold, MotionPipeline.HoldUntilTickSlot, out string name) ? name : null;

        /// <summary>The generated field of a slot of a shared owner (the motion pipeline's enemy hold...), or null when it isn't allocated.</summary>
        public string SharedStateField(IStateOwner owner, StateSlot slot) => _state.TryGetName(owner, slot, out string name) ? name : null;

        /// <summary><c>field = value;</c> (+ netUpdate for a Synced slot) for a shared owner's allocated slot (3-tab indent).</summary>
        public string SharedStateAssignment(IStateOwner owner, StateSlot slot, string valueExpression) => _state.Assignment(owner, slot, valueExpression);

        /// <summary>The field holding <see cref="MotionPipeline.HoldKillsSlot"/>, or null (see <see cref="HoldUntilTickField"/>).</summary>
        public string HoldKillsField => _state.TryGetName(MotionPipeline.Hold, MotionPipeline.HoldKillsSlot, out string name) ? name : null;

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

        /// <summary>
        /// The helper methods the connected actions need (ActionBlock.RequiredHelpers), each once (by key), in the order
        /// they are first needed (drafts don't count).
        /// </summary>
        public IEnumerable<GeneratedHelper> RequiredHelpers()
        {
            List<GeneratedHelper> helpers = new List<GeneratedHelper>();
            HashSet<string> keys = new HashSet<string>(System.StringComparer.Ordinal);
            foreach (GraphNode node in _graph.Nodes)
            {
                if (node is ActionNode actionNode && _graph.RootEvent(node) != null)
                {
                    foreach (GeneratedHelper helper in actionNode.Action.RequiredHelpers)
                    {
                        if (keys.Add(helper.Key))
                            helpers.Add(helper);
                    }
                }
            }
            return helpers;
        }

        /// <summary>Writes <see cref="RequiredHelpers"/> as methods of the generated class (nothing when none is needed).</summary>
        public void AppendHelperMethods(StringBuilder builder)
        {
            foreach (GeneratedHelper helper in RequiredHelpers())
            {
                builder.Append(helper.Source);
            }
        }

        /// <summary>Per-projectile state fields: one per declared (owner, slot), then the spawn-flow flag.</summary>
        public void AppendFields(StringBuilder builder)
        {
            _state.AppendDeclarations(builder);
            if (_spawnFlowLinks.Count > 0)
                builder.AppendLine($"\t\tprivate bool {SpawnFlowRanField};");
        }

        /// <summary>
        /// Start of AI(), after the launch setup and the elapsedTicks local: the flow nodes linked straight from Spawn
        /// (once, on the first tick), then every delay and repeat whose fire tick is this tick runs what follows it
        /// (TickRule: reached on tick T, a wait of N fires on T + N). Same order as BehaviorRunner.AI
        /// (RunDueWaits). Writes nothing without flow nodes.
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
                    body.Append(EmitNode(link.To, GraphEventType.Spawn, HookContext.AI));
                }
                builder.Append(GeneratedCodeFormat.Indent(body.ToString()));
                builder.AppendLine($"{Indent3}}}");
                builder.AppendLine();
            }

            // In run order, like BehaviorRunner.RunDueWaits.
            foreach (GraphLink link in _graph.LinksInRunOrder())
            {
                switch (link.To)
                {
                    case DelayNode delay when _state.TryGetName(delay, DelayNode.FireTickSlot, out string fireTick):
                        builder.AppendLine($"{Indent3}// Delay: {Seconds(delay.DelaySeconds)} later");
                        builder.AppendLine($"{Indent3}if ({fireTick} == {WeaponCompiler.ElapsedTimeVariable})");
                        builder.AppendLine($"{Indent3}{{");
                        builder.Append(GeneratedCodeFormat.Indent(EmitChildren(delay, GraphNode.ThenPin, RootOf(delay), HookContext.AI)));
                        builder.AppendLine($"{Indent3}}}");
                        builder.AppendLine();
                        break;

                    case RepeatNode repeat when _state.TryGetName(repeat, RepeatNode.NextRunTickSlot, out string nextRunTick):
                        AppendRepeatRun(builder, repeat, nextRunTick);
                        break;
                }
            }
        }

        /// <summary>
        /// One running repeat's later run in AI(), like BehaviorRunner.RunRepeatIfDue: on its next run's tick it
        /// re-arms for one interval later (until death, or while runs are left) and runs what follows it.
        /// </summary>
        private void AppendRepeatRun(StringBuilder builder, RepeatNode repeat, string nextRunTick)
        {
            string rearm = $"{nextRunTick} = {WeaponCompiler.ElapsedTimeVariable} + {repeat.IntervalTicks.ToString(CultureInfo.InvariantCulture)};";
            builder.AppendLine($"{Indent3}// Repeat: every {Seconds(repeat.IntervalSeconds)}, {RepeatExtent(repeat)}");
            builder.AppendLine($"{Indent3}if ({nextRunTick} == {WeaponCompiler.ElapsedTimeVariable})");
            builder.AppendLine($"{Indent3}{{");
            if (repeat.UntilDeath)
            {
                builder.AppendLine($"{Indent3}\t{rearm}");
            }
            else
            {
                builder.AppendLine($"{Indent3}\tif (--{_state.Name(repeat, RepeatNode.RunsLeftSlot)} > 0)");
                builder.AppendLine($"{Indent3}\t{{");
                builder.AppendLine($"{Indent3}\t\t{rearm}");
                builder.AppendLine($"{Indent3}\t}}");
            }
            builder.Append(GeneratedCodeFormat.Indent(EmitChildren(repeat, GraphNode.ThenPin, RootOf(repeat), HookContext.AI)));
            builder.AppendLine($"{Indent3}}}");
            builder.AppendLine();
        }

        /// <summary>
        /// Where a repeat is reached (again): its next run (one interval from this tick) and runs left start over, like
        /// BehaviorRunner.StartRepeat; what follows it is written right after (its first run). Any hook can reach
        /// it, so the tick is <see cref="GeneratedCodeConstants.ElapsedTicksInAnyHook"/>.
        /// </summary>
        private string RepeatStart(RepeatNode repeat)
        {
            StringBuilder builder = new StringBuilder();
            if (!repeat.HasLaterRuns)
            {
                builder.AppendLine($"{Indent3}// Repeat: once (1 time in all, nothing to repeat)");
                return builder.ToString();
            }

            string nextRun = $"{_state.Name(repeat, RepeatNode.NextRunTickSlot)} = {FireTickExpression(repeat.IntervalTicks)};";
            if (repeat.UntilDeath)
            {
                builder.AppendLine($"{Indent3}{nextRun} // now, then every {Seconds(repeat.IntervalSeconds)} {RepeatExtent(repeat)}");
                return builder.ToString();
            }

            string runsLeft = (repeat.Times - 1).ToString(CultureInfo.InvariantCulture);
            builder.AppendLine($"{Indent3}{_state.Name(repeat, RepeatNode.RunsLeftSlot)} = {runsLeft}; // now, then every {Seconds(repeat.IntervalSeconds)}, {RepeatExtent(repeat)}");
            builder.AppendLine($"{Indent3}{nextRun}");
            return builder.ToString();
        }

        /// <summary>TickRule.FireTick in generated code, valid in every hook: <c>(LifeTime - Projectile.timeLeft) + waitTicks</c>.</summary>
        private static string FireTickExpression(int waitTicks) =>
            $"{GeneratedCodeConstants.ElapsedTicksInAnyHook} + {waitTicks.ToString(CultureInfo.InvariantCulture)}";

        private static string RepeatExtent(RepeatNode repeat) =>
            repeat.UntilDeath ? "until the projectile dies" : $"{repeat.Times.ToString(CultureInfo.InvariantCulture)} time(s) in all";

        private GraphEventType RootOf(GraphNode node) => _graph.RootEvent(node) ?? GraphEventType.Spawn;

        /// <summary>
        /// Code of one action sitting straight on the timeline. Instant actions: their tick guard, with what is chained
        /// after them inside it (identical to the block's ToString() when nothing is chained). Timed: ToString().
        /// </summary>
        public string TimelineActionCode(ActionBlock action)
        {
            if (action is TimedActionBlock timed)
                return timed.ToString() + CycleEndCode(timed);
            if (action is not InstantActionBlock instant)
                return action.ToString();

            return instant.TimelineGuard + $"{Indent3}{{\n" + GeneratedCodeFormat.Indent(InstantBody(instant)) + $"{Indent3}}}\n";
        }

        /// <summary>An instant timeline action's statements, its velocity claim and what is chained after it (3-tab indent).</summary>
        private string InstantBody(InstantActionBlock instant)
        {
            ActionNode node = _graph.NodeOf(instant);
            return instant.GenerateStatements(GraphEventType.Spawn) + VelocityClaim(instant) + EmitChildren(node, GraphNode.ThenPin, GraphEventType.Spawn, HookContext.AI);
        }

        // ---------------------------------------------------------------- merged timeline guards (Plans/Bundles.md)

        /// <summary>
        /// The code of timeline actions written in <paramref name="actions"/>' order (the timeline pass, or one motion
        /// stage), one chunk per guard. Blocks that run on exactly the same ticks share ONE guard: instants with the same
        /// schedule (start tick and repeat), timed blocks with the same window and schedule (their end moments share one end
        /// guard too). A block joins an earlier group only if the resulting order still runs, on every tick of the lifetime,
        /// every pair of blocks that can both run on that tick in today's order (checked tick by tick), so the projectile
        /// does exactly what it did with one guard per block. A group of one is today's code, unchanged
        /// (<see cref="TimelineActionCode"/>): a weapon whose blocks never share a tick exports the same text as before.
        /// The previewer has no guards: nothing to change there.
        /// </summary>
        public List<string> TimelineCode(IReadOnlyList<ActionBlock> actions)
        {
            int lifetimeTicks = WeaponCompiler.LifetimeTicks(WorkshopValues.Lifetime);
            List<System.Collections.BitArray> runTicks = actions.Select(action => RunTicks(action, lifetimeTicks)).ToList();
            // Which pairs can run on the same tick (once: every join attempt checks the order against it).
            bool[,] overlaps = new bool[actions.Count, actions.Count];
            for (int a = 0; a < actions.Count; a++)
            {
                for (int b = a + 1; b < actions.Count; b++)
                {
                    overlaps[a, b] = overlaps[b, a] = Overlap(runTicks[a], runTicks[b]);
                }
            }
            List<List<int>> groups = new List<List<int>>();

            for (int index = 0; index < actions.Count; index++)
            {
                bool placed = false;
                if (CanShareGuard(actions[index]))
                {
                    foreach (List<int> group in groups)
                    {
                        if (!SameGuard(actions[group[0]], actions[index]))
                            continue;

                        group.Add(index);
                        if (KeepsOrder(groups, overlaps))
                        {
                            placed = true;
                            break;
                        }
                        group.RemoveAt(group.Count - 1);
                    }
                }
                if (!placed)
                    groups.Add(new List<int> { index });
            }

            return groups.Select(group => group.Count == 1
                ? TimelineActionCode(actions[group[0]])
                : SharedGuardCode(group.Select(i => actions[i]).ToList())).ToList();
        }

        /// <summary>The ticks (0 .. lifetime - 1) a timeline action's code runs on: its windows and, if it has one, its end moments.</summary>
        private static System.Collections.BitArray RunTicks(ActionBlock action, int lifetimeTicks)
        {
            System.Collections.BitArray ticks = new System.Collections.BitArray(System.Math.Max(1, lifetimeTicks));
            TimelineRepeat.Schedule schedule = action.TimelineSchedule;
            bool hasEnd = action is TimedActionBlock timed && timed.HasCycleEnd;
            for (int tick = 0; tick < lifetimeTicks; tick++)
            {
                ticks[tick] = schedule.RunsOn(tick) || (hasEnd && schedule.IsEndTick(tick));
            }
            return ticks;
        }

        /// <summary>
        /// Whether the groups, written in order, keep every pair of blocks that share a tick in their original order
        /// (lower index first): for each such pair, the earlier block's group comes first, or both are in one group in order.
        /// </summary>
        private static bool KeepsOrder(List<List<int>> groups, bool[,] overlaps)
        {
            Dictionary<int, (int Group, int Place)> position = new Dictionary<int, (int, int)>();
            for (int g = 0; g < groups.Count; g++)
            {
                for (int place = 0; place < groups[g].Count; place++)
                {
                    position[groups[g][place]] = (g, place);
                }
            }

            List<int> placed = position.Keys.OrderBy(index => index).ToList();
            for (int a = 0; a < placed.Count; a++)
            {
                for (int b = a + 1; b < placed.Count; b++)
                {
                    (int Group, int Place) first = position[placed[a]];
                    (int Group, int Place) second = position[placed[b]];
                    bool inOrder = first.Group < second.Group || (first.Group == second.Group && first.Place < second.Place);
                    if (!inOrder && overlaps[placed[a], placed[b]])
                        return false;
                }
            }
            return true;
        }

        private static bool Overlap(System.Collections.BitArray first, System.Collections.BitArray second)
        {
            for (int tick = 0; tick < first.Length; tick++)
            {
                if (first[tick] && second[tick])
                    return true;
            }
            return false;
        }

        /// <summary>
        /// Instants always; a timed block when its ToString() is its window guard around a braced body (every timed block
        /// today), so the body can move into a shared guard unchanged. Anything else keeps its own guard.
        /// </summary>
        private static bool CanShareGuard(ActionBlock action) =>
            action is InstantActionBlock || (action is TimedActionBlock timed && TimedBody(timed) != null);

        /// <summary>Same kind and the same schedule (start tick, window, repeat interval and count): the same guard.</summary>
        private static bool SameGuard(ActionBlock first, ActionBlock second)
        {
            if ((first is TimedActionBlock) != (second is TimedActionBlock))
                return false;
            TimelineRepeat.Schedule a = first.TimelineSchedule;
            TimelineRepeat.Schedule b = second.TimelineSchedule;
            return a.Start == b.Start && a.Window == b.Window && a.Every == b.Every && a.Count == b.Count;
        }

        /// <summary>A timed block's window code without its guard and braces (4-tab indent), or null when it isn't written that way.</summary>
        private static string TimedBody(TimedActionBlock timed)
        {
            string code = timed.ToString();
            string opening = timed.TimelineWindowGuardText + $"{Indent3}{{\n";
            string closing = $"{Indent3}}}\n";
            if (!code.StartsWith(opening, System.StringComparison.Ordinal) || !code.EndsWith(closing, System.StringComparison.Ordinal) || code.Length < opening.Length + closing.Length)
                return null;
            return code.Substring(opening.Length, code.Length - opening.Length - closing.Length);
        }

        /// <summary>
        /// One shared guard: a plain-words comment saying when it runs (and its bundle, when every block in it is in the
        /// same one), then each block's code under a comment naming the block (its label) and what it does. Timed blocks:
        /// the window guard, then one end guard with the blocks that do something when their window is over.
        /// </summary>
        private string SharedGuardCode(List<ActionBlock> blocks)
        {
            TimelineRepeat.Schedule schedule = blocks[0].TimelineSchedule;
            string elapsed = WeaponCompiler.ElapsedTimeVariable;
            TimelineBundle bundle = _graph.BundleOf(blocks[0]);
            string bundleText = bundle != null && blocks.All(block => _graph.BundleOf(block) == bundle) ? $" (bundle \"{bundle.Name}\")" : string.Empty;

            StringBuilder builder = new StringBuilder();
            builder.AppendLine($"{Indent3}// {DescribeSchedule(schedule)}{bundleText}: these {blocks.Count} blocks run together, in this order");
            builder.AppendLine($"{Indent3}if ({schedule.Condition(elapsed)})");
            builder.AppendLine($"{Indent3}{{");
            for (int i = 0; i < blocks.Count; i++)
            {
                if (i > 0)
                    builder.AppendLine();
                builder.AppendLine($"{Indent3}\t// {i + 1}. {BlockComment(blocks[i])}");
                string body = blocks[i] is TimedActionBlock timed ? TimedBody(timed) : GeneratedCodeFormat.Indent(InstantBody((InstantActionBlock)blocks[i]));
                builder.Append(body);
            }
            builder.AppendLine($"{Indent3}}}");

            List<TimedActionBlock> withEnd = blocks.OfType<TimedActionBlock>().Where(timed => timed.HasCycleEnd).ToList();
            if (withEnd.Count > 0)
            {
                builder.AppendLine($"{Indent3}// The tick after that window (tick {(schedule.Start + schedule.Window + 1).ToString(CultureInfo.InvariantCulture)}{(schedule.IsRepeating ? ", and after each repeat" : string.Empty)}): what these blocks do when their time is over");
                builder.AppendLine($"{Indent3}if ({schedule.EndCondition(elapsed)})");
                builder.AppendLine($"{Indent3}{{");
                for (int i = 0; i < withEnd.Count; i++)
                {
                    if (i > 0)
                        builder.AppendLine();
                    builder.AppendLine($"{Indent3}\t// {BlockComment(withEnd[i])}");
                    builder.Append(GeneratedCodeFormat.Indent(CycleEndBody(withEnd[i])));
                }
                builder.AppendLine($"{Indent3}}}");
            }
            return builder.ToString();
        }

        /// <summary>"Fast start (Speed Block): sets the projectile's velocity": the block's label (its block name when it differs), what it does.</summary>
        private string BlockComment(ActionBlock block)
        {
            string name = _graph.DisplayNameOf(block);
            string type = name.StartsWith(block.BlockName, System.StringComparison.Ordinal) ? string.Empty : $" ({block.BlockName})";
            return $"{name}{type}: {Phrase(block.CodeSummary)}";
        }

        /// <summary>A description as a phrase after a colon: no final full stop, a lowercase first letter (unless it starts a name such as "ZOOM").</summary>
        private static string Phrase(string text)
        {
            string phrase = (text ?? string.Empty).Trim().TrimEnd('.');
            return phrase.Length > 1 && char.IsUpper(phrase[0]) && char.IsLower(phrase[1]) ? char.ToLowerInvariant(phrase[0]) + phrase.Substring(1) : phrase;
        }

        /// <summary>
        /// When a guard runs, in plain words: "At 1.50 s (tick 90)" / "From 1.50 s to 2 s (ticks 90 to 120)", then
        /// ", then every 0.25 s until the projectile dies" or ", then every 0.25 s, 3 times in all".
        /// </summary>
        private static string DescribeSchedule(TimelineRepeat.Schedule schedule)
        {
            string text = schedule.Window == 0
                ? $"At {SecondsOf(schedule.Start)} s (tick {Ticks(schedule.Start)})"
                : $"From {SecondsOf(schedule.Start)} s to {SecondsOf(schedule.Start + schedule.Window)} s (ticks {Ticks(schedule.Start)} to {Ticks(schedule.Start + schedule.Window)})";
            if (schedule.IsRepeating)
            {
                text += $", then again every {SecondsOf(schedule.Every)} s";
                text += schedule.Count == TimelineRepeat.Schedule.Forever ? " until the projectile dies" : $", {Ticks(schedule.Count)} times in all";
            }
            return text;
        }

        private static string SecondsOf(int ticks) => (ticks / (float)TickRule.TicksPerSecond).ToString("0.##", CultureInfo.InvariantCulture);

        private static string Ticks(int value) => value.ToString(CultureInfo.InvariantCulture);

        /// <summary>
        /// A timed block's end moment (BehaviorRunner.RunCycleEnd), right after its window code: on the tick after each of
        /// its windows (TimelineRepeat.Schedule.EndCondition), its WindowEndStatements and, when it repeats, its state slots
        /// back to their initial values so the next cycle sets up like the first. Empty when nothing happens there.
        /// </summary>
        private string CycleEndCode(TimedActionBlock timed)
        {
            if (!timed.HasCycleEnd)
                return string.Empty;

            return timed.WindowEndGuard + $"{Indent3}{{\n" + GeneratedCodeFormat.Indent(CycleEndBody(timed)) + $"{Indent3}}}\n";
        }

        /// <summary>The end moment's statements (3-tab indent): WindowEndStatements, then the state reset when it repeats.</summary>
        private string CycleEndBody(TimedActionBlock timed)
        {
            StringBuilder body = new StringBuilder(timed.HasWindowEnd ? timed.WindowEndStatements() : string.Empty);
            if (timed.TimelineSchedule.IsRepeating)
            {
                foreach (State.StateSlot slot in timed.StateSlots)
                {
                    body.Append(_state.ResetAssignment(timed, slot));
                }
            }
            return body.ToString();
        }

        /// <summary>
        /// The OnTileCollide override running the TileImpact event's links in order. Mirrors
        /// BehaviorRunner.OnTileCollide and TriggerLimit.TryTrigger: an action whose link limit is used up is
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
                    builder.Append(EmitNode(link.To, GraphEventType.TileImpact, HookContext.OnTileCollide));
                    continue;
                }

                ActionBlock action = actionNode.Action;
                bool isImpactBlock = action is ImpactActionBlock;
                bool killsProjectile = action is ImpactActionBlock impactAction && impactAction.KillsProjectile;
                string code = action.GenerateStatements(GraphEventType.TileImpact);
                string chain = EmitChildren(actionNode, GraphNode.ThenPin, GraphEventType.TileImpact, HookContext.OnTileCollide);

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
        /// <param name="firstStatements">Statements written first (3-tab indent, e.g. the splash area in OnHitNPC); the
        /// hook is then written even without links.</param>
        public string GenerateEventMethod(string signature, GraphEventType eventType, string firstStatements = null)
        {
            // OnKill reads the age from its parameter (Projectile.Kill zeroes Projectile.timeLeft first): automated values too.
            using GeneratedAutomation.AgeScope age = GeneratedAutomation.InHook(
                eventType == GraphEventType.Death ? GeneratedCodeConstants.ElapsedTicksInOnKill : GeneratedCodeConstants.ElapsedTicksInAnyHook);
            List<GraphLink> links = _graph.LinksFrom(_graph.Event(eventType), GraphNode.ThenPin).ToList();
            if (links.Count == 0 && string.IsNullOrEmpty(firstStatements))
                return string.Empty;

            StringBuilder builder = new StringBuilder();
            builder.AppendLine();
            builder.AppendLine($"\t\t{signature}");
            builder.AppendLine("\t\t{");
            if (!string.IsNullOrEmpty(firstStatements))
            {
                builder.Append(firstStatements);
                if (links.Count > 0)
                    builder.AppendLine();
            }
            for (int i = 0; i < links.Count; i++)
            {
                if (i > 0)
                    builder.AppendLine();
                builder.AppendLine($"{Indent3}// {NodeName(links[i].To)}");
                builder.Append(EmitNode(links[i].To, eventType, HookContext.OtherHook));
            }
            // OnHitNPC runs on the owner's machine only: a motion change made there reaches the others through a sync
            // (InterpreterProjectile.OnHitNPC does the same).
            if (eventType == GraphEventType.HitNPC && MotionPipeline.ChangesMotionOn(_graph, eventType))
            {
                builder.AppendLine();
                builder.AppendLine($"{Indent3}// Multiplayer: OnHitNPC only runs for the owner, so send the changed motion to the others.");
                builder.AppendLine($"{Indent3}{GeneratedCodeConstants.ProjectileNetUpdate} = true;");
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
        private string EmitChildren(GraphNode node, int pin, GraphEventType eventType, HookContext hook)
        {
            if (node == null)
                return string.Empty;

            StringBuilder builder = new StringBuilder();
            foreach (GraphLink link in _graph.LinksFrom(node, pin))
            {
                builder.Append(EmitNode(link.To, eventType, hook));
            }
            return builder.ToString();
        }

        /// <summary>
        /// One reached node, like BehaviorRunner.RunNode: an action's statements then what follows it (inside
        /// OnTileCollide an impact block also sets impactBlockRan / killProjectile); a delay sets its timer; a repeat
        /// sets its timer and count, then what follows it (the first run); a branch becomes if/else.
        /// </summary>
        private string EmitNode(GraphNode node, GraphEventType eventType, HookContext hook)
        {
            StringBuilder builder = new StringBuilder();
            switch (node)
            {
                case ActionNode actionNode:
                    ActionBlock action = actionNode.Action;
                    bool impactBlock = hook == HookContext.OnTileCollide && action is ImpactActionBlock;
                    if (impactBlock)
                        builder.AppendLine($"{Indent3}{ImpactBlockRanVariable} = true;");
                    builder.Append(action.GenerateStatements(eventType));
                    if (hook == HookContext.AI)
                        builder.Append(VelocityClaim(action));
                    if (impactBlock && ((ImpactActionBlock)action).KillsProjectile)
                        builder.AppendLine($"{Indent3}{ImpactKillVariable} = true;");
                    builder.Append(EmitChildren(actionNode, GraphNode.ThenPin, eventType, hook));
                    break;

                case DelayNode delayNode:
                    if (_state.TryGetName(delayNode, DelayNode.FireTickSlot, out string fireTick))
                        builder.AppendLine($"{Indent3}{fireTick} = {FireTickExpression(delayNode.DelayTicks)}; // {Seconds(delayNode.DelaySeconds)} later");
                    break;

                case RepeatNode repeatNode:
                    builder.Append(RepeatStart(repeatNode));
                    builder.Append(EmitChildren(repeatNode, GraphNode.ThenPin, eventType, hook));
                    break;

                case BranchNode branchNode:
                    string whenTrue = EmitChildren(branchNode, BranchNode.TruePin, eventType, hook);
                    string whenFalse = EmitChildren(branchNode, BranchNode.FalsePin, eventType, hook);
                    // OnKill reads the age from its parameter: Projectile.Kill zeroes Projectile.timeLeft before calling it.
                    branchNode.Condition.GeneratedElapsedTicks = eventType == GraphEventType.Death
                        ? GeneratedCodeConstants.ElapsedTicksInOnKill
                        : GeneratedCodeConstants.ElapsedTicksInAnyHook;
                    builder.AppendLine($"{Indent3}if ({branchNode.Condition.GenerateExpression()})");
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

        /// <summary>
        /// Inside AI(), after an instant override (Speed): <c>velocitySet = true;</c>, so the motion pipeline skips the
        /// default forces and the steering this tick (MotionPipeline.ClaimsVelocity; runner: BehaviorRunner.RunAction).
        /// Empty for other actions. Other hooks never write it: the local only exists in AI(), and the previewer resets
        /// its flag at the start of every tick, so a claim made outside AI() has no effect there either.
        /// </summary>
        private static string VelocityClaim(ActionBlock action) =>
            MotionPipeline.ClaimsVelocity(action)
                ? $"{Indent3}{MotionPipelineCodeGenerator.VelocitySetVariable} = true; // {action.BlockName} has the last word on the velocity this tick\n"
                : string.Empty;

        private static string NodeName(GraphNode node) => node switch
        {
            ActionNode actionNode => actionNode.Action.BlockName,
            FlowNode flowNode => flowNode.DisplayName,
            _ => string.Empty,
        };

        private static string Seconds(float seconds) => seconds.ToString("0.##", CultureInfo.InvariantCulture) + "s";
    }
}
