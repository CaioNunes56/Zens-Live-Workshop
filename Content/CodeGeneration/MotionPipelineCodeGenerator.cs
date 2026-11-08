using System.Collections.Generic;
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
            builder.AppendLine($"{Indent3}bool {ApplyDefaultForcesVariable} = {(_hasVelocityClaims ? "!" + VelocitySetVariable : "true")};");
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

            AppendStage(builder, MotionStage.Steering, "// 2. Steering", skippedWhenClaimed: _hasVelocityClaims);
            AppendStage(builder, MotionStage.Override, "// 3. Overrides: the last word on the velocity", skippedWhenClaimed: false);

            builder.AppendLine($"{Indent3}// 4. Rotation");
            _motion.AppendRotation(builder, ApplyDefaultForcesVariable);
        }

        /// <summary>
        /// Stage 2 or 3 (BehaviorRunner.RunMotionStage): the stage's timed timeline actions, each in its own window
        /// guard, in timeline order. Nothing is written for an empty stage.
        /// </summary>
        private void AppendStage(StringBuilder builder, MotionStage stage, string title, bool skippedWhenClaimed)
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
            }

            if (skippedWhenClaimed)
            {
                builder.AppendLine($"{Indent3}{title} (not on a tick an instant override already set)");
                builder.AppendLine($"{Indent3}if (!{VelocitySetVariable})");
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
