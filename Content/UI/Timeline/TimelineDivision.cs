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

namespace ZensLiveWorkshop.Content.UI.Timeline
{
    internal class TimelineDivision : UIElement
    {
        private const float TickWidth = 10f;
        /// <summary>Tick heights as a fraction of the lane's track height (lanes are only <see cref="TimelineLane.LaneHeight"/> px tall).</summary>
        private const float MinorTickHeightFraction = 0.5f;
        private const float MajorTickHeightFraction = 1f;
        /// <summary>The time label sits to the right of the major tick, inside the lane, so it never overlaps the next lane.</summary>
        private const float LabelTextScale = 0.5f;
        private const float LabelGap = 2f;

        private readonly bool _isMajor;
        private readonly UIText _value = null;

        public TimelineDivision()
        {
            Width.Set(TickWidth, 0);
            Height.Set(0f, MinorTickHeightFraction);
        }

        public TimelineDivision(bool isMajor, float value) : this()
        {
            if (isMajor)
            {
                Height.Set(0f, MajorTickHeightFraction);
            }
            _isMajor = isMajor;

            _value = isMajor ? new UIText($"{value.ToString()}s", LabelTextScale) : new("");
            _value.Left.Set(TickWidth + LabelGap, 0f);
            _value.VAlign = 0.5f;
            Append(_value);
        }

        protected override void DrawSelf(SpriteBatch spriteBatch)
        {
            base.DrawSelf(spriteBatch);
            spriteBatch.Draw(TextureAssets.MagicPixel.Value, GetDimensions().ToRectangle(), Color.White);
        }
    }
}
