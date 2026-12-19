using System.Linq;
using ZensLiveWorkshop.Content.ActionBlocks;
using ZensLiveWorkshop.Content.Behavior.Motion;
using ZensLiveWorkshop.Content.Parameters.Automation;

namespace ZensLiveWorkshop.Content.Behavior
{
    /// <summary>
    /// Runs the behaviour graph on ONE projectile, from the projectile's hooks: the graph walk (events, actions and
    /// their chains, Delay / Branch / Repeat, trigger limits, impact votes) and the per-tick motion pipeline
    /// (<see cref="MotionPipeline"/>). The interpreter shared by every host: the previewer's SimulatorProjectile and
    /// the in-world Projectiles.InterpreterProjectile (a wrapper around a real Projectile, ARCHITECTURE_REVIEW.md section 6). The generated
    /// code writes the same walk as source (CodeGeneration.BehaviorCodeGenerator, MotionPipelineCodeGenerator), so a
    /// change here needs its twin there.
    /// <para>
    /// Reads the projectile only through <see cref="IBehaviorProjectile"/> (what blocks and conditions see, its
    /// per-projectile state included) and <see cref="IMotionBody"/> (the physics of stages 1 and 4), and the graph it was
    /// given: no previewer, UI or WorkshopValues. Keeps the two per-projectile flags the walk needs between hooks
    /// (<c>spawnFlowRan</c>, the tick's velocity claim); everything else lives in the projectile's state slots.
    /// </para>
    /// <para>
    /// The host calls, per projectile (one runner per projectile, created with it):
    /// <list type="bullet">
    /// <item><see cref="OnSpawn"/> once, when it spawns (ModProjectile.OnSpawn).</item>
    /// <item><see cref="AI"/> once per tick (ModProjectile.AI), then moves the projectile and collides it with tiles;
    /// on a collision it sets ImpactOldVelocity and calls <see cref="OnTileCollide"/> (true = the projectile dies).
    /// ElapsedTicks only goes up after that (Projectile.Update: AI, move + OnTileCollide, then timeLeft--).</item>
    /// <item><see cref="OnHitNPC"/> when it hits an NPC (ModProjectile.OnHitNPC; not previewed).</item>
    /// <item><see cref="OnKill"/> once, when it dies for any reason (ModProjectile.OnKill): the host guards the "once".</item>
    /// </list>
    /// See the behavior-runner pattern (DRAFT).
    /// </para>
    /// </summary>
    public sealed class BehaviorRunner
    {
        private readonly BehaviorGraph _graph;
        private readonly IBehaviorProjectile _projectile;
        private readonly IMotionBody _body;
        private readonly IBehaviorRunListener _listener;

        /// <summary>
        /// Whether the flow nodes linked straight from the Spawn event already ran (once, on the first tick). A plain
        /// flag, not a state slot, like the generated <c>spawnFlowRan</c> field (behavior-graph pattern).
        /// </summary>
        private bool _spawnFlowRan;

        /// <summary>
        /// This tick only: an instant action that replaces the default forces (Speed) ran, so the motion pipeline skips
        /// the default forces and the steering (MotionPipeline.ClaimsVelocity; generated: the velocitySet local). Reset at
        /// the start of every AI tick and read once, when the pipeline starts, so a claim made from another hook
        /// (OnTileCollide, OnKill) changes nothing, as in the generated code.
        /// </summary>
        private bool _velocityClaimed;

        /// <param name="graph">The behaviour the projectile runs (the previewer: WorkshopValues.Behavior). Read live on
        /// every call, so edits apply to projectiles in flight.</param>
        /// <param name="projectile">What blocks and conditions act on.</param>
        /// <param name="body">The projectile's physics for motion stages 1 and 4 (often the same object as <paramref name="projectile"/>).</param>
        /// <param name="listener">Told which nodes run (previewer highlighting), or null.</param>
        public BehaviorRunner(BehaviorGraph graph, IBehaviorProjectile projectile, IMotionBody body, IBehaviorRunListener listener = null)
        {
            _graph = graph;
            _projectile = projectile;
            _body = body;
            _listener = listener;
        }

