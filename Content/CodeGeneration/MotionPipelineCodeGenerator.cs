using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using ZensLiveWorkshop.Content.ActionBlocks;
using ZensLiveWorkshop.Content.Behavior;
using ZensLiveWorkshop.Content.Behavior.Motion;

namespace ZensLiveWorkshop.Content.CodeGeneration
{
    /// <summary>
    /// Writes the motion pipeline (Behavior.Motion.MotionPipeline) into the generated AI(), in the same order as the
    /// shared runner's BehaviorRunner.AI / RunMotionPipeline (what the previewer runs): the tick's velocity claim local, the timeline pass (instant
    /// actions and timed actions outside the motion stages), then 1. default forces, 2. steering, 3. overrides,
    /// 4. rotation. Terraria then moves the projectile and runs the tile collision (OnTileCollide) itself.
    /// </summary>
    internal sealed class MotionPipelineCodeGenerator
    {
        /// <summary>
        /// Generated AI() local: an instant override (Speed) ran this tick, so no default forces and no steering
        /// (runner: BehaviorRunner._velocityClaimed). Only declared when a connected action can claim.
        /// </summary>
        public const string VelocitySetVariable = "velocitySet";

        /// <summary>Generated AI() local: stage 1's rule (MotionPipeline.DefaultForcesApply) for this tick.</summary>
        public const string ApplyDefaultForcesVariable = "applyDefaultForces";

        /// <summary>Generated AI() local: the motion hold holds the projectile this tick (runner: MotionPipeline.UpdateHold). Only with a hold.</summary>
        public const string HeldVariable = "held";

        /// <summary>Generated AI() local: stuck in an enemy this tick (runner: MotionPipeline.UpdateEnemyHold). Only with Stick to enemy.</summary>
        public const string HeldOnEnemyVariable = "heldOnEnemy";

        /// <summary>Generated AI() local: the centre of the enemy it is stuck in, this tick.</summary>
        public const string HeldEnemyCenterVariable = "heldEnemyCenter";

        private const string Indent3 = "\t\t\t";

        private readonly BehaviorGraph _graph;
        private readonly BehaviorCodeGenerator _behavior;
        private readonly ProjectileMotionCodeGenerator _motion;
        private readonly bool _hasVelocityClaims;

        public MotionPipelineCodeGenerator(BehaviorGraph graph, BehaviorCodeGenerator behavior, ProjectileMotionCodeGenerator motion)
        {
            _graph = graph;
            _behavior = behavior;
            _motion = motion;
            _hasVelocityClaims = MotionPipeline.HasVelocityClaims(graph);
        }

        /// <summary>Start of the tick, before the graph walk: <c>bool velocitySet = false;</c> when an action can claim the velocity.</summary>
        public void AppendTickStart(StringBuilder builder)
        {
            if (_hasVelocityClaims)
                builder.AppendLine($"{Indent3}bool {VelocitySetVariable} = false;");
        }

        /// <summary>
        /// The timeline pass (BehaviorRunner.RunTimeline): each timeline action outside the motion stages at its
        /// time, with what is chained after an instant action inside the same guard.
        /// </summary>
        public void AppendTimelinePass(StringBuilder builder)
        {
            foreach (ActionBlock block in MotionPipeline.TimelinePassActions(_graph))
            {
                builder.AppendLine(_behavior.TimelineActionCode(block));
            }
        }

