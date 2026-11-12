using System;
using System.Globalization;
using Terraria.GameContent.UI.Elements;
using Terraria.UI;

namespace ZensLiveWorkshop.Content.UI.Components
{
    /// <summary>
    /// A whole-number input you type into: the label on the left, a <see cref="TextInputBox"/> on the right, one line.
    /// Only digits (and '-' when <see cref="Min"/> is negative) can be typed; the border turns red while the typed
    /// number is out of range. Enter or a click elsewhere commits: the number is clamped to [Min, Max] and raises
    /// <see cref="ValueChanged"/> if it changed; empty or unreadable text, or Escape, brings the old value back.
    /// The standard control of an <c>IntParameter</c> declared with <c>Control = IntControl.Field</c>
    /// (ParameterControls). See the ui-text-input pattern (DRAFT).
    /// </summary>
    internal class NumberField : UIElement
    {
        public const float DefaultHeight = 28f;

        /// <summary>Default width of the number box; the label takes the rest of the line.</summary>
        public const float DefaultBoxWidth = 90f;
        private const float TextScale = 0.9f;

        private readonly TextInputBox _box;
        private readonly UIText _label;

        /// <summary>The label's colour (white by default), e.g. the coin colours in CoinPriceField.</summary>
        public Microsoft.Xna.Framework.Color LabelColor
        {
            get => _label.TextColor;
            set => _label.TextColor = value;
        }

        public int Value { get; private set; }

        public int Min { get; }

        public int Max { get; }

        /// <summary>Raised after a commit changed <see cref="Value"/> (not while typing, not from <see cref="SetValue"/> calls that keep it).</summary>
        public event Action<int> ValueChanged;

        /// <param name="boxWidth">Width of the number box (e.g. narrow coin boxes in CoinPriceField).</param>
        public NumberField(string label, int value, int min, int max, float boxWidth = DefaultBoxWidth)
        {
            Min = min;
            Max = Math.Max(min, max);
            Value = Math.Clamp(value, Min, Max);

            this.WithSize(Dim.Fill(), Dim.Px(DefaultHeight));

            _label = new UIText(label, TextScale).WithVAlign(0.5f);

            _box = new TextInputBox(Format(Value), TextScale)
            {
                MaxLength = Math.Max(Format(Min).Length, Format(Max).Length),
                AllowedCharacter = IsAllowed,
            }.WithSize(Dim.Px(boxWidth), Dim.Fill()).WithHAlign(1f);
            _box.TypedTextChanged += text => _box.Invalid = text.Length > 0 && (!TryParse(text, out int typed) || typed < Min || typed > Max);
            _box.Committed += OnCommitted;

            Append(_label);
            Append(_box);
        }

        /// <summary>Sets the value (clamped) and shows it. Raises ValueChanged only if it actually changed.</summary>
        public void SetValue(int value)
        {
            int clamped = Math.Clamp(value, Min, Max);
            if (clamped == Value)
                return;

            Value = clamped;
            _box.SetText(Format(Value));
            ValueChanged?.Invoke(Value);
        }

        private void OnCommitted(string text)
        {
            _box.Invalid = false;
            if (TryParse(text, out int typed))
                SetValue(typed);

            // Shows the kept value: clamped, or the old one for empty / unreadable text.
            _box.SetText(Format(Value));
        }

        private bool IsAllowed(char c) => char.IsAsciiDigit(c) || (c == '-' && Min < 0);

        private static bool TryParse(string text, out int value) =>
            int.TryParse(text, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out value);

        private static string Format(int value) => value.ToString(CultureInfo.InvariantCulture);
    }
}
