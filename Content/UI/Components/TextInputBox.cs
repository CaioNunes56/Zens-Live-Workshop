using System;
using System.Linq;
using System.Text;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.GameContent;
using Terraria.GameContent.UI.Elements;
using Terraria.Localization;

namespace ZensLiveWorkshop.Content.UI.Components
{
    /// <summary>
    /// A boxed one-line text input: vanilla's <see cref="UISearchBar"/> (the bestiary's search box) inside a panel.
    /// Click it to type; Enter or a click anywhere else commits (<see cref="Committed"/>, with the typed text), Escape
    /// cancels (the committed text comes back). Typed characters go through <see cref="AllowedCharacter"/> and
    /// <see cref="MaxLength"/>. The owner turns the text into its value and calls <see cref="SetText"/> with what it kept.
    /// While typing it claims <see cref="TextInputFocus"/>. See the ui-text-input pattern (DRAFT).
    /// <para>
    /// Facts from tModLoader.dll's IL (2026-11-11): UISearchBar's DrawSelf, while it takes text, sets
    /// PlayerInput.WritingText, calls Main.instance.HandleIME and Main.GetInputText(contents), ends on Main.inputTextEnter
    /// (ToggleTakingText -> OnEndTakingInput), ends and cancels on Main.inputTextEscape (ToggleTakingText ->
    /// OnEndTakingInput, then OnCanceledTakingInput) and then calls SetContents(typed text) -> OnContentsChanged in every
    /// case. Its LeftMouseDown only calls the base, so clicking it does nothing by itself: the owner starts typing
    /// (vanilla's bestiary does the same from its panel's click). So this box only records the end and the cancel in the
    /// events and acts on them in its next Update, after the bar's last SetContents.
    /// </para>
    /// </summary>
    internal class TextInputBox : UIPanel
    {
        public const int DefaultMaxLength = 32;
        /// <summary>Extra pixels on top of the measured width in <see cref="WidthToShow"/> (rounding, the caret).</summary>
        private const float FitMargin = 6f;

        private readonly float _textScale;

        private static readonly Color BoxBackground = new Color(63, 82, 151) * 0.7f;
        private static readonly Color IdleBorder = Color.Black;
        private static readonly Color HoverBorder = new Color(83, 107, 196);
        private static readonly Color TypingBorder = new Color(214, 176, 66);
        private static readonly Color InvalidBorder = new Color(220, 60, 60);

        private readonly UISearchBar _bar;
        /// <summary>The committed text: shown while not typing, brought back by Escape.</summary>
        private string _text;
        /// <summary>What the bar holds while typing (UISearchBar has no public getter for its contents).</summary>
        private string _typedText;
        private bool _endPending;
        private bool _cancelPending;
        private bool _mouseWasDown;

        /// <summary>Raised after Enter or a click elsewhere ended the typing, with the typed text (already filtered).</summary>
        public event Action<string> Committed;

        /// <summary>Raised while typing, after every change of the typed text (e.g. to show it as <see cref="Invalid"/>).</summary>
        public event Action<string> TypedTextChanged;

        /// <summary>The committed text.</summary>
        public string Text => _text;

        /// <summary>Taking keyboard input right now.</summary>
        public bool IsTyping => _bar.IsWritingText;

        /// <summary>Draws a red border, e.g. while the typed number is out of range. The owner sets and clears it.</summary>
        public bool Invalid { get; set; }

        /// <summary>Longest text that can be typed.</summary>
        public int MaxLength { get; init; } = DefaultMaxLength;

        /// <summary>Which characters can be typed; null = any.</summary>
        public Func<char, bool> AllowedCharacter { get; init; }

        public TextInputBox(string text, float textScale)
        {
            SetPadding(0f);
            _textScale = textScale;
            BackgroundColor = BoxBackground;
            BorderColor = IdleBorder;

            _text = text ?? string.Empty;
            _typedText = _text;

            // No hint: an empty box while typing just shows the caret.
            _bar = new UISearchBar(LocalizedText.Empty, textScale).WithSize(Dim.Fill(), Dim.Fill());
            // The panel is the click target (the bar doesn't start typing on its own anyway).
            _bar.IgnoresMouseInteraction = true;
            _bar.OnContentsChanged += OnContentsChanged;
            _bar.OnEndTakingInput += () => _endPending = true;
            _bar.OnCanceledTakingInput += () => _cancelPending = true;
            _bar.SetContents(_text, true);
            Append(_bar);

            OnLeftClick += (evt, element) => StartTyping();
        }

