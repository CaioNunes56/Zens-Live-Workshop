using Microsoft.Xna.Framework.Graphics;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Terraria.ID;
using ZensLiveWorkshop.Content.CodeGeneration;
using ZensLiveWorkshop.Content.Previewer;
using ZensLiveWorkshop.Content.UI.Components.Layout;

namespace ZensLiveWorkshop.Content.ActionBlocks.Blocks
{
    public class FreezeBlock : TimedActionBlock
    {
        public override string InfoTag => "ice ice baby";

        public override string BlockName => "Freeze Block";

        public override void SetStaticDefaults()
        {
            base.SetStaticDefaults();
            StartTime = 3f;
            Duration = 1f;
        }

        public override void ExecuteBehavior(SimulatorProjectile projectile)
        {
            projectile.DynamicRotation = false;

            projectile.CurrentVelocity *= 0f;
        }

        public override void BuildConfigSection(StackPanel section)
        {
            AddNoOptionsText(section);
        }

        public override string ToString()
        {
            StringBuilder builder = new StringBuilder();

            string startTick = ((int)(StartTime * WeaponCompiler.TicksPerSecond)).ToString(CultureInfo.InvariantCulture);
            string endTick = ((int)((StartTime + Duration) * WeaponCompiler.TicksPerSecond)).ToString(CultureInfo.InvariantCulture);
            builder.Append($"\t\t\tif ({WeaponCompiler.ElapsedTimeVariable} >= {startTick} && {WeaponCompiler.ElapsedTimeVariable} <= {endTick})\n\t\t\t{{\n");
            builder.Append($"\t\t\t\t{WeaponCompiler.ProjectileVelocityVariable} = Vector2.Zero;\n");
            builder.Append($"\t\t\t}}\n");

            return builder.ToString();
        }
    }
}