        /// <summary>The four stages, after the timeline pass (BehaviorRunner.RunMotionPipeline).</summary>
        public void AppendStages(StringBuilder builder)
        {
            builder.AppendLine($"{Indent3}// Motion, in the previewer's stages (MotionPipeline): 1. default forces, 2. steering, 3. overrides,");
            builder.AppendLine($"{Indent3}// 4. rotation. Terraria then moves the projectile and runs the tile collision (OnTileCollide).");
            string holdUntil = _behavior.HoldUntilTickField;
            if (holdUntil != null)
            {
                // MotionPipeline.UpdateHold: held until the end tick; on it the hold ends (and may kill the projectile).
                string notScheduled = TickRule.NotScheduled.ToString(CultureInfo.InvariantCulture);
                builder.AppendLine($"{Indent3}// Motion hold (Stick): no gravity, drag, steering or movement until its end tick");
                builder.AppendLine($"{Indent3}bool {HeldVariable} = false;");
                builder.AppendLine($"{Indent3}if ({holdUntil} != {notScheduled})");
                builder.AppendLine($"{Indent3}{{");
                builder.AppendLine($"{Indent3}\tif ({WeaponCompiler.ElapsedTimeVariable} < {holdUntil})");
                builder.AppendLine($"{Indent3}\t{{");
                builder.AppendLine($"{Indent3}\t\t{HeldVariable} = true;");
                builder.AppendLine($"{Indent3}\t}}");
                builder.AppendLine($"{Indent3}\telse");
                builder.AppendLine($"{Indent3}\t{{");
                builder.AppendLine($"{Indent3}\t\t{holdUntil} = {notScheduled};");
                builder.AppendLine($"{Indent3}\t\tif ({_behavior.HoldKillsField})");
                builder.AppendLine($"{Indent3}\t\t{{");
                builder.AppendLine($"{Indent3}\t\t\t{GeneratedCodeConstants.ProjectileKillCall};");
                builder.AppendLine($"{Indent3}\t\t}}");
                builder.AppendLine($"{Indent3}\t}}");
                builder.AppendLine($"{Indent3}}}");
            }
            string enemy = _behavior.SharedStateField(MotionPipeline.EnemyHold, MotionPipeline.HoldEnemySlot);
            if (enemy != null)
                AppendEnemyHold(builder, enemy);

            // The locals that stop the motion this tick (runner: held, heldOnEnemy).
            List<string> stillVariables = new List<string>();
            if (holdUntil != null)
                stillVariables.Add(HeldVariable);
            if (enemy != null)
                stillVariables.Add(HeldOnEnemyVariable);

            List<string> notClaimedOrStill = new List<string>();
            if (_hasVelocityClaims)
                notClaimedOrStill.Add("!" + VelocitySetVariable);
            notClaimedOrStill.AddRange(stillVariables.Select(variable => "!" + variable));
            string applyStart = notClaimedOrStill.Count > 0 ? string.Join(" && ", notClaimedOrStill) : "true";
            builder.AppendLine($"{Indent3}bool {ApplyDefaultForcesVariable} = {applyStart};");
            foreach (TimedActionBlock replacer in MotionPipeline.DefaultForcesReplacers(_graph))
            {
                builder.AppendLine($"{Indent3}if ({replacer.TimelineWindowCondition}) // {replacer.BlockName}: no gravity or drag while it runs");
                builder.AppendLine($"{Indent3}{{");
                builder.AppendLine($"{Indent3}\t{ApplyDefaultForcesVariable} = false;");
                builder.AppendLine($"{Indent3}}}");
            }
            builder.AppendLine();

            builder.AppendLine($"{Indent3}// 1. Default forces");
            _motion.AppendDefaultForces(builder, ApplyDefaultForcesVariable);
            builder.AppendLine();

            string steeringGuard = notClaimedOrStill.Count > 0 ? string.Join(" && ", notClaimedOrStill) : null;
            AppendStage(builder, MotionStage.Steering, "// 2. Steering", steeringGuard, stillVariables.Count > 0);
            AppendStage(builder, MotionStage.Override, "// 3. Overrides: the last word on the velocity", null, false);

            if (enemy != null)
            {
                // MotionPipeline.FollowEnemy: onto the enemy's centre + the offset (a teleport, same float order as MoveBy).
                builder.AppendLine($"{Indent3}// Stuck in an enemy: ride along with it");
                builder.AppendLine($"{Indent3}if ({HeldOnEnemyVariable})");
                builder.AppendLine($"{Indent3}{{");
                builder.AppendLine($"{Indent3}\t{GeneratedCodeConstants.ProjectilePosition} += {HeldEnemyCenterVariable} + {_behavior.SharedStateField(MotionPipeline.EnemyHold, MotionPipeline.HoldOffsetSlot)} - {GeneratedCodeConstants.ProjectileCenter};");
                builder.AppendLine($"{Indent3}}}");
            }
            if (stillVariables.Count > 0)
            {
                builder.AppendLine($"{Indent3}// Held: stays where it is and keeps its angle");
                builder.AppendLine($"{Indent3}if ({string.Join(" || ", stillVariables)})");
                builder.AppendLine($"{Indent3}{{");
                builder.AppendLine($"{Indent3}\t{WeaponCompiler.ProjectileVelocityVariable} = Vector2.Zero;");
                builder.AppendLine($"{Indent3}}}");
                builder.AppendLine();
            }

            builder.AppendLine($"{Indent3}// 4. Rotation");
            _motion.AppendRotation(builder, ApplyDefaultForcesVariable);
        }

