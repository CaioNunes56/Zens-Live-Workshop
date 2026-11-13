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

        /// <summary>The timed timeline actions of a motion stage (Steering or Override), in timeline order.</summary>
        public static IEnumerable<TimedActionBlock> StageActions(BehaviorGraph graph, MotionStage stage) =>
            graph.Actions(GraphEventType.Spawn).OfType<TimedActionBlock>().Where(action => RunsInMotionStage(action) && action.MotionStage == stage);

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
        /// <c>Projectile.velocity != Vector2.Zero</c> alone, which is the same rule: Freeze is an override, the last word
        /// on the velocity, so a frozen projectile always ends its stages at zero velocity.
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
