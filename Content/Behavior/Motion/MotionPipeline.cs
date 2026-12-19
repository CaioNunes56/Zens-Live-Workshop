using Microsoft.Xna.Framework;
using System;
using System.Collections.Generic;
using System.Linq;
using ZensLiveWorkshop.Content.ActionBlocks;
using ZensLiveWorkshop.Content.State;

namespace ZensLiveWorkshop.Content.Behavior.Motion
{
    /// <summary>
    /// The per-tick motion pipeline: which action blocks change the velocity, when, and whether the default forces
    /// (gravity, drag) apply. One set of rules for the runner (BehaviorRunner.RunMotionPipeline, used by the previewer)
    /// and the generated AI() (CodeGeneration.MotionPipelineCodeGenerator), so both run the same stages in the same order:
    /// <list type="number">
    /// <item>Before the stages, in the graph walk of the tick (spawn-time flow, due delays and repeats, the timeline
    /// pass): instant actions and timed actions outside the motion stages run where they are reached. An instant
    /// override that ran there claims the tick (<see cref="ClaimsVelocity"/>).</item>
    /// <item>Default forces (gravity if <see cref="GravityOnSlot"/>, drag; Simple or rigid body), unless the tick is
    /// claimed or a timed block that <see cref="ActionBlock.ReplacesDefaultForces"/> runs this tick
    /// (<see cref="DefaultForcesApply"/>).</item>
    /// <item>Steering: timed <see cref="MotionStage.Steering"/> actions running this tick, in timeline order (skipped on
    /// a claimed tick).</item>
    /// <item>Overrides: timed <see cref="MotionStage.Override"/> actions running this tick, in timeline order: the last word.</item>
    /// <item>Rotation: Simple mode faces the velocity (while RotationFollowsMotion); rigid body turns in the airflow
    /// (inside stage 2's rigid-body step when the default forces ran, here otherwise, unless frozen).</item>
    /// </list>
    /// Then Terraria moves the projectile and collides it with tiles; impact blocks (<see cref="MotionStage.Collision"/>)
    /// run in OnTileCollide. A block's stage applies on exactly the ticks it runs (TickRule): there is no separate
    /// "owns the motion" window. See the motion-pipeline pattern (DRAFT).
    /// <para>Hook point for mirroring by the player's direction (ARCHITECTURE_REVIEW 4.4): one direction multiplier
    /// applied to what the steering and override stages compute, here, rather than in every block. Not built yet.</para>
    /// </summary>
    public static class MotionPipeline
    {
        /// <summary>
        /// Per projectile: whether gravity is on (initially true). The default-forces stage reads it; a block in the
        /// <see cref="MotionStage.DefaultForces"/> stage (GravityBlock) writes it with
        /// <c>projectile.SetState(MotionPipeline.DefaultForces, MotionPipeline.GravityOnSlot, value)</c> in the previewer
        /// and <c>StateAssignment(MotionPipeline.DefaultForces, MotionPipeline.GravityOnSlot, "false")</c> in its
        /// generated code. The generated field (<c>defaultForces0GravityOn</c>) only exists when a connected block is in
        /// that stage. Local: right for a switch run from AI or OnTileCollide (every machine); a switch run from
        /// OnHitNPC (owner only) would need it Synced (state-slots pattern).
        /// </summary>
        public static readonly StateSlot<bool> GravityOnSlot = new("GravityOn", true);

        /// <summary>The state owner of the default-forces stage (key half of <see cref="GravityOnSlot"/>; one per projectile).</summary>
        public static readonly IStateOwner DefaultForces = new DefaultForcesOwner();

        // ---------------------------------------------------------------- motion hold (Plans/NewBlocks.md M5: Stick)

        /// <summary><see cref="HoldUntilTickSlot"/> value for a hold that only ends with the projectile (Stick "until it runs out of time").</summary>
        public const int HoldForever = int.MaxValue;

        /// <summary>
        /// Per projectile: the tick the motion hold ends on (<see cref="TickRule.NotScheduled"/> = not held; reached on tick
        /// T, a hold of N ticks ends on T + N, <see cref="TickRule.FireTick"/>; <see cref="HoldForever"/>). Written by a
        /// block that starts a hold (StickBlock, from OnTileCollide: every machine), read by the pipeline every tick. Local.
        /// </summary>
        public static readonly StateSlot<int> HoldUntilTickSlot = new("UntilTick", TickRule.NotScheduled);

