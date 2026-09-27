using Microsoft.Xna.Framework.Graphics;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Terraria.GameContent.UI.Elements;
using Terraria.UI;

namespace ZensLiveWorkshop.Content.UIComponents.OrganizationalComponents
{
    public enum Orientation { Horizontal, Vertical }


    public class StackPanel : UIElement
    {

        
        private readonly UIList _layoutChildren = new UIList();
        public float Padding { get; set; }

       public StackPanel(float padding)
        {
            _layoutChildren.Width.Set(0, 1f);
            _layoutChildren.Height.Set(0, 1f);
            SetPadding(padding);
            base.Append(_layoutChildren);
        }
        public void InsertChild(UIElement element)
        {
            //UIElement wrapper = new UIElement();
            //wrapper.Width.Set(0, 1f);
            //wrapper.Height.Set(element.Height.Pixels, 0);
            //wrapper.Append(element);
            //_layoutChildren.Add(wrapper);     

            _layoutChildren.Add(element);
        }

        [Obsolete("Use InsertChild instead of Append on StackPanel.", true)]
        public new void Append(UIElement element)
        {
            throw new InvalidOperationException("Do not use Append() on a StackPanel. Use InsertChild() instead.");
        }

        public void insertSpace(float heightPct)
        {
            UIElement space = new UIElement();
            space.Width.Set(0, 1f);
            space.Height.Set(heightPct, 0);
            InsertChild(space);
        }

        protected override void DrawSelf(SpriteBatch spriteBatch)
        {
            //Microsoft.Xna.Framework.Rectangle rect;
            //foreach (var child in _layoutChildren._items)
            //{
            //    rect = child.GetInnerDimensions().ToRectangle();
            //    spriteBatch.Draw(Terraria.GameContent.TextureAssets.MagicPixel.Value, rect, Microsoft.Xna.Framework.Color.White);
            //}

            
        }

       
    }
}
