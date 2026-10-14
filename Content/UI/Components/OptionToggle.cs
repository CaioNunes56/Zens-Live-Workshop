using System;
using System.Collections.Generic;
using Terraria.UI;
using ZensLiveWorkshop.Content.UI.Components.Layout;

namespace ZensLiveWorkshop.Content.UI.Components
{
    /// <summary>
    /// A row of mutually exclusive text options (radio buttons). Exactly one is selected; clicking another one
    /// selects it and raises <see cref="SelectionChanged"/> with its index.
    /// </summary>
    internal class OptionToggle : UIElement
    {
        private const float OptionGap = 6f;
        private const float OptionTextScale = 0.8f;

        private readonly List<LabeledButton> _options = new List<LabeledButton>();

        public int SelectedIndex { get; private set; }

        public event Action<int> SelectionChanged;

        public OptionToggle(IReadOnlyList<string> options, int selectedIndex, float optionWidth, float height)
        {
            Width.Set(0f, 1f);
            Height.Set(height, 0f);

            Row row = new Row(OptionGap);
            row.AutoHeight = false;
            row.Height.Set(0f, 1f);

            for (int i = 0; i < options.Count; i++)
            {
                int index = i;
                LabeledButton option = new LabeledButton(options[i], optionWidth, height, OptionTextScale);
                option.OnLeftClick += (evt, element) => Select(index);

                _options.Add(option);
                row.InsertChild(option);
            }

            Append(row);

            SelectedIndex = selectedIndex;
            UpdateHighlight();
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
