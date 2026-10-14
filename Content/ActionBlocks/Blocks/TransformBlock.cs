using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Terraria.ID;
using ZensLiveWorkshop.Content.Previewer;
using ZensLiveWorkshop.Content.UI.Components.Layout;

namespace ZensLiveWorkshop.Content.ActionBlocks.Blocks
{
    internal class TransformBlock : InstantActionBlock
    {
        public override string InfoTag => "Chlorophyte Arrow";

        public override string BlockName => "Transform Block";

        public override void SetStaticDefaults()
        {
            base.SetStaticDefaults();

            StartTime = 3f;
        }

        public override void ExecuteBehavior(SimulatorProjectile projectile)
        {
            projectile.ChangeProjectileType(ProjectileID.RocketII);
        }

        public override void BuildConfigSection(StackPanel section)
        {
            AddNoOptionsText(section);
        }
    }
}
