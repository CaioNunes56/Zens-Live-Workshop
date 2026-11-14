using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using Terraria.GameContent.UI.Elements;
using Terraria.UI;
using ZensLiveWorkshop.Content.ActionBlocks;
using ZensLiveWorkshop.Content.Behavior;
using ZensLiveWorkshop.Content.UI.Components;
using ZensLiveWorkshop.Content.UI.Components.Layout;
using ZensLiveWorkshop.Content.UI.ControlPanels;
using ZensLiveWorkshop.Content.Workshop;

namespace ZensLiveWorkshop.Content.UI.Timeline
{
    /// <summary>
    /// The timeline bundles popup (Plans/Bundles.md), from the "Bundles" button beside "+ Automation": the bundles on the
    /// left; the picked one's settings on the right: Name, Start (s), its repeat (TimelineRepeat's parameters, in a
    /// scrolling area) and which blocks are in it, plus Delete (its blocks stay where they are, unbundled). Every edit
    /// applies at once (the graph syncs the members, so the lanes follow). Close, Escape or a click outside closes it; the
    /// owner rebuilds the lanes then. Fixed size, from its parts (BehaviourPanelLayout.BundleManager*).
    /// </summary>
    internal class BundleManager : UIPanel, ICancellable
    {
        private const string Title = "Timeline bundles";
        private const string EmptyText = "No bundles yet. In a timeline block's settings, pick \"+ New bundle\" next to its start.";
        private const string PickText = "Pick a bundle on the left.";
        private const string NameLabel = "Name";
        private const string StartLabel = "Start (s)";
        private const string DeleteText = "Delete bundle";
        private const string CloseText = "Close";
        private const string MembersFormat = "In it: {0}";
        private const string NoMembersText = "In it: no blocks yet";
        private const int StartDecimals = 2;

        private readonly BehaviorGraph _graph;
        private readonly StackPanel _list;
        private readonly StackPanel _editor;
        private readonly List<LabeledButton> _buttons = new List<LabeledButton>();
        private TimelineBundle _selected;

        /// <summary>The popup should close (Close, Escape, a click outside).</summary>
        public event Action Closed;

        public BundleManager(BehaviorGraph graph)
        {
            _graph = graph;
            float padding = BehaviourPanelLayout.BundleManagerPadding;
            SetPadding(padding);

            float contentHeight = EditorHeight();
            float width = BehaviourPanelLayout.BundleManagerListWidth + BehaviourPanelLayout.BundleManagerGap + BehaviourPanelLayout.BundleManagerEditorWidth;
            this.WithSize(Dim.Px(width + (2f * padding)), Dim.Px(BehaviourPanelLayout.BundleManagerTitleHeight + contentHeight + (2f * padding)));

            UIText title = new UIText(Title, BehaviourPanelLayout.BundleManagerTextScale);
            title.TextColor = Color.Gold;
            title.IgnoresMouseInteraction = true;
            Append(title);

            _list = new StackPanel()
                .WithSize(Dim.Px(BehaviourPanelLayout.BundleManagerListWidth), Dim.Px(contentHeight))
                .WithPosition(Dim.Px(0f), Dim.Px(BehaviourPanelLayout.BundleManagerTitleHeight));
            _list.EnableScrolling();
            Append(_list);

            _editor = new StackPanel()
                .WithSize(Dim.Px(BehaviourPanelLayout.BundleManagerEditorWidth), Dim.Px(contentHeight))
                .WithPosition(Dim.Px(BehaviourPanelLayout.BundleManagerListWidth + BehaviourPanelLayout.BundleManagerGap), Dim.Px(BehaviourPanelLayout.BundleManagerTitleHeight));
            _editor.ChildGap = BehaviourPanelLayout.PointEditorGap;
            Append(_editor);

            _selected = graph.Bundles.FirstOrDefault();
            BuildList();
            BuildEditor();
        }

        public void Cancel() => Closed?.Invoke();

