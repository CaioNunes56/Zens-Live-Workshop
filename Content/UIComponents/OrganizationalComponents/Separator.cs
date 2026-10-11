using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Terraria.UI;

namespace ZensLiveWorkshop.Content.UIComponents.OrganizationalComponents
{

    /// <summary>
    /// Just a seprator to space out items, currently has a gray line at the center
    /// </summary>
    internal class Separator : UIElement
    {
        public override void OnInitialize()
        {
            Width.Set(0, 1f);
            Height.Set(4, 0f);

        }
        protected override void DrawSelf(SpriteBatch spriteBatch)
        {
            Rectangle separator = GetDimensions().ToRectangle();

            spriteBatch.Draw(Terraria.GameContent.TextureAssets.MagicPixel.Value, separator, Color.DimGray);
        }

        
    }
}
