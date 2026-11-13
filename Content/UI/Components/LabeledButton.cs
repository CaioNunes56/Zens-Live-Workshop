using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria.GameContent.UI.Elements;

namespace ZensLiveWorkshop.Content.UI.Components
{
    /// <summary>
    /// A fixed-size panel with a centred text label, used as a clickable text button (subscribe to OnLeftClick).
    /// <see cref="Selected"/> keeps it highlighted, for toggle/radio use. The label never spills out of the button:
    /// when it is wider than the button it is cut with "..." (<see cref="TextShortener"/>), re-fitted on every
    /// Recalculate. Size the button with <see cref="WidthFor"/> so that only happens as a last resort (pattern
    /// ui-text-fit.md).
    /// </summary>
    internal class LabeledButton : UIPanel
    {
        /// <summary>The button tones, shared by other clickable panels (sprite file rows, selection cards) so the UI reads as one.</summary>
        public static readonly Color IdleBackground = new Color(63, 82, 151) * 0.7f;
        public static readonly Color HoverBackground = new Color(83, 107, 196) * 0.9f;
        public static readonly Color SelectedBackground = new Color(214, 176, 66) * 0.9f;

        /// <summary>Space kept free between the label and each side of the button.</summary>
        public const float TextSidePadding = 8f;

        private readonly UIText _label;
        private readonly float _textScale;
        private string _fullText;
        private string _shownText;

        public bool Selected { get; set; }

        public LabeledButton(string text, float width, float height, float textScale)
        {
            Width.Set(width, 0f);
            Height.Set(height, 0f);
            SetPadding(0f);

            _textScale = textScale;
            _fullText = text ?? string.Empty;
            _shownText = _fullText;

            _label = new UIText(_fullText, textScale);
            _label.HAlign = 0.5f;
            _label.VAlign = 0.5f;
            // The panel itself is the click target, not the text.
            _label.IgnoresMouseInteraction = true;
            Append(_label);
        }

        /// <summary>The width a button needs to show <paramref name="text"/> whole at <paramref name="textScale"/>.</summary>
        public static float WidthFor(string text, float textScale) => TextShortener.Width(text, textScale) + (2f * TextSidePadding);

        /// <summary>Changes the label (e.g. a button whose action depends on where the player is).</summary>
        public void SetText(string text)
        {
            _fullText = text ?? string.Empty;
            FitLabel();
        }

        /// <summary>The label's colour (white by default), e.g. a rarity's colour in the Dropdown.</summary>
        public Color TextColor
        {
            get => _label.TextColor;
            set => _label.TextColor = value;
        }

        public override void Recalculate()
        {
            base.Recalculate();
            FitLabel();
        }

        /// <summary>Shows the whole label when it fits the button's inner width, else the label cut with "...".</summary>
        private void FitLabel()
        {
            float available = GetInnerDimensions().Width - (2f * TextSidePadding);
            // Before the first layout pass the width is 0: show the whole text, the next Recalculate fits it.
            string fitted = available > 0f ? TextShortener.Shorten(_fullText, available, _textScale) : _fullText;
            if (fitted == _shownText)
                return;

            _shownText = fitted;
            _label.SetText(fitted);
            _label.Recalculate();
        }

        protected override void DrawSelf(SpriteBatch spriteBatch)
        {
            BackgroundColor = Selected ? SelectedBackground : IsMouseHovering ? HoverBackground : IdleBackground;
            base.DrawSelf(spriteBatch);
        }
    }
}