        /// <summary>
        /// The projectile spawned (ModProjectile.OnSpawn). Only reports the Spawn event: what is linked from Spawn runs
        /// from <see cref="AI"/> (flow nodes once on the first tick, timeline actions on their ticks).
        /// </summary>
        public void OnSpawn()
        {
            Report(_graph.Event(GraphEventType.Spawn));
        }

        /// <summary>
        /// One AI tick (ModProjectile.AI), same order as the generated AI(): reset the tick's flags (no velocity claim,
        /// RotationFollowsMotion true), the graph walk (spawn-time flow nodes on the first tick, the delays and repeats due
        /// this tick, the timeline pass), then the motion pipeline's stages. The host then moves the projectile and
        /// collides it with tiles; ElapsedTicks must still be this tick's during the call.
        /// </summary>
        public void AI()
        {
            // Automated parameters read this projectile's age for the whole tick (blocks, conditions, physics).
            using AutomationClock.Scope clock = Clock();

            // A new tick: nothing has claimed the velocity yet, and the rotation follows the motion unless a block (Freeze)
            // says otherwise during this tick.
            _velocityClaimed = false;
            _projectile.RotationFollowsMotion = true;

            if (!_spawnFlowRan)
            {
                _spawnFlowRan = true;
                RunSpawnFlowNodes();
            }
            RunDueWaits();
            RunTimeline();
            RunMotionPipeline();
        }

        /// <summary>
        /// The projectile hit a tile (ModProjectile.OnTileCollide): the TileImpact event's links run in order, each
        /// limited link only while its trigger limit allows (TriggerLimit.TryTrigger). The host sets
        /// <see cref="IBehaviorProjectile.ImpactOldVelocity"/> (OnTileCollide's oldVelocity) first, with
        /// <see cref="IBehaviorProjectile.Velocity"/> already cut by the collision. Same rule as the generated
        /// OnTileCollide, and the same return value: true = the projectile dies (the host kills it). Only impact blocks
        /// (Bounce) can keep it alive: it dies if an action that ran voted to kill (KillsProjectile, or the last trigger
        /// of a link with despawn on), or if no impact block ran (none placed, all used up their triggers, or only other
        /// actions such as a sound), as with tModLoader's default.
        /// </summary>
        public bool OnTileCollide()
        {
            using AutomationClock.Scope clock = Clock();
            EventNode impactEvent = _graph.Event(GraphEventType.TileImpact);
            Report(impactEvent);

            ImpactVotes votes = new ImpactVotes();
            foreach (GraphLink link in _graph.LinksFrom(impactEvent, GraphNode.ThenPin).ToList())
            {
                if (link.Limit != null)
                {
                    int triggerCount = _projectile.GetState(link, TriggerLimit.TriggerCountSlot);
                    if (!link.Limit.TryTrigger(ref triggerCount, out bool despawnNow))
                        continue;
                    _projectile.SetState(link, TriggerLimit.TriggerCountSlot, triggerCount);
                    votes.Kill |= despawnNow;
                }

                RunNode(link.To, votes);
            }

            bool anyImpactBlockRan = votes.KeepAlive;
            return votes.Kill || !anyImpactBlockRan;
        }

        /// <summary>
        /// The projectile hit an NPC (ModProjectile.OnHitNPC, owner's side only; with pierce once per enemy hit): the HitNPC
        /// event's links run in order, as the generated OnHitNPC (no trigger limits on this event yet). The host sets the hit
        /// context first (IBehaviorWorld.HitEnemy / HitDamage: OnHitNPC's target and damageDone) and clears it after. Not
        /// previewed (the menu has no NPCs): only the in-world interpreter calls it.
        /// </summary>
        public void OnHitNPC()
        {
            RunEvent(GraphEventType.HitNPC);
        }

        /// <summary>
        /// The projectile died (ModProjectile.OnKill): the Death event's links run in order, with what follows them. The
        /// host calls it exactly once per projectile (Projectile.Kill does nothing the second time).
        /// </summary>
        public void OnKill()
        {
            RunEvent(GraphEventType.Death);
        }

        /// <summary>An event without trigger limits or votes (HitNPC, Death): reported, then what is linked from it.</summary>
        private void RunEvent(GraphEventType eventType)
        {
            using AutomationClock.Scope clock = Clock();
            EventNode eventNode = _graph.Event(eventType);
            Report(eventNode);
            RunChildren(eventNode, GraphNode.ThenPin, null);
        }

