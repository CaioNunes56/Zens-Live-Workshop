using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.NetworkInformation;
using System.Text;
using System.Threading.Tasks;
using Terraria.GameContent.UI.Elements;
using Terraria.ModLoader.UI;
using Terraria.UI;
using ZensLiveWorkshop.Content.DataControl;
using ZensLiveWorkshop.Content.LogicElements.ActionBlock;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;


namespace ZensLiveWorkshop.Content.UIComponents.TimeLineAssets
{
    internal class TimeLineBlockSlider : UIElement
    {

        private List<ActionBlock> _activeActionBlocks;
        private UIText labelText;

        private UIText valueText;
        public float Value { get; private set; }

        public float MinValue { get; set; }
        public float MaxValue { get; set; }
        public string Label { get; private set; }



        private bool _dragging;

        public TimeLineBlockSlider(float minValue, float maxValue, string label, List<ActionBlock> activeBlocks)
        {

           
            MinValue = minValue;
            MaxValue = maxValue;
            _activeActionBlocks = activeBlocks;
            Label = label;
            Value = _activeActionBlocks[0].StartTime;
            labelText = new(Label);

            labelText.HAlign = 0.5f;
            Append(labelText);

            valueText = new($"{Value}s");
            valueText.Top.Set(10f, 0);

            Append(valueText);

        }


        public override void LeftMouseDown(UIMouseEvent evt)
        {
            base.LeftMouseDown(evt);
            _dragging = true;
        }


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
                valueText.SetText(Math.Round(Value, 2).ToString());
                _activeActionBlocks[0].StartTime = Value;
            }
        }

        protected override void DrawSelf(SpriteBatch spriteBatch)
        {
            base.DrawSelf(spriteBatch);


            Rectangle rect = GetDimensions().ToRectangle();
            //spriteBatch.Draw(Terraria.GameContent.TextureAssets.MagicPixel.Value, rect, Color.Gray);


            float percent = (Value - MinValue) / (MaxValue - MinValue);
            int knobX = rect.X + (int)(percent * rect.Width) - 5; 
            Rectangle knobRect = new Rectangle(knobX, rect.Y - 2, 10, rect.Height + 4);

            spriteBatch.Draw(Terraria.GameContent.TextureAssets.MagicPixel.Value, knobRect, Color.Red);
        }

    }
}
