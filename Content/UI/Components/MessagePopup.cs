using System;
using System.Collections.Generic;
using Terraria.GameContent.UI.Elements;
using ZensLiveWorkshop.Content.UI.Components.Layout;
using ZensLiveWorkshop.Content.UI.CustomStyles;

namespace ZensLiveWorkshop.Content.UI.Components
{
    /// <summary>
    /// A small message box for a ModalPopup / IPopupHost.ShowPopup: a wrapped title, wrapped lines that scroll when they
    /// don't fit (pattern ui-text-fit), and a row of buttons, each sized to its label (LabeledButton.WidthFor). The last
    /// button is what Escape does (<see cref="ICancellable"/>). Used for the project load report, the "couldn't open"
    /// error and the delete confirmation (Plans/ProjectSaveLoad.md).
    /// </summary>
    internal sealed class MessagePopup : ArtBorderPanel, ICancellable
    {
        private const float Padding = 12f;
        private const float TitleTextScale = 0.95f;
        private const float LineTextScale = 0.8f;
        private const float ButtonHeight = 32f;
        private const float ButtonTextScale = 0.9f;
        private const float ButtonGap = 10f;
        private const float SectionGap = 8f;
        /// <summary>A button is never narrower than this, however short its label.</summary>
        private const float MinButtonWidth = 90f;

        private readonly IReadOnlyList<(string Label, Action Clicked)> _buttons;

        /// <param name="width">The popup's width (from what the host has room for).</param>
        /// <param name="height">The popup's height; the lines scroll inside it.</param>
        /// <param name="buttons">Left to right; the last one is also Escape's.</param>
        public MessagePopup(string title, IReadOnlyList<string> lines, StyleDimensionPair size, IReadOnlyList<(string Label, Action Clicked)> buttons)
        {
            _buttons = buttons;
            this.WithSize(size.Width, size.Height).WithPadding(Padding);

            StackPanel layout = new StackPanel().WithSize(Dim.Fill(), Dim.Fill());
            layout.InsertChild(UIFactory.WrappedText(title, TitleTextScale));
            layout.InsertSpace(SectionGap);

            StackPanel body = new StackPanel().WithWidth(Dim.Fill());
            body.EnableScrolling();
            foreach (string line in lines)
            {
                body.InsertChild(UIFactory.WrappedText(line, LineTextScale));
            }
            layout.InsertFillingChild(body);
            layout.InsertSpace(SectionGap);

            float rowWidth = 0f;
            Row row = new Row(ButtonGap) { AutoHeight = false };
            row.Height.Set(ButtonHeight, 0f);
            foreach ((string label, Action clicked) in buttons)
            {
                float buttonWidth = Math.Max(MinButtonWidth, LabeledButton.WidthFor(label, ButtonTextScale));
                LabeledButton button = new LabeledButton(label, buttonWidth, ButtonHeight, ButtonTextScale);
                button.OnLeftClick += (evt, element) => clicked?.Invoke();
                row.InsertChild(button);
                rowWidth += buttonWidth;
            }
            rowWidth += Math.Max(0, buttons.Count - 1) * ButtonGap;
            row.WithWidth(Dim.Px(rowWidth)).WithHAlign(0.5f);
            layout.InsertChild(row);
            Append(layout);
        }

        public void Cancel()
        {
            if (_buttons.Count > 0)
                _buttons[_buttons.Count - 1].Clicked?.Invoke();
        }
    }

    /// <summary>A width and a height, for elements whose size the caller picks (MessagePopup).</summary>
    internal readonly record struct StyleDimensionPair(Terraria.UI.StyleDimension Width, Terraria.UI.StyleDimension Height);
}