        /// <summary>
        /// The automation clock at this projectile's age (Plans/AutomationTracks.md): while it is set, every automated
        /// parameter a block, condition or IMotionBody reads gives its lane's value at ElapsedTicks / LifetimeTicks, the
        /// value the generated code computes from its age and <c>LifeTime</c>. Set by every hook.
        /// </summary>
        private AutomationClock.Scope Clock() => AutomationClock.At(_projectile.ElapsedTicks, _projectile.LifetimeTicks);

        // ---------------------------------------------------------------- graph walk

        /// <summary>
        /// What an impact's actions decided, as in the generated OnTileCollide: an impact block that ran keeps the
        /// projectile alive (impactBlockRan) unless it kills it; a used-up limit with despawn kills it.
        /// </summary>
        private sealed class ImpactVotes
        {
            public bool KeepAlive;
            public bool Kill;
        }

        /// <summary>Runs what is linked from <paramref name="node"/>'s <paramref name="pin"/>, in order (the generated code nests the same way).</summary>
        private void RunChildren(GraphNode node, int pin, ImpactVotes votes)
        {
            if (node == null)
                return;

            foreach (GraphLink link in _graph.LinksFrom(node, pin).ToList())
            {
                RunNode(link.To, votes);
            }
        }

        /// <summary>
        /// One node reached through a link (generated twin: BehaviorCodeGenerator.EmitNode): an action runs and then what
        /// follows it; a delay starts (or restarts) its wait; a repeat runs what follows it now and starts (or restarts)
        /// its timer and count; a branch continues on its true or false output. <paramref name="votes"/> is set while
        /// handling an impact (impact blocks need it), null otherwise.
        /// </summary>
        private void RunNode(GraphNode node, ImpactVotes votes)
        {
            Report(node);
            switch (node)
            {
                case ActionNode actionNode:
                    ActionBlock action = actionNode.Action;
                    RunAction(action);
                    if (votes != null && action is ImpactActionBlock impactAction)
                    {
                        votes.KeepAlive = true;
                        votes.Kill |= impactAction.KillsProjectile;
                    }
                    RunChildren(actionNode, GraphNode.ThenPin, votes);
                    break;

                case DelayNode delayNode:
                    _projectile.SetState(delayNode, DelayNode.FireTickSlot, TickRule.FireTick(_projectile.ElapsedTicks, delayNode.DelayTicks));
                    break;

                case RepeatNode repeatNode:
                    StartRepeat(repeatNode);
                    RunChildren(repeatNode, GraphNode.ThenPin, votes);
                    break;

                case BranchNode branchNode:
                    // The condition reads the projectile only through IBehaviorProjectile, like its generated expression.
                    RunChildren(branchNode, branchNode.Condition.Evaluate(_projectile) ? BranchNode.TruePin : BranchNode.FalsePin, votes);
                    break;
            }
        }

        /// <summary>
        /// Runs one action's behaviour on the projectile; an instant override (Speed) also claims this tick's velocity.
        /// Every action run goes through here (generated twin: the action's statements + BehaviorCodeGenerator.VelocityClaim).
        /// </summary>
        private void RunAction(ActionBlock action)
        {
            action.ExecuteBehavior(_projectile);
            if (MotionPipeline.ClaimsVelocity(action))
            {
                _velocityClaimed = true;
            }
        }

        /// <summary>The flow nodes (delays, branches, repeats) linked straight from the Spawn event: they run when the projectile spawns.</summary>
        private void RunSpawnFlowNodes()
        {
            EventNode spawnEvent = _graph.Event(GraphEventType.Spawn);
            foreach (GraphLink link in _graph.LinksFrom(spawnEvent, GraphNode.ThenPin).ToList())
            {
                if (link.To is FlowNode)
                {
                    RunNode(link.To, null);
                }
            }
        }

