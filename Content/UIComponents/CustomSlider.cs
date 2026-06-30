using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Terraria;
using Terraria.UI;

namespace ZensLiveWorkshop.Content.UIComponents
{
    public class CustomSlider : UIElement
    {
        public float Value { get; private set; } 
        public float CalculatedValue
        {
            get => Value / 600;
        }
        public float MinValue { get; set; } 
        public float MaxValue { get; set; } 
        private bool _dragging;

        public CustomSlider(float top, float left, float minValue, float maxValue)
        {
            Width.Set(200f, 0f);
            Height.Set(20, 0f);
            Top.Set(0, top);
            MinValue = minValue;
            MaxValue = maxValue;
        }

        // 1. Handle clicking DOWN on the slider
        public override void LeftMouseDown(UIMouseEvent evt)
        {
            base.LeftMouseDown(evt);
            _dragging = true;
        }

        // 2. Handle releasing the click (Wipes out the Main.mouseLeftRelease bug)
        public override void LeftMouseUp(UIMouseEvent evt)
        {
            base.LeftMouseUp(evt);
            _dragging = false;
        }

        public override void Update(GameTime gameTime)
        {
            base.Update(gameTime);

            if (_dragging)
            {
                Rectangle rect = GetDimensions().ToRectangle();

                
                float mouseX = Main.mouseX - rect.X;

                
                float percentage = mouseX / rect.Width;
                percentage = MathHelper.Clamp(percentage, 0f, 1f);

                
                Value = MinValue + percentage * (MaxValue - MinValue);
            }
        }

        protected override void DrawSelf(SpriteBatch spriteBatch)
        {
            base.DrawSelf(spriteBatch);

            
            Rectangle rect = GetDimensions().ToRectangle();
            spriteBatch.Draw(Terraria.GameContent.TextureAssets.MagicPixel.Value, rect, Color.Gray);

            
            float percent = (Value - MinValue) / (MaxValue - MinValue);
            int knobX = rect.X + (int)(percent * rect.Width) - 5; // 5 is half the knob width
            Rectangle knobRect = new Rectangle(knobX, rect.Y - 2, 10, rect.Height + 4);

            spriteBatch.Draw(Terraria.GameContent.TextureAssets.MagicPixel.Value, knobRect, Color.White);
        }
    }
}
