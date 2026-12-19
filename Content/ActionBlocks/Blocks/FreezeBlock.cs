using Microsoft.Xna.Framework.Graphics;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Terraria.ID;
using ZensLiveWorkshop.Content.CodeGeneration;
using ZensLiveWorkshop.Content.Behavior;
using ZensLiveWorkshop.Content.Behavior.Motion;

namespace ZensLiveWorkshop.Content.ActionBlocks.Blocks
{
    public class FreezeBlock : TimedActionBlock
    {
        public override string InfoTag => "Is it cold in here?";

        public override string BlockName => "Freeze Block";

        public override string CodeSummary => "holds the projectile still (no movement) while it runs";

        public override BlockGroup Group => BlockGroup.Motion;

        /// <summary>
        /// Holds the projectile still: an override, run in the pipeline's last velocity stage on every tick of its window,
        /// so nothing else moves it then; as an override it also stops the default forces on those ticks.
        /// </summary>
        public override MotionStage MotionStage => MotionStage.Override;

        /// <summary>Runs after the other overrides on its ticks, so nothing moves the frozen projectile again (and its rotation stays frozen on both sides).</summary>
        public override bool HasFinalWord => true;

        public override void SetStaticDefaults()
        {
            base.SetStaticDefaults();
            StartTime = 3f;
            Duration = 1f;
        }

        public override void ExecuteBehavior(IBehaviorProjectile projectile)
        {
            projectile.RotationFollowsMotion = false;

            projectile.Velocity *= 0f;
        }

        // No parameters: the config menu shows "No options".

        public override string ToString()
        {
            StringBuilder builder = new StringBuilder();

            builder.Append(TimelineWindowGuard);
            builder.Append($"\t\t\t{{\n");
            builder.Append($"\t\t\t\t{WeaponCompiler.ProjectileVelocityVariable} = Vector2.Zero;\n");
            builder.Append($"\t\t\t}}\n");

            return builder.ToString();
        }
    }
}