        /// <summary>
        /// Runs what follows every delay and repeat whose fire tick is this tick (<see cref="TickRule.IsDue"/>), in the
        /// graph's run order (BehaviorGraph.LinksInRunOrder, the order of the generated checks, BehaviorCodeGenerator.AppendAIFlow).
        /// Each wait stores the tick it fires on, so a wait started earlier in this tick (by the spawn-time flow, or by a
        /// delay or repeat that fired before it in that order) is never shortened: reached on tick T, it fires on T + N.
        /// </summary>
        private void RunDueWaits()
        {
            foreach (GraphLink link in _graph.LinksInRunOrder())
            {
                switch (link.To)
                {
                    case DelayNode delay:
                        RunDelayIfDue(delay);
                        break;
                    case RepeatNode repeat:
                        RunRepeatIfDue(repeat);
                        break;
                }
            }
        }

        /// <summary>Generated: <c>if (delay0FireTick == elapsedTicks) { ... }</c>.</summary>
        private void RunDelayIfDue(DelayNode delay)
        {
            if (TickRule.IsDue(_projectile.GetState(delay, DelayNode.FireTickSlot), _projectile.ElapsedTicks))
            {
                RunChildren(delay, GraphNode.ThenPin, null);
            }
        }

        /// <summary>
        /// Reaching a repeat (again) restarts it: the caller runs what follows it now, and the next run (and the runs
        /// left, with a count) start over from this tick. Same as the generated statements written where the repeat is
        /// reached (BehaviorCodeGenerator.RepeatStart).
        /// </summary>
        private void StartRepeat(RepeatNode repeat)
        {
            if (!repeat.HasLaterRuns)
                return;

            if (!repeat.UntilDeath)
                _projectile.SetState(repeat, RepeatNode.RunsLeftSlot, repeat.Times - 1);
            _projectile.SetState(repeat, RepeatNode.NextRunTickSlot, TickRule.FireTick(_projectile.ElapsedTicks, repeat.IntervalTicks));
        }

        /// <summary>
        /// A later run of a running repeat, when it is due (BehaviorCodeGenerator.AppendRepeatRun). Generated:
        /// <c>if (repeat0NextRunTick == elapsedTicks) { if (--repeat0RunsLeft &gt; 0) { repeat0NextRunTick = elapsedTicks + N; } ... }</c>
        /// (until death: <c>repeat0NextRunTick = elapsedTicks + N;</c> unconditionally), then what follows it.
        /// </summary>
        private void RunRepeatIfDue(RepeatNode repeat)
        {
            int elapsedTicks = _projectile.ElapsedTicks;
            if (!repeat.HasLaterRuns || !TickRule.IsDue(_projectile.GetState(repeat, RepeatNode.NextRunTickSlot), elapsedTicks))
                return;

            bool runsAgain = repeat.UntilDeath;
            if (!repeat.UntilDeath)
            {
                int runsLeft = _projectile.GetState(repeat, RepeatNode.RunsLeftSlot) - 1;
                _projectile.SetState(repeat, RepeatNode.RunsLeftSlot, runsLeft);
                runsAgain = runsLeft > 0;
            }
            if (runsAgain)
                _projectile.SetState(repeat, RepeatNode.NextRunTickSlot, TickRule.FireTick(elapsedTicks, repeat.IntervalTicks));

            Report(repeat);
            RunChildren(repeat, GraphNode.ThenPin, null);
        }

        /// <summary>
        /// The timeline pass (generated twin: MotionPipelineCodeGenerator.AppendTimelinePass): the timeline (Spawn event)
        /// actions outside the motion stages for this tick, in timeline order, exactly as the generated AI() checks them
        /// against elapsedTicks (MotionPipeline.TimelinePassActions): an instant action runs on its
        /// <see cref="ActionBlock.StartTick"/> (with what is chained after it), a timed one on every tick of its window.
        /// Timed Steering / Override actions run later, in <see cref="RunMotionPipeline"/>. Stateless: the tick alone
        /// decides, so nothing is remembered between ticks.
        /// </summary>
        private void RunTimeline()
        {
            int elapsedTicks = _projectile.ElapsedTicks;
            foreach (ActionBlock block in MotionPipeline.TimelinePassActions(_graph).ToList())
            {
                if (!block.RunsOnTimelineTick(elapsedTicks))
                {
                    // A timed block's end moment (each cycle's, when it repeats), right after its window code (generated:
                    // BehaviorCodeGenerator.TimelineActionCode).
                    if (block is TimedActionBlock timed && timed.HasCycleEnd && timed.IsWindowEndTick(elapsedTicks))
                        RunCycleEnd(timed);
                    continue;
                }

                RunAction(block);
                ActionNode node = _graph.NodeOf(block);
                Report(node);

                // What is chained after an instant action runs once, right after it (same tick).
                if (block is InstantActionBlock)
                    RunChildren(node, GraphNode.ThenPin, null);
            }
        }

