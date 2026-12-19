using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Graphics;
using System;
using Terraria;
using Terraria.GameContent;
using Terraria.GameContent.UI.Elements;
using Terraria.UI;

namespace ZensLiveWorkshop.Content.UI.Components
{
    /// <summary>
    /// A flat slider such as most of the sliders seen in the previewer.
    /// Layout, top to bottom: a text line with the label on the left and the current value on the right,
    /// then the bar. The element's Height covers both, so it can be stacked without extra spacing.
    /// Width defaults to <see cref="DefaultWidth"/> and can be overridden (e.g. <c>.WithWidth(Dim.Fill())</c>);
    /// the bar and the text line always follow the element's width.
    /// Only a press on the bar (knob included) starts a drag; the text line ignores clicks.
    /// </summary>
    public class LinearSlider : UIElement
    {
        public const float DefaultWidth = 200f;
        /// <summary>Height of the label/value text line above the bar.</summary>
        public const float LabelLineHeight = 22f;
        /// <summary>How far the knob sticks out above and below the bar. Reserved in the layout so it stays inside the element.</summary>
        public const float KnobOverhang = 2f;
        public const float BarHeight = 16f;
        public const float KnobWidth = 10f;
        /// <summary>Total height: text line + knob overhang + bar + knob overhang (22 + 2 + 16 + 2 = 42 px).</summary>
        public const float TotalHeight = LabelLineHeight + KnobOverhang + BarHeight + KnobOverhang;

        /// <summary>Offset of the bar's top edge from the element's top edge.</summary>
        private const float BarTop = LabelLineHeight + KnobOverhang;

        /// <summary>Smallest scale the label is shrunk to before it gets truncated with "...".</summary>
        private const float MinLabelScale = 0.7f;
        /// <summary>Minimum horizontal gap kept between the label and the value text.</summary>
        private const float LabelValueGap = 8f;
        /// <summary>Opacity of the text, bar and knob while <see cref="Enabled"/> is false.</summary>
        private const float DisabledBrightness = 0.4f;

        private readonly UIText _labelText;
        private readonly UIText _valueText;
        private float _value;
        private int _decimals = 3;
        private bool _dragging;
        private bool _enabled = true;

        public float Value
        {
            get => _value;

            set
            {
                _value = value;
                _valueText.SetText(FormatValue(value));
            }
        }

        /// <summary>
        /// How many decimals the value text shows (display only, <see cref="Value"/> is not rounded).
        /// Use 0 for sliders that drive whole numbers such as ticks.
        /// </summary>
        public int Decimals
        {
            get => _decimals;
            set
            {
                _decimals = Math.Max(0, value);
                _valueText.SetText(FormatValue(_value));
                FitLabel();
            }
        }

        public float MinValue { get; set; }

        public float MaxValue { get; set; }

        public string Label { get; private set; }

        /// <summary>When false the slider is greyed out and ignores the mouse (its value can still be set from code).</summary>
        public bool Enabled
        {
            get => _enabled;
            set
            {
                _enabled = value;
                if (!value)
                    _dragging = false;
            }
        }

        /// <summary>Raised while the user drags the slider, with the new value. Not raised when Value is set from code.</summary>
        public event Action<float> ValueChanged;

        /// <param name="top">Top offset as a percent of the parent (ignored inside a StackPanel, which positions its children).</param>
        /// <param name="left">Left offset as a percent of the parent.</param>
        public LinearSlider(float top, float left, float minValue, float maxValue, string label)
        {
            _valueText = new UIText("").WithHAlign(1f);

            this.WithSize(Dim.Px(DefaultWidth), Dim.Px(TotalHeight))
                .WithPosition(Dim.Pct(left), Dim.Pct(top));

            MinValue = minValue;
            MaxValue = maxValue;
            Label = label;
            _labelText = new UIText(Label).WithHAlign(0f);
            Value = minValue;

            // Both texts sit on the text line at Top 0, label left-aligned and value right-aligned.
            Append(_labelText);
            Append(_valueText);
        }

        /// <summary>
        /// Screen rectangle of the bar (without the knob overhang). Mouse-to-value mapping uses its X and Width.
        /// Only valid once the element has been recalculated (see the ui-dimension-timing pattern).
        /// </summary>
        private Rectangle GetBarRectangle()
        {
            CalculatedStyle dims = GetDimensions();
            return new Rectangle((int)dims.X, (int)(dims.Y + BarTop), (int)dims.Width, (int)BarHeight);
        }

