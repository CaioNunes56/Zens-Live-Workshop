using Microsoft.Xna.Framework.Graphics;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Terraria.UI;

namespace ZensLiveWorkshop.Content.UIComponents.ActionBlocks
{
    internal class ProjectileTimeline : UIElement
    {

        private List<ActionBlock> _actionBlocks = new();

        public int ActionBlockCount => _actionBlocks.Count;

        public ProjectileTimeline()
        {
            Width.Set(0, 0.5f);
            Height.Set(0, 0.5f);
            Left.Set(0, 0.5f);
        }

        public void AddActionBlock(ActionBlock actionBlock)
        {
            _actionBlocks.Add(actionBlock);

            actionBlock.Left.Set(_actionBlocks.Count * 50, 0f);
            actionBlock.Top.Set(0, 0.6f);

            Append(actionBlock);
        }

        public override void OnInitialize()
        {
            base.OnInitialize();

            
        }

        protected override void DrawSelf(SpriteBatch spriteBatch)
        {
            base.DrawSelf(spriteBatch);


        }
    }
}