        /// <summary>
        /// The box width that shows <paramref name="sample"/> whole. UISearchBar.SetContents trims the shown text until
        /// its inner UITextBox's MinWidth (the text's width plus that box's left and right padding, UITextPanel.SetText)
        /// fits inside the bar (TrimDisplayIfOverElementDimensions, from the IL), so a box narrower than this cuts
        /// characters off what is displayed. The padding is read from the inner box, not assumed.
        /// </summary>
        public float WidthToShow(string sample)
        {
            UITextBox inner = _bar.Children.OfType<UITextBox>().FirstOrDefault();
            float innerPadding = inner != null ? inner.PaddingLeft + inner.PaddingRight : 0f;
            return FontAssets.MouseText.Value.MeasureString(sample ?? string.Empty).X * _textScale + innerPadding + FitMargin;
        }

        /// <summary>Shows <paramref name="text"/> as the committed text (the owner's kept value). Doesn't raise <see cref="Committed"/>.</summary>
        public void SetText(string text)
        {
            _text = text ?? string.Empty;
            _typedText = _text;
            _bar.SetContents(_text, true);
        }

        private void StartTyping()
        {
            if (_bar.IsWritingText)
                return;

            _typedText = _text;
            _endPending = false;
            _cancelPending = false;
            // Also clears the keys pressed before (Main.clrInput, from the IL).
            _bar.ToggleTakingText();
        }

        private void OnContentsChanged(string contents)
        {
            string filtered = Filter(contents);
            if (filtered != (contents ?? string.Empty))
            {
                // Raises OnContentsChanged again, with the filtered text.
                _bar.SetContents(filtered, true);
                return;
            }

            if (!_bar.IsWritingText && !_endPending)
                return;

            _typedText = filtered;
            TypedTextChanged?.Invoke(filtered);
        }

        private string Filter(string contents)
        {
            if (string.IsNullOrEmpty(contents))
                return string.Empty;

            StringBuilder kept = new StringBuilder(Math.Min(contents.Length, MaxLength));
            foreach (char c in contents)
            {
                if (kept.Length >= MaxLength)
                    break;
                if (AllowedCharacter == null || AllowedCharacter(c))
                    kept.Append(c);
            }
            return kept.ToString();
        }

        public override void Update(GameTime gameTime)
        {
            base.Update(gameTime);

            // A press anywhere else ends the typing like Enter (vanilla's bestiary does this from its state's click).
            bool mouseDown = Main.mouseLeft;
            if (mouseDown && !_mouseWasDown && _bar.IsWritingText && !IsMouseHovering)
                _bar.ToggleTakingText();
            _mouseWasDown = mouseDown;

            if (_cancelPending)
            {
                _cancelPending = false;
                _endPending = false;
                Invalid = false;
                SetText(_text);
            }
            else if (_endPending)
            {
                _endPending = false;
                Committed?.Invoke(_typedText);
            }

            if (_bar.IsWritingText)
                TextInputFocus.Claim(this);
        }

        /// <summary>
        /// UISearchBar.SetContents trims the shown text to the bar's current width (TrimDisplayIfOverElementDimensions,
        /// from the IL), which is zero until the first layout pass: show the text again once the size is known.
        /// </summary>
        public override void Recalculate()
        {
            base.Recalculate();

            if (!_bar.IsWritingText)
                _bar.SetContents(_text, true);
        }

        protected override void DrawSelf(SpriteBatch spriteBatch)
        {
            BorderColor = Invalid ? InvalidBorder
                : _bar.IsWritingText ? TypingBorder
                : IsMouseHovering ? HoverBorder
                : IdleBorder;
            base.DrawSelf(spriteBatch);
        }
    }
}
