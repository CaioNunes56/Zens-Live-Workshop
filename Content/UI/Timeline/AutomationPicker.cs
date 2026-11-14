using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using Terraria.GameContent.UI.Elements;
using ZensLiveWorkshop.Content.UI.Components;
using ZensLiveWorkshop.Content.UI.Components.Layout;
using ZensLiveWorkshop.Content.UI.ControlPanels;
using ZensLiveWorkshop.Content.Workshop;

namespace ZensLiveWorkshop.Content.UI.Timeline
{
    /// <summary>
    /// The "+ Automation" picker (Plans/AutomationTracks.md), in two steps. The first list has one entry per owner that
    /// still has something to bind (<see cref="AutomationTargets.CandidatesByOwner"/>: Projectile, Weapon, Motion, then
    /// each placed block by its display name). Clicking one opens a second list beside it with that owner's values;
    /// picking a value raises <see cref="Picked"/>. Both lists live in this one panel, shown anchored by the window
    /// (<see cref="IPopupHost.ShowPopupAt"/>), so when the second list makes it wider the popup moves it back inside the
    /// window (ModalPopup clamps it: the screen in the menu, the arena's left part). Each list is as wide as its longest
    /// label needs, between <see cref="BehaviourPanelLayout.PickerMinWidth"/> and its maximum (longer labels are cut with
    /// "..." by their buttons), and scrolls past <see cref="BehaviourPanelLayout.PickerMaxListHeight"/>.
    /// Escape (<see cref="Cancel"/>, the arena's topmost popup) closes the second list first, then the picker; a click
    /// outside (<see cref="CancelFromOutsideClick"/>) closes both. The owner closes it (deferred) and binds the target.
    /// </summary>
    internal class AutomationPicker : UIPanel, IOutsideClickCancellable
    {
        private const string Title = "Automate a value over the lifetime";
        private const string EmptyText = "Every value is already automated.";

        private readonly List<(string OwnerName, List<AutomationTarget> Targets)> _owners;
        private readonly List<LabeledButton> _ownerButtons = new List<LabeledButton>();
        private readonly UIText _title;
        private readonly StackPanel _ownerList;
        private readonly float _ownerListWidth;
        private readonly float _ownerListHeight;
        private StackPanel _valueList;
        private float _valueListWidth;
        private float _valueListHeight;

        /// <summary>The user picked a value. Nothing has been bound yet.</summary>
        public event Action<AutomationTarget> Picked;

        /// <summary>The picker should close (Escape with no second list open, or a click outside).</summary>
        public event Action Cancelled;

        public AutomationPicker(List<(string OwnerName, List<AutomationTarget> Targets)> owners)
        {
            _owners = owners;
            SetPadding(BehaviourPanelLayout.PickerListPadding);

            _title = new UIText(Title, BehaviourPanelLayout.PickerTitleTextScale);
            _title.TextColor = Color.Gold;
            _title.IgnoresMouseInteraction = true;
            Append(_title);

            float buttonWidth = ColumnWidth(owners.Select(owner => owner.OwnerName), BehaviourPanelLayout.PickerOwnerMaxWidth);
            _ownerList = BuildList(owners.Count, buttonWidth, index => owners[index].OwnerName, OpenOwner, _ownerButtons, out _ownerListWidth, out _ownerListHeight);
            Append(_ownerList);

            ApplyLayout();
        }

        public void Cancel()
        {
            if (_valueList != null)
            {
                DeferredUIActions.Enqueue(CloseValueList);
                return;
            }
            Cancelled?.Invoke();
        }

        public void CancelFromOutsideClick() => Cancelled?.Invoke();

        /// <summary>An owner was clicked: its values in the second list (rebuilt after the click is handled).</summary>
        private void OpenOwner(int ownerIndex)
        {
            DeferredUIActions.Enqueue(() =>
            {
                CloseValueList();
                List<AutomationTarget> targets = _owners[ownerIndex].Targets;
                float buttonWidth = ColumnWidth(targets.Select(target => target.Parameter.Label), BehaviourPanelLayout.PickerMaxWidth);
                _valueList = BuildList(targets.Count, buttonWidth, index => targets[index].Parameter.Label, index => Picked?.Invoke(targets[index]),
                    null, out _valueListWidth, out _valueListHeight);
                Append(_valueList);
                _valueList.Activate();
                for (int i = 0; i < _ownerButtons.Count; i++)
                {
                    _ownerButtons[i].Selected = i == ownerIndex;
                }
                ApplyLayout();
            });
        }

