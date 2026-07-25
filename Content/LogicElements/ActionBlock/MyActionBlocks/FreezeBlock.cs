using Microsoft.Xna.Framework.Graphics;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Terraria.ID;
using ZensLiveWorkshop.Content.DataControl;
using ZensLiveWorkshop.Content.Widgets.PlayerPreview;

namespace ZensLiveWorkshop.Content.LogicElements.ActionBlock.MyActionBlocks
{
    public class FreezeBlock : TimedActionBlock
    {
        public override string InfoTag => "ice ice baby";
        public override string BlockName => "Freeze Block";
        public override void ExecuteBehavior(SimulatorProjectile projectile)
        {
            projectile.dynamicRotation = false;

            projectile.CurrentVelocity *= 0f;
        }


        public override void SetStaticDefaults()
        {
            base.SetStaticDefaults();
            StartTime = 3f;
            Duration = 1f;
        }

        public override string ToString()
        {
            StringBuilder builder = new StringBuilder();
            
            builder.Append($"\t\t\tif ({WeaponCompiler.ELAPSED_TIME_VARIBALE} >= {(int)(StartTime * WeaponCompiler.TICKS_PER_SECOND)} && {WeaponCompiler.ELAPSED_TIME_VARIBALE} <= {(int)((StartTime + Duration) * WeaponCompiler.TICKS_PER_SECOND)})\n\t\t\t{{\n");
            builder.Append($"\t\t\t\t{WeaponCompiler.PROJECTILE_VELOCITY_VARIABLE} = Vector2.Zero;\n"); 
            builder.Append($"\t\t\t}}\n");

            return builder.ToString();
        }
    }
}
