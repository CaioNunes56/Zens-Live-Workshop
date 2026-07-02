using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Terraria;
using Terraria.UI;

namespace ZensLiveWorkshop.Content.UIComponents.ActionBlocks
{
    internal class ActionBlockPicker : UIElement
    {
        private List<ActionBlock> _actionBlocks = new();

        
        public event Action<ActionBlock> OnBlockPicked;

        public ActionBlockPicker()
        {
            Width.Set(0, 0.5f);
            Height.Set(0, 0.5f);
            HAlign = 0f;
            VAlign = 1f;

            Main.instance.LoadProjectile(Terraria.ID.ProjectileID.WoodenArrowFriendly);

           
            var initialBlock = new TimedActionBlock(Terraria.GameContent.TextureAssets.Projectile[Terraria.ID.ProjectileID.WoodenArrowFriendly], 5f, 1f);
            _actionBlocks.Add(initialBlock);

            
            for (int i = 0; i < _actionBlocks.Count; i++)
            {
                ActionBlock actionBlock = _actionBlocks[i];

               
                actionBlock.Left.Set(i * 50, 0f);
                actionBlock.Top.Set(0, 0.5f);

                
                actionBlock.OnBlockSelected += (clonedBlock) => {
                    
                    OnBlockPicked?.Invoke(clonedBlock);
                };

                Append(actionBlock);
            }
        }
    }
}
