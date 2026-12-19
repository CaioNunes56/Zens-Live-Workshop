using System;
using Terraria.GameContent.UI.Elements;
using Terraria.UI;

namespace ZensLiveWorkshop.Content.UI.Components
{
    /// <summary>
    /// A line of text you type into: the label on the left, a <see cref="TextInputBox"/> filling the rest of the line.
    /// Enter or a click elsewhere commits (<see cref="ValueChanged"/> if the text changed); Escape brings the old text
    /// back. The owner may correct the committed text and show the kept one with <see cref="SetValue"/>. The standard
    /// control of a <c>TextParameter</c> (ParameterControls). See the ui-text-input pattern.
    /// </summary>
    internal class TextField : UIElement
    {
        public const float DefaultHeight = 28f;

        private const float LabelWidth = 60f;
        private const float TextScale = 0.9f;

        private readonly TextInputBox _box;

        public string Value { get; private set; }

        /// <summary>Raised after a commit changed <see cref="Value"/>.</summary>
        public event Action<string> ValueChanged;

        public TextField(string label, string value, int maxLength, Func<char, bool> allowedCharacter)
        {
            Value = value ?? string.Empty;

            this.WithSize(Dim.Fill(), Dim.Px(DefaultHeight));

            UIText labelText = new UIText(label, TextScale).WithVAlign(0.5f);

            _box = new TextInputBox(Value, TextScale)
            {
                MaxLength = maxLength,
                AllowedCharacter = allowedCharacter,
            }.WithSize(Dim.Fill(-LabelWidth), Dim.Fill()).WithHAlign(1f);
            _box.Committed += OnCommitted;

            Append(labelText);
            Append(_box);
        }

        /// <summary>Shows <paramref name="value"/> (e.g. the owner's normalized text). Doesn't raise ValueChanged.</summary>
        public void SetValue(string value)
        {
            Value = value ?? string.Empty;
            _box.SetText(Value);
        }

        private void OnCommitted(string text)
        {
            string typed = text.Trim();
            if (typed.Length == 0 || typed == Value)
            {
                // Empty or unchanged: the old text back.
                _box.SetText(Value);
                return;
            }

            Value = typed;
            _box.SetText(Value);
            ValueChanged?.Invoke(Value);
        }
    }
}
