using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using System;
using Terraria;
using Terraria.GameContent.UI.Elements;
using Terraria.UI;

namespace ZensLiveWorkshop.Content.UI.Components
{
    /// <summary>
    /// A flat slider such as most of the sliders seen in the previewer
    /// </summary>
    public class LinearSlider : UIElement
    {
        private readonly UIText _labelText;
        private readonly UIText _valueText;
        private float _value;
        private bool _dragging;

        public float Value
        {
            get => _value;

            set
            {
                _valueText.SetText(Math.Round(value, 3).ToString());
                _value = value;
            }
        }

        public float MinValue { get; set; }

        public float MaxValue { get; set; }

        public string Label { get; private set; }

        /// <summary>Raised while the user drags the slider, with the new value. Not raised when Value is set from code.</summary>
        public event Action<float> ValueChanged;

        public LinearSlider(float top, float left, float minValue, float maxValue, string label)
        {
            _valueText = new("");

            Width.Set(200f, 0f);
            Height.Set(20, 0f);
            Top.Set(0, top);
            Left.Set(0, left);
            MinValue = minValue;
            MaxValue = maxValue;
            Label = label;
            _labelText = new(Label);
            Value = minValue;

            _labelText.HAlign = 0.5f;
            Append(_labelText);

            _valueText.Top.Set(10f, 0);

            Append(_valueText);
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

                float previousValue = Value;
                Value = MinValue + percentage * (MaxValue - MinValue);
                _valueText.SetText(Math.Round(Value, 3).ToString());

                if (Value != previousValue)
                {
                    ValueChanged?.Invoke(Value);
                }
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
