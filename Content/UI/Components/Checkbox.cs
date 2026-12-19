using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.GameContent;
using Terraria.GameContent.UI.Elements;
using Terraria.UI;

namespace ZensLiveWorkshop.Content.UI.Components
{
    /// <summary>
    /// A square box with a text label on its right. Clicking anywhere on the element (box or label) flips
    /// <see cref="IsChecked"/> and raises <see cref="CheckedChanged"/>. A label longer than the room beside the box is
    /// cut with "..." (pattern ui-text-fit.md): keep labels short, put explanations in a wrapped line under it.
    /// </summary>
    internal class Checkbox : UIElement
    {
        public const float DefaultHeight = 24f;

        private const float LabelGap = 8f;
        private const float LabelTextScale = 0.9f;
        /// <summary>Gap between the box border and the inner "checked" square, as a fraction of the box size.</summary>
        private const float CheckInsetFraction = 0.25f;

        private static readonly Color BoxColor = new Color(63, 82, 151) * 0.9f;
        private static readonly Color BoxHoverColor = new Color(83, 107, 196);
        private static readonly Color CheckColor = new Color(214, 176, 66);

        private readonly UIText _label;
        private readonly string _labelText;
        private string _shownLabel;
        private bool _isChecked;

        public event Action<bool> CheckedChanged;

        public bool IsChecked => _isChecked;

        public Checkbox(string label, bool isChecked = false, float height = DefaultHeight)
        {
            _isChecked = isChecked;

            Width.Set(0f, 1f);
            Height.Set(height, 0f);

            _labelText = label ?? string.Empty;
            _shownLabel = _labelText;
            _label = new UIText(_labelText, LabelTextScale);
            _label.Left.Set(height + LabelGap, 0f);
            _label.VAlign = 0.5f;
            // The whole element is the click target, not the text.
            _label.IgnoresMouseInteraction = true;
            Append(_label);
        }

        public override void Recalculate()
        {
            base.Recalculate();

            float available = GetInnerDimensions().Width - _label.Left.Pixels;
            if (available <= 0f)
                return;

            string fitted = TextShortener.Shorten(_labelText, available, LabelTextScale);
            if (fitted == _shownLabel)
                return;

            _shownLabel = fitted;
            _label.SetText(fitted);
            _label.Recalculate();
        }

        /// <summary>The width a checkbox needs to show <paramref name="label"/> whole: the box, the gap and the label (pattern ui-text-fit.md).</summary>
        public static float WidthFor(string label, float height = DefaultHeight) =>
            height + LabelGap + TextShortener.Width(label, LabelTextScale);

        /// <summary>The width this checkbox needs to show its whole label (<see cref="WidthFor"/>).</summary>
        public float FullWidth => WidthFor(_labelText, Height.Pixels);

        /// <summary>Sets the state from code. Raises <see cref="CheckedChanged"/> only when <paramref name="notify"/> is true and the state changes.</summary>
        public void SetChecked(bool isChecked, bool notify = false)
        {
            if (_isChecked == isChecked)
                return;

            _isChecked = isChecked;
            if (notify)
                CheckedChanged?.Invoke(_isChecked);
        }

        public override void LeftClick(UIMouseEvent evt)
        {
            base.LeftClick(evt);

            SetChecked(!_isChecked, notify: true);
            Terraria.Audio.SoundEngine.PlaySound(Terraria.ID.SoundID.MenuTick);
        }

        protected override void DrawSelf(SpriteBatch spriteBatch)
        {
            CalculatedStyle dimensions = GetDimensions();
            int boxSize = (int)dimensions.Height;
            Rectangle box = new Rectangle((int)dimensions.X, (int)dimensions.Y, boxSize, boxSize);

            Utils.DrawInvBG(spriteBatch, box, IsMouseHovering ? BoxHoverColor : BoxColor);

            if (_isChecked)
            {
                int inset = (int)(boxSize * CheckInsetFraction);
                Rectangle check = box;
                check.Inflate(-inset, -inset);
                spriteBatch.Draw(TextureAssets.MagicPixel.Value, check, CheckColor);
            }
        }
    }
}
