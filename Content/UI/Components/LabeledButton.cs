using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria.GameContent.UI.Elements;

namespace ZensLiveWorkshop.Content.UI.Components
{
    /// <summary>
    /// A fixed-size panel with a centred text label, used as a clickable text button (subscribe to OnLeftClick).
    /// <see cref="Selected"/> keeps it highlighted, for toggle/radio use.
    /// </summary>
    internal class LabeledButton : UIPanel
    {
        /// <summary>The button tones, shared by other clickable panels (sprite file rows, selection cards) so the UI reads as one.</summary>
        public static readonly Color IdleBackground = new Color(63, 82, 151) * 0.7f;
        public static readonly Color HoverBackground = new Color(83, 107, 196) * 0.9f;
        public static readonly Color SelectedBackground = new Color(214, 176, 66) * 0.9f;

        private readonly UIText _label;

        public bool Selected { get; set; }

        public LabeledButton(string text, float width, float height, float textScale)
        {
            Width.Set(width, 0f);
            Height.Set(height, 0f);
            SetPadding(0f);

            _label = new UIText(text, textScale);
            _label.HAlign = 0.5f;
            _label.VAlign = 0.5f;
            // The panel itself is the click target, not the text.
            _label.IgnoresMouseInteraction = true;
            Append(_label);
        }

        /// <summary>Changes the label (e.g. a button whose action depends on where the player is).</summary>
        public void SetText(string text) => _label.SetText(text);

        /// <summary>The label's colour (white by default), e.g. a rarity's colour in the Dropdown.</summary>
        public Color TextColor
        {
            get => _label.TextColor;
            set => _label.TextColor = value;
        }

        protected override void DrawSelf(SpriteBatch spriteBatch)
        {
            BackgroundColor = Selected ? SelectedBackground : IsMouseHovering ? HoverBackground : IdleBackground;
            base.DrawSelf(spriteBatch);
        }
    }
}
