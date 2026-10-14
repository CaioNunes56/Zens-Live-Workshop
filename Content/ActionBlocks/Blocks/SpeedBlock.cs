using Microsoft.Xna.Framework;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using ZensLiveWorkshop.Content.CodeGeneration;
using ZensLiveWorkshop.Content.Previewer;
using ZensLiveWorkshop.Content.UI.Components.Layout;

namespace ZensLiveWorkshop.Content.ActionBlocks.Blocks
{
    internal class SpeedBlock : InstantActionBlock
    {
        public override string InfoTag => "ZOOM";

        public override string BlockName => "Speed Block";

        public override void SetStaticDefaults()
        {
            base.SetStaticDefaults();
            StartTime = 1.5f;
        }

        public override void ExecuteBehavior(SimulatorProjectile projectile)
        {
            projectile.CurrentVelocity = new Vector2(8, 0);
        }

        public override void BuildConfigSection(StackPanel section)
        {
            AddNoOptionsText(section);
        }

        public override string ToString()
        {
            StringBuilder builder = new StringBuilder();

            builder.Append($"\t\t\tif ({WeaponCompiler.ElapsedTimeVariable} == {(int)(StartTime * WeaponCompiler.TicksPerSecond)})\n\t\t\t{{\n");
            builder.Append($"\t\t\t\t{WeaponCompiler.ProjectileVelocityVariable} = new Vector2(8, 0);\n");
            builder.Append($"\t\t\t}}\n");

            return builder.ToString();
        }
    }
}