        /// <summary>Area that starts a drag: the bar plus the knob overhang above and below it.</summary>
        private Rectangle GetBarHitRectangle()
        {
            Rectangle bar = GetBarRectangle();
            bar.Inflate(0, (int)KnobOverhang);
            return bar;
        }

        public override void LeftMouseDown(UIMouseEvent evt)
        {
            base.LeftMouseDown(evt);

            // A press on the label/value line must not jump the value.
            if (_enabled && GetBarHitRectangle().Contains(Main.mouseX, Main.mouseY))
            {
                _dragging = true;
            }
        }

        public override void LeftMouseUp(UIMouseEvent evt)
        {
            base.LeftMouseUp(evt);
            _dragging = false;
        }

        public override void Update(GameTime gameTime)
        {
            base.Update(gameTime);

            if (!_dragging)
                return;

            // Safety net: if the release happened somewhere LeftMouseUp didn't reach us, stop anyway.
            if (!Main.mouseLeft)
            {
                _dragging = false;
                return;
            }

            Rectangle bar = GetBarRectangle();
            if (bar.Width <= 0)
                return;

            float percentage = (Main.mouseX - bar.X) / (float)bar.Width;
            percentage = MathHelper.Clamp(percentage, 0f, 1f);

            float previousValue = Value;
            Value = MinValue + percentage * (MaxValue - MinValue);

            if (Value != previousValue)
            {
                ValueChanged?.Invoke(Value);
            }
        }

        /// <summary>The element's width is only valid after base.Recalculate, so the label is fitted here.</summary>
        public override void Recalculate()
        {
            base.Recalculate();
            FitLabel();
        }

        private string FormatValue(float value) =>
            Math.Round(value, _decimals).ToString(_decimals == 0 ? "0" : "0." + new string('#', _decimals));

        /// <summary>
        /// Shrinks the label (down to <see cref="MinLabelScale"/>, then truncates it) so it never overlaps the value.
        /// Space is reserved for the widest value the slider can show, not the current one, so the label
        /// doesn't change size while dragging.
        /// </summary>
        private void FitLabel()
        {
            float width = GetDimensions().Width;
            if (width <= 0f)
                return;

            DynamicSpriteFont font = FontAssets.MouseText.Value;
            float availableWidth = width - font.MeasureString(WidestValueText()).X - LabelValueGap;
            float fullLabelWidth = font.MeasureString(Label).X;

            if (fullLabelWidth <= availableWidth)
            {
                _labelText.SetText(Label, 1f, false);
            }
            else if (fullLabelWidth * MinLabelScale <= availableWidth)
            {
                _labelText.SetText(Label, availableWidth / fullLabelWidth, false);
            }
            else
            {
                string truncated = Label;
                while (truncated.Length > 1 && font.MeasureString(truncated + "...").X * MinLabelScale > availableWidth)
                {
                    truncated = truncated.Substring(0, truncated.Length - 1);
                }
                _labelText.SetText(truncated.TrimEnd() + "...", MinLabelScale, false);
            }

            _labelText.Recalculate();
        }

        /// <summary>Widest text the value can take: the integer digits of the biggest bound, all decimals, and a sign if needed.</summary>
        private string WidestValueText()
        {
            int integerDigits = ((long)Math.Max(Math.Abs(MinValue), Math.Abs(MaxValue))).ToString().Length;
            string sign = MinValue < 0f ? "-" : string.Empty;
            string decimals = _decimals > 0 ? "." + new string('8', _decimals) : string.Empty;
            return sign + new string('8', integerDigits) + decimals;
        }

        protected override void DrawSelf(SpriteBatch spriteBatch)
        {
            base.DrawSelf(spriteBatch);

            // Decided once here: dimmed text, bar and knob while disabled.
            float brightness = _enabled ? 1f : DisabledBrightness;
            _labelText.TextColor = Color.White * brightness;
            _valueText.TextColor = Color.White * brightness;

            Rectangle bar = GetBarRectangle();
            spriteBatch.Draw(Terraria.GameContent.TextureAssets.MagicPixel.Value, bar, Color.Gray * brightness);

            float range = MaxValue - MinValue;
            float percent = range != 0f ? MathHelper.Clamp((Value - MinValue) / range, 0f, 1f) : 0f;
            int knobX = bar.X + (int)(percent * bar.Width - KnobWidth / 2f);
            Rectangle knobRect = new Rectangle(knobX, bar.Y - (int)KnobOverhang, (int)KnobWidth, bar.Height + 2 * (int)KnobOverhang);

            spriteBatch.Draw(Terraria.GameContent.TextureAssets.MagicPixel.Value, knobRect, Color.White * brightness);
        }
    }
}
