using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Terraria.GameContent.UI.Elements;
using Terraria.UI;
using ZensLiveWorkshop.Content.UI.Components.Layout;

namespace ZensLiveWorkshop.Content.UI.Components
{
    /// <summary>
    /// One choice out of many, in one line: the label on the left, a button showing the selected option on the right.
    /// Clicking the button opens the list of options under it (<see cref="IPopupHost.ShowPopupAt"/>; above it when there
    /// is no room below); clicking an option selects it and closes the list, a click outside it or Escape (arena) closes it
    /// unchanged. Option texts can have their own colour (the rarity colours), read every frame. The standard control of
    /// an option parameter declared with <c>Presentation = OptionPresentation.Dropdown</c> (ParameterControls), when the
    /// menu has a popup host. See the ui-dropdown pattern (DRAFT).
    /// </summary>
    internal class Dropdown : UIElement
    {
        public const float DefaultHeight = 28f;

        private const float TextScale = 0.9f;
        private const float ButtonTextScale = 0.8f;
        private const string OpenMarker = "  v";

        private readonly IReadOnlyList<string> _options;
        private readonly Func<int, Color?> _optionColor;
        private readonly IPopupHost _popupHost;
        private readonly float _buttonWidth;
        private readonly LabeledButton _button;
        private DropdownList _openList;

        public int SelectedIndex { get; private set; }

        /// <summary>Raised after the user picked another option.</summary>
        public event Action<int> SelectionChanged;

        /// <param name="buttonWidth">Width of the button and of the opened list.</param>
        /// <param name="popupHost">Shows the list over everything else (the workshop window).</param>
        /// <param name="optionColor">Text colour per option index; null (or a null result) = white.</param>
        public Dropdown(string label, IReadOnlyList<string> options, int selectedIndex, float buttonWidth, IPopupHost popupHost, Func<int, Color?> optionColor = null)
        {
            _options = options;
            _optionColor = optionColor;
            _popupHost = popupHost;
            _buttonWidth = buttonWidth;
            SelectedIndex = Math.Clamp(selectedIndex, 0, Math.Max(0, options.Count - 1));

            this.WithSize(Dim.Fill(), Dim.Px(DefaultHeight));

            UIText labelText = new UIText(label, TextScale).WithVAlign(0.5f);

            _button = new LabeledButton(ButtonText(SelectedIndex), buttonWidth, DefaultHeight, ButtonTextScale).WithHAlign(1f);
            _button.OnLeftClick += (evt, element) => Open();

            Append(labelText);
            Append(_button);
        }

        /// <summary>Selects an option (by code or from the list). Raises SelectionChanged only if it changed.</summary>
        public void Select(int index)
        {
            if (index == SelectedIndex || index < 0 || index >= _options.Count)
                return;

            SelectedIndex = index;
            _button.SetText(ButtonText(index));
            SelectionChanged?.Invoke(index);
        }

        private void Open()
        {
            if (_openList != null || _popupHost == null)
                return;

            DropdownList list = new DropdownList(_options, SelectedIndex, _buttonWidth, _optionColor);
            list.Picked += index => Close(list, index);
            list.Cancelled += () => Close(list, null);
            _openList = list;
            _popupHost.ShowPopupAt(list, _button.GetDimensions().ToRectangle());
        }

        /// <summary>Closes after the click that picked or cancelled is handled: the list is never removed inside its own event.</summary>
        private void Close(DropdownList list, int? picked)
        {
            DeferredUIActions.Enqueue(() =>
            {
                _popupHost.ClosePopup(list);
                if (_openList == list)
                    _openList = null;
                if (picked.HasValue)
                    Select(picked.Value);
            });
        }

        public override void Update(GameTime gameTime)
        {
            base.Update(gameTime);
            _button.TextColor = _optionColor?.Invoke(SelectedIndex) ?? Color.White;
        }

        private string ButtonText(int index) => (index >= 0 && index < _options.Count ? _options[index] : string.Empty) + OpenMarker;
    }

    /// <summary>The opened list of a <see cref="Dropdown"/>: one button per option, the selected one highlighted.</summary>
    internal class DropdownList : UIPanel, ICancellable
    {
        private const float ListPadding = 4f;
        private const float OptionHeight = 24f;
        private const float OptionTextScale = 0.8f;

        private readonly List<LabeledButton> _buttons = new List<LabeledButton>();
        private readonly Func<int, Color?> _optionColor;

        public event Action<int> Picked;

        public event Action Cancelled;

        public DropdownList(IReadOnlyList<string> options, int selectedIndex, float width, Func<int, Color?> optionColor)
        {
            _optionColor = optionColor;
            SetPadding(ListPadding);

            StackPanel list = new StackPanel();
            for (int i = 0; i < options.Count; i++)
            {
                int index = i;
                LabeledButton option = new LabeledButton(options[i], width - (2f * ListPadding), OptionHeight, OptionTextScale)
                {
                    Selected = i == selectedIndex,
                };
                option.OnLeftClick += (evt, element) => Picked?.Invoke(index);
                _buttons.Add(option);
                list.InsertChild(option);
            }
            list.WithSize(Dim.Fill(), Dim.Px(list.ContentHeight));

            this.WithSize(Dim.Px(width), Dim.Px(list.ContentHeight + (2f * ListPadding)));
            Append(list);
        }

        public void Cancel() => Cancelled?.Invoke();

        public override void Update(GameTime gameTime)
        {
            base.Update(gameTime);
            for (int i = 0; i < _buttons.Count; i++)
            {
                _buttons[i].TextColor = _optionColor?.Invoke(i) ?? Color.White;
            }
        }
    }
}