        /// <summary>Per projectile: whether the projectile dies on the tick its hold ends (Stick "Then: disappears"). Local.</summary>
        public static readonly StateSlot<bool> HoldKillsSlot = new("Kills");

        /// <summary>
        /// The state owner of the motion hold (key half of <see cref="HoldUntilTickSlot"/> / <see cref="HoldKillsSlot"/>): a
        /// held projectile gets no default forces and no steering, ends every tick at zero velocity (after the overrides)
        /// and keeps its rotation; when the hold ends it falls again, or dies (<see cref="UpdateHold"/>). The generated
        /// fields (<c>motionHold0UntilTick</c>, <c>motionHold0Kills</c>) only exist when a connected block
        /// <see cref="ActionBlock.StartsMotionHold"/> (<see cref="UsesHold"/>).
        /// </summary>
        public static readonly IStateOwner Hold = new HoldOwner();

        /// <summary>
        /// The hold's rule for this tick, at the start of the stages (generated twin: MotionPipelineCodeGenerator's held
        /// block): not scheduled = not held; before its end tick = held; on (or after) it = the hold ends (slot back to not
        /// scheduled) and the projectile is killed when <see cref="HoldKillsSlot"/>, then the tick runs unheld.
        /// </summary>
        public static bool UpdateHold(IBehaviorProjectile projectile)
        {
            int untilTick = projectile.GetState(Hold, HoldUntilTickSlot);
            if (untilTick == TickRule.NotScheduled)
                return false;
            if (projectile.ElapsedTicks < untilTick)
                return true;

            projectile.SetState(Hold, HoldUntilTickSlot, TickRule.NotScheduled);
            if (projectile.GetState(Hold, HoldKillsSlot))
                projectile.Kill();
            return false;
        }

        /// <summary>Whether a connected action can start a motion hold (the generated code then gets the hold's fields and checks).</summary>
        public static bool UsesHold(BehaviorGraph graph) => ConnectedActions(graph).Any(action => action.StartsMotionHold);

        // ---------------------------------------------------------------- enemy hold (Plans/NewBlocks.md M5 enemy mode: Stick to enemy)

        /// <summary>
        /// Per projectile: the enemy it is stuck in, as its <c>Main.npc</c> index + 1 (0 = none). Synced: the owner decides it
        /// in OnHitNPC (ExampleJavelinProjectile keeps it in ai[] and sets netUpdate), every machine follows that enemy.
        /// </summary>
        public static readonly StateSlot<int> HoldEnemySlot = new("Enemy", 0, StateSync.Synced);

        /// <summary>Per projectile: where it sits relative to the enemy's centre. Synced with the enemy.</summary>
        public static readonly StateSlot<Vector2> HoldOffsetSlot = new("Offset", default, StateSync.Synced);

        /// <summary>
        /// Per projectile: how many ticks it stays stuck. Synced as a length, never as a tick: each machine counts its own
        /// elapsed ticks (they start counting when they receive the projectile), so each starts its own countdown on its
        /// first held tick (<see cref="EnemyHoldUntilTickSlot"/>).
        /// </summary>
        public static readonly StateSlot<int> HoldDurationSlot = new("Duration", 0, StateSync.Synced);

        /// <summary>Per projectile, per machine: the tick this machine releases it (<see cref="TickRule.NotScheduled"/> until its first held tick). Local.</summary>
        public static readonly StateSlot<int> EnemyHoldUntilTickSlot = new("UntilTick", TickRule.NotScheduled);

        /// <summary>
        /// Per projectile: its damage when it got stuck (Stick to enemy zeroes Projectile.damage to stop the contact hits),
        /// so the strikes it still makes on purpose (Splash Burst) keep their strength (<see cref="StrikeDamage"/>). Local:
        /// written in OnHitNPC and read by the splash, both on the owner's machine only.
        /// </summary>
        public static readonly StateSlot<int> HeldDamageSlot = new("Damage", 0);

        /// <summary>
        /// The damage a deliberate strike (Splash Burst) uses: the projectile's damage, or while it is stuck in an enemy
        /// (damage 0) the damage it had when it stuck (<see cref="HeldDamageSlot"/>). Generated twin:
        /// SplashBurstBlock's StrikeDamageCode.
        /// </summary>
        public static int StrikeDamage(IBehaviorProjectile projectile) =>
            projectile.Damage > 0 ? projectile.Damage : projectile.GetState(EnemyHold, HeldDamageSlot);

