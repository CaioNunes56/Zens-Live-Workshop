using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Terraria.ID;
using ZensLiveWorkshop.Content.Widgets.PlayerPreview;

namespace ZensLiveWorkshop.Content.LogicElements.ActionBlock.MyActionBlocks
{
    internal class TransformBlock : ActionBlock
    {

        public override string InfoTag => "Chlorophyte Arrow";
        public override string BlockName => "Transform Block";
        public override void ExecuteBehavior(SimulatorProjectile projectile)
        {
            projectile.ChangeProjectileType(ProjectileID.RocketII);
        }


        public override void SetStaticDefaults()
        {
            base.SetStaticDefaults();

            UseType = BlockUseType.Instant;
            StartTime = 3f;
            Duration = 0.1f;
        }

    }
}
