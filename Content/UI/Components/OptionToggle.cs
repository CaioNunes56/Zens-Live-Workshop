using System;
using System.Collections.Generic;
using Terraria.UI;

namespace ZensLiveWorkshop.Content.UI.Components
{
    /// <summary>
    /// A row of mutually exclusive text options (radio buttons). Exactly one is selected; clicking another one
    /// selects it and raises <see cref="SelectionChanged"/> with its index.
    /// <para>Fits its text (pattern ui-text-fit.md): every option is as wide as the widest label needs, at least
    /// <c>minOptionWidth</c>, and when they don't all fit side by side the options flow onto more lines and the toggle
    /// grows taller. A label wider than the whole toggle is cut with "..." by its <see cref="LabeledButton"/>. The layout
    /// is done in <see cref="Recalculate"/> (the width is only known then); a parent UIList stacks it by the new height,
    /// since it recalculates each item before reading its height.</para>
    /// </summary>
    internal class OptionToggle : UIElement
    {
        private const float OptionGap = 6f;
        private const float OptionTextScale = 0.8f;

        private readonly List<LabeledButton> _options = new List<LabeledButton>();
        private readonly float _optionWidth;
        private readonly float _optionHeight;

        public int SelectedIndex { get; private set; }

        public event Action<int> SelectionChanged;

        /// <param name="minOptionWidth">The narrowest an option may be; options widen to fit their labels.</param>
        /// <param name="height">The height of one line of options.</param>
        public OptionToggle(IReadOnlyList<string> options, int selectedIndex, float minOptionWidth, float height)
        {
            _optionHeight = height;
            _optionWidth = minOptionWidth;
            foreach (string option in options)
            {
                _optionWidth = Math.Max(_optionWidth, LabeledButton.WidthFor(option, OptionTextScale));
            }

            Width.Set(0f, 1f);
            Height.Set(height, 0f);

            for (int i = 0; i < options.Count; i++)
            {
                int index = i;
                LabeledButton option = new LabeledButton(options[i], _optionWidth, height, OptionTextScale);
                option.OnLeftClick += (evt, element) => Select(index);

                _options.Add(option);
                Append(option);
            }

            SelectedIndex = selectedIndex;
            UpdateHighlight();
        }

        public override void Recalculate()
        {
            base.Recalculate();

            float available = GetInnerDimensions().Width;
            if (available <= 0f)
                return;

            float width = Math.Min(_optionWidth, available);
            float left = 0f;
            float top = 0f;
            foreach (LabeledButton option in _options)
            {
                if (left > 0f && left + width > available)
                {
                    left = 0f;
                    top += _optionHeight + OptionGap;
                }
                option.Left.Set(left, 0f);
                option.Top.Set(top, 0f);
                option.Width.Set(width, 0f);
                left += width + OptionGap;
            }

            float height = top + _optionHeight;
            if (Height.Pixels != height)
                Height.Set(height, 0f);
            base.Recalculate();
        }

        public void Select(int index)
        {
            if (index == SelectedIndex || index < 0 || index >= _options.Count)
                return;

            SelectedIndex = index;
            UpdateHighlight();
            SelectionChanged?.Invoke(index);
        }

        private void UpdateHighlight()
        {
            for (int i = 0; i < _options.Count; i++)
            {
                _options[i].Selected = i == SelectedIndex;
            }
        }
    }
}