        /// <summary>
        /// The state owner of the enemy hold (Stick to enemy): while stuck, the projectile follows the enemy (moved onto its
        /// centre + offset after the overrides), gets no default forces or steering and ends every tick at zero velocity;
        /// it dies when the time is up or the enemy is gone (<see cref="UpdateEnemyHold"/>). The generated fields
        /// (<c>motionEnemyHold0Enemy</c>...) only exist when a connected block <see cref="ActionBlock.StartsEnemyHold"/>.
        /// </summary>
        public static readonly IStateOwner EnemyHold = new EnemyHoldOwner();

        /// <summary>
        /// The enemy hold's rule for this tick, at the start of the stages (generated twin: MotionPipelineCodeGenerator's
        /// heldOnEnemy block): stuck in no enemy = not held; on this machine's first held tick its release tick is set
        /// (elapsed + duration); before it and while the enemy is active = held (<paramref name="enemyCenter"/> = the
        /// enemy's centre); otherwise the hold ends (enemy cleared, release tick unscheduled) and the projectile dies.
        /// </summary>
        public static bool UpdateEnemyHold(IBehaviorProjectile projectile, out Vector2 enemyCenter)
        {
            enemyCenter = Vector2.Zero;
            int enemy = projectile.GetState(EnemyHold, HoldEnemySlot) - 1;
            if (enemy < 0)
                return false;

            int untilTick = projectile.GetState(EnemyHold, EnemyHoldUntilTickSlot);
            if (untilTick == TickRule.NotScheduled)
            {
                untilTick = TickRule.FireTick(projectile.ElapsedTicks, projectile.GetState(EnemyHold, HoldDurationSlot));
                projectile.SetState(EnemyHold, EnemyHoldUntilTickSlot, untilTick);
            }

            if (projectile.ElapsedTicks < untilTick && projectile.World.TryGetEnemyCenter(enemy, out enemyCenter))
                return true;

            projectile.SetState(EnemyHold, HoldEnemySlot, 0);
            projectile.SetState(EnemyHold, EnemyHoldUntilTickSlot, TickRule.NotScheduled);
            projectile.Kill();
            return false;
        }

        /// <summary>
        /// A tick held on an enemy, after the overrides: moved onto the enemy's centre + the offset (a teleport, so the
        /// velocity stays zero). Generated: <c>Projectile.position += center + offset - Projectile.Center;</c>.
        /// </summary>
        public static void FollowEnemy(IBehaviorProjectile projectile, Vector2 enemyCenter) =>
            projectile.MoveBy(enemyCenter + projectile.GetState(EnemyHold, HoldOffsetSlot) - projectile.Center);

        /// <summary>Whether a connected action can stick the projectile in an enemy (the generated code then gets the enemy hold).</summary>
        public static bool UsesEnemyHold(BehaviorGraph graph) => ConnectedActions(graph).Any(action => action.StartsEnemyHold);

        /// <summary>
        /// Whether running <paramref name="action"/> in AI() claims the tick's velocity: an instant action that replaces
        /// the default forces (Speed). The tick then gets no default forces and no steering.
        /// </summary>
        public static bool ClaimsVelocity(ActionBlock action) => action is InstantActionBlock && action.ReplacesDefaultForces;

        /// <summary>Whether a timed action runs in a motion stage (Steering, Override) instead of the timeline pass.</summary>
        public static bool RunsInMotionStage(ActionBlock action) =>
            action is TimedActionBlock && (action.MotionStage == MotionStage.Steering || action.MotionStage == MotionStage.Override);

        /// <summary>
        /// The timeline (Spawn) actions the timeline pass runs, in timeline order: instant actions and timed actions
        /// outside the motion stages. The others run in <see cref="StageActions"/>.
        /// </summary>
        public static IEnumerable<ActionBlock> TimelinePassActions(BehaviorGraph graph) =>
            graph.Actions(GraphEventType.Spawn).Where(action => !RunsInMotionStage(action));

