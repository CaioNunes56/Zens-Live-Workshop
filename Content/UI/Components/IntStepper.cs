using System;
using Terraria.GameContent.UI.Elements;
using Terraria.UI;
using ZensLiveWorkshop.Content.UI.Components.Layout;

namespace ZensLiveWorkshop.Content.UI.Components
{
    /// <summary>
    /// An integer input: label, "-" button, value, "+" button. Clamped to [Min, Max]; raises <see cref="ValueChanged"/>
    /// when the user changes it. See the ui-int-stepper pattern (DRAFT).
    /// </summary>
    internal class IntStepper : UIElement
    {
        private const float ButtonSize = 28f;
        private const float LabelWidth = 80f;
        private const float ValueWidth = 44f;
        private const float Gap = 4f;
        private const float TextScale = 0.9f;

        private readonly UIText _valueText;

        public int Value { get; private set; }

        public int Min { get; private set; }

        public int Max { get; private set; }

        public event Action<int> ValueChanged;

        public IntStepper(string label, int value, int min, int max)
        {
            Min = min;
            Max = Math.Max(min, max);
            Value = Math.Clamp(value, Min, Max);

            this.WithSize(Dim.Px(LabelWidth + ValueWidth + (2f * ButtonSize) + (3f * Gap)), Dim.Px(ButtonSize));

            Row row = new Row(Gap).WithHeight(Dim.Fill());
            row.AutoHeight = false;

            UIText labelText = new UIText(label, TextScale)
                .WithWidth(Dim.Px(LabelWidth))
                .WithVAlign(0.5f);

            LabeledButton minus = new LabeledButton("-", ButtonSize, ButtonSize, TextScale);
            minus.OnLeftClick += (evt, element) => SetValue(Value - 1);

            UIElement valueBox = new UIElement().WithSize(Dim.Px(ValueWidth), Dim.Fill());
            _valueText = new UIText(Value.ToString(), TextScale).WithAlign(0.5f, 0.5f);
            valueBox.Append(_valueText);

            LabeledButton plus = new LabeledButton("+", ButtonSize, ButtonSize, TextScale);
            plus.OnLeftClick += (evt, element) => SetValue(Value + 1);

            row.InsertChild(labelText);
            row.InsertChild(minus);
            row.InsertChild(valueBox);
            row.InsertChild(plus);
            Append(row);
        }

        /// <summary>Sets the value (clamped). Raises ValueChanged only if it actually changed.</summary>
        public void SetValue(int value)
        {
            int clamped = Math.Clamp(value, Min, Max);
            if (clamped == Value)
                return;

            Value = clamped;
            _valueText.SetText(Value.ToString());
            ValueChanged?.Invoke(Value);
        }
    }
}
