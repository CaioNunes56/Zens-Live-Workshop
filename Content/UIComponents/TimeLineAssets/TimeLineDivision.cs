using Microsoft.Xna.Framework.Graphics;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Terraria.GameContent;
using Terraria.UI;
using Microsoft.Xna.Framework;
using Terraria.GameContent.UI.Elements;



namespace ZensLiveWorkshop.Content.UIComponents.TimeLineAssets
{
    internal class TimeLineDivision : UIElement
    {

        bool _isMajor;
        private UIText _value = null;

        public TimeLineDivision()
        {
            Width.Set(10f, 0);
            Height.Set(20f, 0);
        }
        public TimeLineDivision(bool isMajor, float value) : this() 
        {
            if (isMajor)
            {
                Height.Set(40f, 0);
            }
            _isMajor = isMajor;

            _value = isMajor ? new UIText($"{value.ToString()}s") : new("");
            _value.Top.Set(10f, 1f);
            Append(_value);

        }
        protected override void DrawSelf(SpriteBatch spriteBatch)
        {
           
            base.DrawSelf(spriteBatch);
            spriteBatch.Draw(TextureAssets.MagicPixel.Value, GetDimensions().ToRectangle(), Color.White);

            
        }
    }
}
