using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using ZensLiveWorkshop.Content.Widgets.PlayerPreview;

namespace ZensLiveWorkshop.Content.LogicElements.ActionBlock.MyActionBlocks
{
    internal class JumpBlock : ActionBlock
    {

        public override string InfoTag => "INACTIVE";
        public override string BlockName => "Jump Block";
        public override void ExecuteBehavior(SimulatorProjectile projectile)
        {
            projectile.dynamicRotation = false;

            projectile.CurrentVelocity *= 0f;
        }
 

        public override void SetStaticDefaults()
        {
            base.SetStaticDefaults();

            StartTime = 1.5f;
            Duration = 3f;
        }
    }

}
