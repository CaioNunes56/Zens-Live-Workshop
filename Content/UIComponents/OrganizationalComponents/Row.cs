using Microsoft.Xna.Framework.Graphics;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Terraria.UI;

namespace ZensLiveWorkshop.Content.UIComponents.OrganizationalComponents
{
    public class Row : UIElement
    {
        private readonly List<UIElement> _layoutChildren = new List<UIElement>();
        private UIElement arrangementContainer;
        public float Padding { get; set; }

        private float  currentHeight = 0f;

        public Row(float padding)
        {
            Padding = padding;
            arrangementContainer = new UIElement();
            arrangementContainer.Width.Set(0, 1f);
            arrangementContainer.Height.Set(0, 1f);
        }

        public override void OnInitialize()
        {
            Width.Set(0, 1f);
            
            
            base.Append(arrangementContainer);

        }

        public void InsertChild(UIElement element)
        {
            if (element.Height.Pixels > currentHeight)
            {
                currentHeight = element.Height.Pixels;
                Height.Set(currentHeight, 0f);
            }
            _layoutChildren.Add(element);
            //arrangementContainer.Append(element);
            
            //arrangementContainer.Append(element);
            RecalculateLayout();
        }

        public void RecalculateLayout()
        {
            
            arrangementContainer.RemoveAllChildren();

            int totalItems = _layoutChildren.Count;

            for (int i = 0; i < totalItems; i++)
            {
                var element = _layoutChildren[i];


                float percentLeft = (float)(i + 1) / (totalItems + 1);


                element.HAlign = percentLeft;

                arrangementContainer.Append(element);
            }
        }

        [Obsolete("Use InsertChild instead of Append on Row.", true)]
        public new void Append(UIElement element)
        {
            throw new InvalidOperationException("Do not use Append() on a Row. Use InsertChild() instead.");
        }

        protected override void DrawSelf(SpriteBatch spriteBatch)
        {
            //base.DrawSelf(spriteBatch);
            //Microsoft.Xna.Framework.Rectangle rect = GetInnerDimensions().ToRectangle();

            //spriteBatch.Draw(Terraria.GameContent.TextureAssets.MagicPixel.Value, rect, Microsoft.Xna.Framework.Color.Red);

         


        }
    }
}
