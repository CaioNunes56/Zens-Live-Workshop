using System;
using System.Globalization;
using Microsoft.Xna.Framework;
using Terraria.GameContent.UI.Elements;
using Terraria.UI;

namespace ZensLiveWorkshop.Content.UI.Components
{
    /// <summary>
    /// A decimal number you type into: <see cref="NumberField"/>'s twin for values with decimals (NumberField's value is
    /// an int). The label on the left, a <see cref="TextInputBox"/> on the right (so typing claims TextInputFocus and
    /// Escape cancels the typing, not the popup), one line. Digits, '.' and '-' (when <see cref="Min"/> is negative) can
    /// be typed; the border turns red while the typed number is out of range. Enter or a click elsewhere commits: the
    /// number (invariant culture) is clamped to [Min, Max], rounded to <see cref="Decimals"/> and raises
    /// <see cref="ValueChanged"/> if it changed; empty or unreadable text, or Escape, brings the old value back.
    /// <see cref="Enabled"/> false greys it out and takes no mouse (a fixed value). Pattern ui-text-input.md.
    /// </summary>
    internal class DecimalField : UIElement
    {
        public const float DefaultHeight = NumberField.DefaultHeight;
        private const float TextScale = 0.9f;
        private const float DisabledBrightness = 0.45f;
        /// <summary>Characters the box may hold: enough for -9999.999.</summary>
        private const int MaxTextLength = 10;
        private const string WidthSample = "-8888.888";

        private readonly TextInputBox _box;
        private readonly UIText _label;
        private bool _enabled = true;

        public float Value { get; private set; }

        public float Min { get; private set; }

        public float Max { get; private set; }

        /// <summary>Decimals the value is rounded to and shown with.</summary>
        public int Decimals { get; }

        public event Action<float> ValueChanged;

        /// <summary>False: shown dimmed and not editable (the box ignores the mouse).</summary>
        public bool Enabled
        {
            get => _enabled;
            set
            {
                _enabled = value;
                _box.IgnoresMouseInteraction = !value;
                Color color = value ? Color.White : Color.White * DisabledBrightness;
                _label.TextColor = color;
            }
        }

        public DecimalField(string label, float value, float min, float max, int decimals)
        {
            Decimals = Math.Max(0, decimals);
            Min = min;
            Max = Math.Max(min, max);
            Value = Normalize(value);

            this.WithSize(Dim.Fill(), Dim.Px(DefaultHeight));

            _label = new UIText(label, TextScale).WithVAlign(0.5f);
            _box = new TextInputBox(Format(Value), TextScale)
            {
                MaxLength = MaxTextLength,
                AllowedCharacter = IsAllowed,
            };
            _box.WithSize(Dim.Px(_box.WidthToShow(WidthSample)), Dim.Fill()).WithHAlign(1f);
            _box.TypedTextChanged += text => _box.Invalid = text.Length > 0 && (!TryParse(text, out float typed) || typed < Min || typed > Max);
            _box.Committed += OnCommitted;

            Append(_label);
            Append(_box);
            // Last child: drawn over the box while disabled.
            Append(new DisabledOverlay(this));
        }

        /// <summary>Darkens the field while <see cref="Enabled"/> is false (drawn after the label and the box).</summary>
        private sealed class DisabledOverlay : UIElement
        {
            private const float Opacity = 0.5f;
            private readonly DecimalField _field;

            public DisabledOverlay(DecimalField field)
            {
                _field = field;
                this.WithSize(Dim.Fill(), Dim.Fill());
                IgnoresMouseInteraction = true;
            }

            protected override void DrawSelf(Microsoft.Xna.Framework.Graphics.SpriteBatch spriteBatch)
            {
                if (!_field.Enabled)
                    spriteBatch.Draw(Terraria.GameContent.TextureAssets.MagicPixel.Value, _field.GetDimensions().ToRectangle(), Color.Black * Opacity);
            }
        }

        /// <summary>The box's width (sized to show <see cref="WidthSample"/> whole), for the owner's room check.</summary>
        public float BoxWidth => _box.Width.Pixels;

        /// <summary>Shows a value set from outside (normalized); doesn't raise <see cref="ValueChanged"/>.</summary>
        public void SetValue(float value)
        {
            Value = Normalize(value);
            _box.SetText(Format(Value));
        }

        /// <summary>A new range (e.g. a point's neighbours moved); the value is clamped into it.</summary>
        public void SetRange(float min, float max)
        {
            Min = min;
            Max = Math.Max(min, max);
            SetValue(Value);
        }

        private void OnCommitted(string text)
        {
            _box.Invalid = false;
            if (TryParse(text, out float typed))
            {
                float kept = Normalize(typed);
                if (kept != Value)
                {
                    Value = kept;
                    ValueChanged?.Invoke(Value);
                }
            }
            // Shows the kept value: clamped and rounded, or the old one for empty / unreadable text (the owner may set it again).
            _box.SetText(Format(Value));
        }

        private float Normalize(float value)
        {
            if (!float.IsFinite(value))
                return Value;
            float rounded = MathF.Round(Math.Clamp(value, Min, Max), Decimals);
            return rounded == 0f ? 0f : rounded;
        }

        private bool IsAllowed(char c) => char.IsAsciiDigit(c) || (c == '.' && Decimals > 0) || (c == '-' && Min < 0f);

        private static bool TryParse(string text, out float value) =>
            float.TryParse(text, NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out value);

        private string Format(float value) =>
            value.ToString(Decimals == 0 ? "0" : "0." + new string('#', Decimals), CultureInfo.InvariantCulture);
    }
}
