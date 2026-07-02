using Microsoft.Xna.Framework.Graphics;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Terraria.GameContent.UI.Elements;
using Terraria.UI;
using ZensLiveWorkshop.Content.DataControl;

namespace ZensLiveWorkshop.Content.UIComponents.ActionBlocks
{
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

        public void AddActionBlock(ActionBlockButton actionBlock)
        {
            _actionBlocks.Add(actionBlock);

            actionBlock.Left.Set(_actionBlocks.Count * 50, 0f);
            actionBlock.VAlign = 0.5f;

            actionBlock.OnBlockSelected += (nestedClone) => {
                
                _actionBlocks.Remove(actionBlock);
                _background.RemoveChild(actionBlock);
            };

            _background.Append(actionBlock);
            //Append(actionBlock);
        }

        public override void OnInitialize()
        {
            base.OnInitialize();

            _background = new UIPanel();
            _background.Width.Set(0, 1f);
            _background.Height.Set(0, 1f);
            WorkshopValues.ACTIVE_ACTION_BLOCKS = _actionBlocks;

            Append(_background);


        }

        protected override void DrawSelf(SpriteBatch spriteBatch)
        {
            base.DrawSelf(spriteBatch);


        }
    }
}
