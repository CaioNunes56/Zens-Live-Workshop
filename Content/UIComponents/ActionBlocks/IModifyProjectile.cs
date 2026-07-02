using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ZensLiveWorkshop.Content.UIComponents.ActionBlocks
{
    internal interface IModifyProjectile
    {

        public void ModifyProjectile(ref float speed, ref float gravity, ref float airDrag, ref float lifetime)
        {
            // Default implementation does nothing
        }
    }
}