        /// <summary>
        /// A timed block's end moment, on the tick after each of its windows (generated twin:
        /// BehaviorCodeGenerator.CycleEndCode): OnWindowEnd, then, for a repeating block, its state slots back to their
        /// initial values (the next cycle sets up like the first: Orbit's angle, Follow Cursor's start speed).
        /// </summary>
        private void RunCycleEnd(TimedActionBlock block)
        {
            if (block.HasWindowEnd)
                block.OnWindowEnd(_projectile);
            if (block.TimelineSchedule.IsRepeating)
            {
                foreach (State.StateSlot slot in block.StateSlots)
                {
                    slot.ResetIn(_projectile, block);
                }
            }
        }

        // ---------------------------------------------------------------- motion pipeline

        /// <summary>
        /// The motion pipeline's stages for this tick, after the graph walk (MotionPipeline; generated twin:
        /// MotionPipelineCodeGenerator.AppendStages): 1. default forces (<see cref="IMotionBody.ApplyDefaultForces"/>),
        /// unless the tick is claimed or a timed action replacing them runs; 2. steering timed actions (not on a claimed
        /// tick); 3. override timed actions; 4. rotation (<see cref="IMotionBody.ApplyRotation"/>). Then the host moves
        /// the projectile and collides it.
        /// </summary>
        private void RunMotionPipeline()
        {
            bool velocityClaimed = _velocityClaimed;
            // The motion hold (Stick): held = no default forces, no steering, zero velocity after the overrides. Its end
            // (and a kill on it) happens here, before the stages, like the generated held block.
            bool held = MotionPipeline.UpdateHold(_projectile);
            // Stuck in an enemy (Stick to enemy): the same, and it follows the enemy after the overrides.
            bool heldOnEnemy = MotionPipeline.UpdateEnemyHold(_projectile, out Microsoft.Xna.Framework.Vector2 heldEnemyCenter);
            bool stillThisTick = held || heldOnEnemy;
            bool applyDefaultForces = MotionPipeline.DefaultForcesApply(_graph, _projectile.ElapsedTicks, velocityClaimed) && !stillThisTick;

            if (applyDefaultForces)
            {
                _body.ApplyDefaultForces(_projectile.GetState(MotionPipeline.DefaultForces, MotionPipeline.GravityOnSlot));
            }

            if (!velocityClaimed && !stillThisTick)
            {
                RunMotionStage(MotionStage.Steering);
            }
            RunMotionStage(MotionStage.Override);

            if (heldOnEnemy)
            {
                MotionPipeline.FollowEnemy(_projectile, heldEnemyCenter);
            }
            if (stillThisTick)
            {
                // Stays where it is (Terraria's move then does nothing) and keeps its angle.
                _projectile.Velocity = Microsoft.Xna.Framework.Vector2.Zero;
                _projectile.RotationFollowsMotion = false;
            }

            _body.ApplyRotation(defaultForcesRan: applyDefaultForces);
        }

        /// <summary>Stage 2 or 3: the stage's timed timeline actions that run this tick, in timeline order (MotionPipelineCodeGenerator.AppendStage).</summary>
        private void RunMotionStage(MotionStage stage)
        {
            foreach (TimedActionBlock block in MotionPipeline.StageActions(_graph, stage).ToList())
            {
                int elapsedTicks = _projectile.ElapsedTicks;
                if (block.RunsOnTimelineTick(elapsedTicks))
                {
                    RunAction(block);
                    Report(_graph.NodeOf(block));
                }
                else if (block.HasCycleEnd && block.IsWindowEndTick(elapsedTicks))
                {
                    // The block's end moment, in its place in the stage (generated: right after its window code).
                    RunCycleEnd(block);
                }
            }
        }

        private void Report(GraphNode node)
        {
            if (node != null)
            {
                _listener?.NodeRan(node);
            }
        }
    }
}