        /// <summary>The editor column's height: name + start + repeat area + members + the buttons, with the gaps (StackPanel.ChildGap).</summary>
        private static float EditorHeight() =>
            (2f * NumberField.DefaultHeight) + BehaviourPanelLayout.BundleSwatchSize + BehaviourPanelLayout.BundleManagerRepeatHeight
            + BehaviourPanelLayout.BundleManagerNoteHeight + BehaviourPanelLayout.BundleManagerButtonHeight + (5f * BehaviourPanelLayout.PointEditorGap);

        private void BuildList()
        {
            _list.Clear();
            _buttons.Clear();
            IReadOnlyList<TimelineBundle> bundles = _graph.Bundles;
            if (bundles.Count == 0)
            {
                _list.InsertChild(Wrapped(EmptyText, BehaviourPanelLayout.BundleManagerListWidth));
            }
            for (int i = 0; i < bundles.Count; i++)
            {
                TimelineBundle bundle = bundles[i];
                OrderedListItem item = UIFactory.Create<OrderedListItem>(Dim.Px(BehaviourPanelLayout.BundleManagerListWidth), Dim.Px(BehaviourPanelLayout.BundleManagerRowHeight));
                item.ListOrder = i;
                LabeledButton button = new LabeledButton(bundle.Name, BehaviourPanelLayout.BundleManagerListWidth - StackPanel.ScrollbarWidth - StackPanel.ScrollbarGap,
                    BehaviourPanelLayout.BundleManagerRowHeight, BehaviourPanelLayout.BundleManagerTextScale)
                {
                    Selected = bundle == _selected,
                };
                button.TextColor = BehaviourPanelLayout.BundleColor(bundle.ColorIndex);
                button.OnLeftClick += (evt, element) => DeferredUIActions.Enqueue(() => Select(bundle));
                _buttons.Add(button);
                item.Append(button);
                _list.InsertChild(item);
            }
            _list.Activate();
            _list.Recalculate();
        }

        private void Select(TimelineBundle bundle)
        {
            _selected = bundle;
            BuildList();
            BuildEditor();
        }

        private void BuildEditor()
        {
            _editor.Clear();
            if (_selected == null)
            {
                _editor.InsertChild(Wrapped(_graph.Bundles.Count == 0 ? string.Empty : PickText, BehaviourPanelLayout.BundleManagerEditorWidth));
                _editor.InsertChild(CloseRow(withDelete: false));
                _editor.Activate();
                _editor.Recalculate();
                return;
            }

            TimelineBundle bundle = _selected;
            TextField name = new TextField(NameLabel, bundle.Name, TimelineBundle.MaxNameLength, ActionBlock.IsLabelCharacter);
            name.ValueChanged += value =>
            {
                bundle.Name = value;
                name.SetValue(bundle.Name);
                DeferredUIActions.Enqueue(BuildList);
            };
            _editor.InsertChild(name);

            _editor.InsertChild(ColorRow(bundle));

            DecimalField start = new DecimalField(StartLabel, bundle.StartTime, 0f, LatestStart(bundle), StartDecimals);
            start.ValueChanged += value => _graph.MoveBundle(bundle, value);
            _editor.InsertChild(start);

            // The repeat's own parameters (Repeats, Every, Until, Times), applied to the members on every edit.
            StackPanel repeat = new StackPanel().WithSize(Dim.Fill(), Dim.Px(BehaviourPanelLayout.BundleManagerRepeatHeight));
            repeat.EnableScrolling();
            ParameterEditor repeatEditor = new ParameterEditor(repeat, bundle.Repeat.Settings, ParameterEditor.ControlGap, fillWidth: true);
            repeatEditor.UserChanged += parameter => _graph.ApplyBundles();
            _editor.InsertChild(repeat);

            List<string> members = _graph.MembersOf(bundle).Select(_graph.DisplayNameOf).ToList();
            string membersText = members.Count == 0 ? NoMembersText : string.Format(MembersFormat, string.Join(", ", members));
            UIText membersLine = new UIText(TextShortener.Shorten(membersText, BehaviourPanelLayout.BundleManagerEditorWidth, BehaviourPanelLayout.BundleManagerTextScale),
                BehaviourPanelLayout.BundleManagerTextScale);
            membersLine.Height.Set(BehaviourPanelLayout.BundleManagerNoteHeight, 0f);
            _editor.InsertChild(membersLine);

            _editor.InsertChild(CloseRow(withDelete: true));
            _editor.Activate();
            _editor.Recalculate();
        }