        private void CloseValueList()
        {
            if (_valueList == null)
                return;

            RemoveChild(_valueList);
            _valueList = null;
            foreach (LabeledButton button in _ownerButtons)
            {
                button.Selected = false;
            }
            ApplyLayout();
        }

        /// <summary>Runtime layout: the title, the owner list, the value list beside it, and this panel's size from them; then the popup places it again.</summary>
        private void ApplyLayout()
        {
            float titleWidth = LabeledButton.WidthFor(Title, BehaviourPanelLayout.PickerTitleTextScale);
            float listsTop = BehaviourPanelLayout.PickerTitleHeight;
            _ownerList.Left.Set(0f, 0f);
            _ownerList.Top.Set(listsTop, 0f);

            float width = _ownerListWidth;
            float height = _ownerListHeight;
            if (_valueList != null)
            {
                _valueList.Left.Set(_ownerListWidth + BehaviourPanelLayout.PickerColumnGap, 0f);
                _valueList.Top.Set(listsTop, 0f);
                width += BehaviourPanelLayout.PickerColumnGap + _valueListWidth;
                height = Math.Max(height, _valueListHeight);
            }
            width = Math.Max(width, titleWidth);

            float padding = BehaviourPanelLayout.PickerListPadding;
            Width.Set(width + (2f * padding), 0f);
            Height.Set(listsTop + height + (2f * padding), 0f);

            // The anchored ModalPopup places (and clamps) its content in its own Recalculate.
            if (Parent != null)
                Parent.Recalculate();
            else
                Recalculate();
        }

        /// <summary>A list of buttons (ordered items: a UIList keeps only 16 equal items in order), scrolling past the maximum height; its size out.</summary>
        private static StackPanel BuildList(int count, float buttonWidth, Func<int, string> label, Action<int> clicked, List<LabeledButton> buttons,
            out float width, out float height)
        {
            StackPanel list = new StackPanel();
            for (int i = 0; i < count; i++)
            {
                int index = i;
                OrderedListItem item = UIFactory.Create<OrderedListItem>(Dim.Px(buttonWidth), Dim.Px(BehaviourPanelLayout.PickerOptionHeight));
                item.ListOrder = i;
                LabeledButton button = new LabeledButton(label(i), buttonWidth, BehaviourPanelLayout.PickerOptionHeight, BehaviourPanelLayout.PickerOptionTextScale);
                button.OnLeftClick += (evt, element) => clicked(index);
                buttons?.Add(button);
                item.Append(button);
                list.InsertChild(item);
            }
            if (count == 0)
            {
                UIText empty = new UIText(EmptyText, BehaviourPanelLayout.PickerOptionTextScale);
                empty.Height.Set(BehaviourPanelLayout.PickerOptionHeight, 0f);
                list.InsertChild(empty);
                buttonWidth = Math.Max(buttonWidth, LabeledButton.WidthFor(EmptyText, BehaviourPanelLayout.PickerOptionTextScale));
            }

            float contentHeight = list.ContentHeight;
            bool scrolls = contentHeight > BehaviourPanelLayout.PickerMaxListHeight;
            if (scrolls)
                list.EnableScrolling();

            // The scrollbar takes its width beside the fixed-width buttons only when the list scrolls.
            width = buttonWidth + (scrolls ? StackPanel.ScrollbarWidth + StackPanel.ScrollbarGap : 0f);
            height = Math.Min(contentHeight, BehaviourPanelLayout.PickerMaxListHeight);
            list.WithSize(Dim.Px(width), Dim.Px(height));
            return list;
        }

        /// <summary>The longest label's button width, between the minimum and <paramref name="max"/>.</summary>
        private static float ColumnWidth(IEnumerable<string> labels, float max)
        {
            float width = BehaviourPanelLayout.PickerMinWidth;
            foreach (string label in labels)
            {
                width = Math.Max(width, LabeledButton.WidthFor(label, BehaviourPanelLayout.PickerOptionTextScale));
            }
            return Math.Min(width, max);
        }
    }
}
