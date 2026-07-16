using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using ZensLiveWorkshop.Content.Widgets.PlayerPreview;

namespace ZensLiveWorkshop.Content.LogicElements.ActionBlock.MyActionBlocks
{
    public class FreezeBlock : ActionBlock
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

            UseType = BlockUseType.Timed;
            StartTime = 3f;
            Duration = 1f;
        }
    }
}