        private const string ColorLabel = "Colour";
        private const float ColorLabelWidth = 60f;

        /// <summary>"Colour" and one swatch per strip colour (BehaviourPanelLayout.BundleColors); the bundle's is framed.</summary>
        private UIElement ColorRow(TimelineBundle bundle)
        {
            Row row = new Row(BehaviourPanelLayout.BundleSwatchGap) { AutoHeight = false }.WithSize(Dim.Fill(), Dim.Px(BehaviourPanelLayout.BundleSwatchSize));
            UIText label = new UIText(ColorLabel, BehaviourPanelLayout.BundleManagerTextScale).WithWidth(Dim.Px(ColorLabelWidth)).WithVAlign(0.5f);
            label.IgnoresMouseInteraction = true;
            row.InsertChild(label);
            List<ColorSwatch> swatches = new List<ColorSwatch>();
            for (int i = 0; i < BehaviourPanelLayout.BundleColors.Length; i++)
            {
                int index = i;
                ColorSwatch swatch = new ColorSwatch(BehaviourPanelLayout.BundleColors[i], BehaviourPanelLayout.BundleSwatchSize)
                {
                    Selected = BehaviourPanelLayout.BundleColor(bundle.ColorIndex) == BehaviourPanelLayout.BundleColors[i],
                };
                swatch.OnLeftClick += (evt, element) =>
                {
                    bundle.ColorIndex = index;
                    foreach (ColorSwatch other in swatches)
                        other.Selected = other == swatch;
                    DeferredUIActions.Enqueue(BuildList);
                };
                swatches.Add(swatch);
                row.InsertChild(swatch);
            }
            return row;
        }

        /// <summary>The latest start that keeps every member (with its own length) inside the lifetime.</summary>
        private float LatestStart(TimelineBundle bundle)
        {
            float longest = 0f;
            foreach (ActionBlock member in _graph.MembersOf(bundle))
            {
                if (member is TimedActionBlock timed)
                    longest = Math.Max(longest, timed.Duration);
            }
            return Math.Max(0f, WorkshopValues.Lifetime - longest);
        }

        /// <summary>Delete (when a bundle is picked) on the left, Close on the right.</summary>
        private UIElement CloseRow(bool withDelete)
        {
            float scale = BehaviourPanelLayout.BundleManagerTextScale;
            float height = BehaviourPanelLayout.BundleManagerButtonHeight;
            UIElement row = UIFactory.Create<UIElement>(Dim.Fill(), Dim.Px(height));
            if (withDelete)
            {
                TimelineBundle bundle = _selected;
                LabeledButton delete = new LabeledButton(DeleteText, LabeledButton.WidthFor(DeleteText, scale), height, scale);
                delete.OnLeftClick += (evt, element) => DeferredUIActions.Enqueue(() =>
                {
                    _graph.RemoveBundle(bundle);
                    Select(_graph.Bundles.FirstOrDefault());
                });
                row.Append(delete);
            }
            LabeledButton close = new LabeledButton(CloseText, LabeledButton.WidthFor(CloseText, scale), height, scale).WithHAlign(1f);
            close.OnLeftClick += (evt, element) => Closed?.Invoke();
            row.Append(close);
            return row;
        }

        /// <summary>A sentence wrapped to its column (ui-text-fit.md); the column has a fixed height and the list scrolls.</summary>
        private static UIText Wrapped(string text, float width) => UIFactory.WrappedText(text, BehaviourPanelLayout.BundleManagerTextScale);
    }
}