        /// <summary>
        /// The timed timeline actions of a motion stage (Steering or Override), in timeline order, except that blocks with
        /// <see cref="ActionBlock.HasFinalWord"/> (Freeze) come after the others (a stable sort: each group keeps its timeline
        /// order). The runner and the generated AI() both run the stage in this order.
        /// </summary>
        public static IEnumerable<TimedActionBlock> StageActions(BehaviorGraph graph, MotionStage stage) =>
            graph.Actions(GraphEventType.Spawn).OfType<TimedActionBlock>()
                .Where(action => RunsInMotionStage(action) && action.MotionStage == stage)
                .OrderBy(action => action.HasFinalWord);

        /// <summary>The timed timeline actions that stop the default forces on the ticks they run, in timeline order.</summary>
        public static IEnumerable<TimedActionBlock> DefaultForcesReplacers(BehaviorGraph graph) =>
            graph.Actions(GraphEventType.Spawn).OfType<TimedActionBlock>().Where(action => action.ReplacesDefaultForces);

        /// <summary>
        /// Stage 1's rule: the default forces apply on <paramref name="elapsedTicks"/> unless the tick's velocity was
        /// claimed (<paramref name="velocityClaimed"/>) or a <see cref="DefaultForcesReplacers"/> action runs on it.
        /// </summary>
        public static bool DefaultForcesApply(BehaviorGraph graph, int elapsedTicks, bool velocityClaimed) =>
            !velocityClaimed && !DefaultForcesReplacers(graph).Any(action => action.RunsOnTimelineTick(elapsedTicks));

        /// <summary>
        /// Stage 4's rule: the rotation follows the motion only while the projectile moves and no block (Freeze) cleared
        /// <see cref="IBehaviorProjectile.RotationFollowsMotion"/> this tick. The generated code tests
        /// <c>Projectile.velocity != Vector2.Zero</c> alone, which is the same rule: Freeze is an override with the last word
        /// on the velocity (<see cref="ActionBlock.HasFinalWord"/>: it runs after every other override, see
        /// <see cref="StageActions"/>), so a frozen projectile always ends its stages at zero velocity.
        /// </summary>
        public static bool RotationFollowsVelocity(IBehaviorProjectile projectile) =>
            projectile.RotationFollowsMotion && projectile.Velocity != Vector2.Zero;

        /// <summary>Whether a connected action can claim a tick's velocity (the generated AI() then declares its velocitySet local).</summary>
        public static bool HasVelocityClaims(BehaviorGraph graph) => ConnectedActions(graph).Any(ClaimsVelocity);

        /// <summary>Whether a connected action changes the default forces (the generated code then gets the <see cref="GravityOnSlot"/> field).</summary>
        public static bool ChangesDefaultForces(BehaviorGraph graph) =>
            ConnectedActions(graph).Any(action => action.MotionStage == MotionStage.DefaultForces);

        /// <summary>
        /// Whether an action reached from <paramref name="eventType"/> changes the motion (a <see cref="MotionStage"/> other
        /// than None: Speed, Gravity...). After the On hit NPC actions, which run on the owner's machine only, the projectile
        /// is then synced: the generated OnHitNPC ends with <c>Projectile.netUpdate = true;</c> and the in-world interpreter
        /// sets it too (blocks that move the projectile, Teleport, set it themselves).
        /// </summary>
        public static bool ChangesMotionOn(BehaviorGraph graph, GraphEventType eventType) =>
            graph.Nodes.OfType<ActionNode>().Any(node => graph.RootEvent(node) == eventType && node.Action.MotionStage != MotionStage.None);

        private static IEnumerable<ActionBlock> ConnectedActions(BehaviorGraph graph) =>
            graph.Nodes.OfType<ActionNode>().Where(node => graph.RootEvent(node) != null).Select(node => node.Action);

        private sealed class EnemyHoldOwner : IStateOwner
        {
            // Order = field and sync order: the three Synced slots, then the Local release tick and held damage.
            private static readonly StateSlot[] Slots = { HoldEnemySlot, HoldOffsetSlot, HoldDurationSlot, EnemyHoldUntilTickSlot, HeldDamageSlot };

            public IReadOnlyList<StateSlot> StateSlots => Slots;
        }

        private sealed class HoldOwner : IStateOwner
        {
            private static readonly StateSlot[] Slots = { HoldUntilTickSlot, HoldKillsSlot };

            public IReadOnlyList<StateSlot> StateSlots => Slots;
        }

        private sealed class DefaultForcesOwner : IStateOwner
        {
            private static readonly StateSlot[] Slots = { GravityOnSlot };

            public IReadOnlyList<StateSlot> StateSlots => Slots;
        }
    }
}
