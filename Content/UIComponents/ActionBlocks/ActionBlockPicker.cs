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
        private List<ActionBlockButton> _availableActionBlocks = new()
        {
            new ActionBlockButton(ActionBlockType.Timed),
            new ActionBlockButton(ActionBlockType.Reactive),
            new ActionBlockButton(ActionBlockType.Control)
        };

        
        public event Action<ActionBlockButton> OnBlockPicked;

        public ActionBlockPicker()
        {
            Width.Set(0, 0.5f);
            Height.Set(0, 0.5f);
            HAlign = 0f;
            VAlign = 1f;

            Main.instance.LoadProjectile(Terraria.ID.ProjectileID.WoodenArrowFriendly);


            

            
            for (int i = 0; i < _availableActionBlocks.Count; i++)
            {
                ActionBlockButton actionBlock = _availableActionBlocks[i];

               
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
