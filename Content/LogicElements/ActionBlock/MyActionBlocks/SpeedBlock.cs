using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using ZensLiveWorkshop.Content.Widgets.PlayerPreview;
using Microsoft.Xna.Framework;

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
    }

}
