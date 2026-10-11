using Microsoft.Xna.Framework.Graphics;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Terraria.GameContent.UI.Elements;
using Terraria.UI;
using ZensLiveWorkshop.Content.DataControl;
using ZensLiveWorkshop.Content.LogicElements.ActionBlock;

namespace ZensLiveWorkshop.Content.UIComponents.ActionBlocks
{

    /// <summary>
    /// The component that holds all the lanes with the sliders 
    /// </summary>
    internal class ProjectileTimeline : UIElement
    {

        private UIPanel _background;

        public List<ActionBlockButton> _actionBlocks = new();

        public int ActionBlockCount => _actionBlocks.Count;

        public ProjectileTimeline()
        {
            Width.Set(0, 0.5f);
            Height.Set(0, 0.5f);
            
            
            
        }

        public void AddActionBlock(ActionBlock actionBlock)
        {

            ActionBlockButton actionBlockButton = new(actionBlock.Type);
            _actionBlocks.Add(actionBlockButton);

            actionBlockButton.Left.Set(_actionBlocks.Count * 50, 0f);
            actionBlockButton.VAlign = 0.5f;

            actionBlockButton.OnBlockSelected += (nestedClone) => {
                
                _actionBlocks.Remove(actionBlockButton);
                _background.RemoveChild(actionBlockButton);
            };

            _background.Append(actionBlockButton);
        }

        public override void OnInitialize()
        {
            base.OnInitialize();

            _background = new UIPanel();
            _background.Width.Set(0, 1f);
            _background.Height.Set(0, 1f);
            

            Append(_background);


        }
    }
}