        /// <summary>
        /// MotionPipeline.UpdateEnemyHold in generated code: stuck in an enemy (index + 1 in <paramref name="enemyField"/>),
        /// this machine starts its own countdown on its first held tick, and the projectile dies when the time is up or the
        /// enemy is gone.
        /// </summary>
        private void AppendEnemyHold(StringBuilder builder, string enemyField)
        {
            string notScheduled = TickRule.NotScheduled.ToString(CultureInfo.InvariantCulture);
            string untilTick = _behavior.SharedStateField(MotionPipeline.EnemyHold, MotionPipeline.EnemyHoldUntilTickSlot);
            string duration = _behavior.SharedStateField(MotionPipeline.EnemyHold, MotionPipeline.HoldDurationSlot);
            string elapsed = WeaponCompiler.ElapsedTimeVariable;
            const string Indent4 = "\t\t\t\t";
            const string Indent5 = "\t\t\t\t\t";
            builder.AppendLine($"{Indent3}// Stuck in an enemy (Stick to enemy): no gravity, drag or steering; it rides along until its time is up or the enemy is gone");
            builder.AppendLine($"{Indent3}bool {HeldOnEnemyVariable} = false;");
            builder.AppendLine($"{Indent3}Vector2 {HeldEnemyCenterVariable} = Vector2.Zero;");
            builder.AppendLine($"{Indent3}if ({enemyField} != 0)");
            builder.AppendLine($"{Indent3}{{");
            builder.AppendLine($"{Indent4}if ({untilTick} == {notScheduled})");
            builder.AppendLine($"{Indent4}{{");
            builder.AppendLine($"{Indent5}{untilTick} = {elapsed} + {duration}; // each machine counts from its own first stuck tick");
            builder.AppendLine($"{Indent4}}}");
            builder.AppendLine($"{Indent4}NPC heldNpc = Main.npc[{enemyField} - 1];");
            builder.AppendLine($"{Indent4}if ({elapsed} < {untilTick} && heldNpc.active)");
            builder.AppendLine($"{Indent4}{{");
            builder.AppendLine($"{Indent5}{HeldOnEnemyVariable} = true;");
            builder.AppendLine($"{Indent5}{HeldEnemyCenterVariable} = heldNpc.Center;");
            builder.AppendLine($"{Indent4}}}");
            builder.AppendLine($"{Indent4}else");
            builder.AppendLine($"{Indent4}{{");
            builder.Append(GeneratedCodeFormat.Indent(GeneratedCodeFormat.Indent(_behavior.SharedStateAssignment(MotionPipeline.EnemyHold, MotionPipeline.HoldEnemySlot, "0"))));
            builder.AppendLine($"{Indent5}{untilTick} = {notScheduled};");
            builder.AppendLine($"{Indent5}{GeneratedCodeConstants.ProjectileKillCall};");
            builder.AppendLine($"{Indent4}}}");
            builder.AppendLine($"{Indent3}}}");
        }

        /// <summary>
        /// Stage 2 or 3 (BehaviorRunner.RunMotionStage): the stage's timed timeline actions, each in its own window guard,
        /// in timeline order, inside <paramref name="skipCondition"/> when there is one (steering: not on a claimed tick,
        /// not while held). Nothing is written for an empty stage.
        /// </summary>
        private void AppendStage(StringBuilder builder, MotionStage stage, string title, string skipCondition, bool usesHold)
        {
            List<TimedActionBlock> actions = MotionPipeline.StageActions(_graph, stage).ToList();
            if (actions.Count == 0)
                return;

            StringBuilder body = new StringBuilder();
            for (int i = 0; i < actions.Count; i++)
            {
                if (i > 0)
                    body.Append('\n');
                body.Append(_behavior.TimelineActionCode(actions[i]));
                if (actions[i].HasWindowEnd)
                {
                    body.Append(actions[i].WindowEndGuard);
                    body.Append($"{Indent3}{{\n");
                    body.Append(GeneratedCodeFormat.Indent(actions[i].WindowEndStatements()));
                    body.Append($"{Indent3}}}\n");
                }
            }

            if (skipCondition != null)
            {
                string why = !usesHold
                    ? "not on a tick an instant override already set"
                    : _hasVelocityClaims ? "not on a tick an instant override already set, nor while held" : "not while held";
                builder.AppendLine($"{Indent3}{title} ({why})");
                builder.AppendLine($"{Indent3}if ({skipCondition})");
                builder.AppendLine($"{Indent3}{{");
                builder.Append(GeneratedCodeFormat.Indent(body.ToString()));
                builder.AppendLine($"{Indent3}}}");
            }
            else
            {
                builder.AppendLine($"{Indent3}{title}");
                builder.Append(body);
            }
            builder.AppendLine();
        }
    }
}
