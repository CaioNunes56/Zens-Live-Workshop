using Microsoft.Xna.Framework;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using ZensLiveWorkshop.Content.DataControl;
using ZensLiveWorkshop.Content.Widgets.PlayerPreview;

namespace ZensLiveWorkshop.Content.LogicElements.ActionBlock.MyActionBlocks
{
    internal class SpeedBlock : InstantActionBlock
    {

        public override string InfoTag => "ZOOM";
        public override string BlockName => "Speed Block";
        public override void ExecuteBehavior(SimulatorProjectile projectile)
        {

            projectile.CurrentVelocity = new Vector2(8, 0);
        }
 

        public override void SetStaticDefaults()
        {
            base.SetStaticDefaults();
            StartTime = 1.5f;
        }

        public override string ToString()
        {
            StringBuilder builder = new StringBuilder();

            builder.Append($"\t\t\tif ({WeaponCompiler.ELAPSED_TIME_VARIBALE} == {(int)(StartTime * WeaponCompiler.TICKS_PER_SECOND)})\n\t\t\t{{\n");
            builder.Append($"\t\t\t\t{WeaponCompiler.PROJECTILE_VELOCITY_VARIABLE} = new Vector2(8, 0);\n");
            builder.Append($"\t\t\t}}\n");

            return builder.ToString();
        }
    }

}
