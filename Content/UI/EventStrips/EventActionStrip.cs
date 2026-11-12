using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using System;
using System.Collections.Generic;
using Terraria;
using Terraria.GameContent.UI.Elements;
using Terraria.UI;
using ZensLiveWorkshop.Content.ActionBlocks;
using ZensLiveWorkshop.Content.Behavior;
using ZensLiveWorkshop.Content.UI.BlockPicker;
using ZensLiveWorkshop.Content.UI.Components;
using ZensLiveWorkshop.Content.UI.ControlPanels;

namespace ZensLiveWorkshop.Content.UI.EventStrips
{
    /// <summary>
    /// Strip listing the actions one event runs (On impact, On hit NPC, On death): they have no time, so they get no
    /// timeline lane. One <see cref="PlacedBlockButton"/> per link, in run order (several of the same kind each get
    /// their own). The buttons wrap into rows and the strip GROWS with them: <see cref="FitHeight"/> sets its height
    /// to the rows its buttons need at its current width, up to <see cref="BehaviourPanelLayout.MaxStripRows"/>; only
    /// past that cap does its scrollbar appear. A narrow strip puts its title above the buttons instead of beside them.
    /// The owner (Timeline/BehaviorTimelineView) calls FitHeight from its Recalculate, once the strip's width is known.
    /// Like the lanes it is only a view of the event in WorkshopValues.Behavior: it raises
    /// <see cref="BlockEditRequested"/> / <see cref="BlockDeleteRequested"/> and the owner rebuilds it with
    /// <see cref="SetLinks"/>. Hovering the title explains the event.
    /// </summary>
    internal class EventActionStrip : UIElement
    {
        private const string EmptyText = "None yet";
        private const string NotPreviewedSuffix = " (not previewed)";
        /// <summary>Empty strip whose event runs flow nodes: "{0} in graph view".</summary>
        private const string GraphOnlyFormat = "{0} in graph view";
        private static readonly Color EmptyTextColor = Color.Gray;
        private const string UsageText = "Left click: settings, right click: delete";
        private const string AddHint = "Add one by picking a block and choosing this event under \"When\"";

        private readonly GraphEventType _eventType;
        private readonly UIPanel _background;
        private readonly UIElement _titleArea;
        private readonly UIElement _buttonsArea;
        private readonly ScrollRefreshingGrid _grid;
        private readonly UIScrollbar _scrollbar;
        private readonly UIText _emptyText;
        private int _buttonCount;
        /// <summary>What the last <see cref="FitHeight"/> applied, to tell the owner when the layout changed.</summary>
        private float _fittedHeight = -1f;
        private bool _titleAbove;
        private bool _scrolls;

        /// <summary>Left click on a button: the user wants to change that block's settings. Nothing has been changed yet.</summary>
        public event Action<ActionBlock> BlockEditRequested;

        /// <summary>Right click on a button: the user wants to delete that block. Nothing has been removed yet.</summary>
        public event Action<ActionBlock> BlockDeleteRequested;

        public EventActionStrip(GraphEventType eventType)
        {
            _eventType = eventType;

            _background = UIFactory.Create<UIPanel>(Dim.Fill(), Dim.Fill()).WithPadding(BehaviourPanelLayout.StripPadding);

            _titleArea = new UIElement();
            _titleArea.Append(new HoverText(GraphEventInfo.DisplayName(eventType), BehaviourPanelLayout.StripTitleTextScale, TitleHoverText).WithVAlign(0.5f));

            _buttonsArea = new UIElement();

            _grid = UIFactory.Create<ScrollRefreshingGrid>(Dim.Fill(), Dim.Fill());
            _grid.ListPadding = BehaviourPanelLayout.StripButtonGap;

            _scrollbar = UIFactory.Create<UIScrollbar>(Dim.Px(0f), Dim.Fill()).WithHAlign(1f);
            _grid.SetScrollbar(_scrollbar);

            _emptyText = new UIText(EmptyStateText, BehaviourPanelLayout.StripEmptyTextScale).WithVAlign(0.5f);
            _emptyText.TextColor = EmptyTextColor;
            _emptyText.IgnoresMouseInteraction = true;

            _buttonsArea.Append(_grid);
            _buttonsArea.Append(_scrollbar);
            _buttonsArea.Append(_emptyText);

            _background.Append(_titleArea);
            _background.Append(_buttonsArea);
            Append(_background);

            // One row, title beside the buttons, until the first FitHeight (the width is not known yet).
            ApplyLayout(titleAbove: false, scrolls: false, visibleRows: 1);
        }

        private bool IsPreviewed => GraphEventInfo.IsSimulatedInPreviewer(_eventType);

        private string EmptyStateText => IsPreviewed ? EmptyText : EmptyText + NotPreviewedSuffix;

        private string TitleHoverText => IsPreviewed
            ? $"{GraphEventInfo.Description(_eventType)}. {AddHint}"
            : $"{GraphEventInfo.Description(_eventType)}. {GraphEventInfo.NotSimulatedHint}. {AddHint}";

        /// <summary>
        /// Replaces the buttons with one per link (event to action), in run order. Without buttons it shows the empty
        /// hint, or, when the event only runs flow nodes (Delay, Branch), that they are in the graph view.
        /// The owner then recalculates (which fits the height to the new buttons).
        /// </summary>
        /// <param name="graphOnlyCount">Nodes linked straight from the event that only the graph view shows.</param>
        public void SetLinks(IReadOnlyList<GraphLink> links, int graphOnlyCount)
        {
            _grid.Clear();

            foreach (GraphLink link in links)
            {
                PlacedBlockButton button = new PlacedBlockButton(link.Action, BuildHoverText(link));
                button.EditRequested += placed => BlockEditRequested?.Invoke(placed);
                button.DeleteRequested += placed => BlockDeleteRequested?.Invoke(placed);
                _grid.Add(button);
            }
            _buttonCount = links.Count;

            string emptyText = graphOnlyCount > 0 ? string.Format(GraphOnlyFormat, graphOnlyCount) : EmptyStateText;
            _emptyText.SetText(links.Count == 0 ? emptyText : string.Empty);
        }

        /// <summary>
        /// Sets this strip's height (and its title placement and scrollbar) for its buttons at its current width. Call
        /// it after a layout pass, when the strip's dimensions are valid (ui-dimension-timing), then recalculate when
        /// it returns true. Runtime layout: it only sets sizes and offsets, the tree is never changed here.
        /// </summary>
        /// <returns>True when anything changed, so the caller must lay the strip out again.</returns>
        public bool FitHeight()
        {
            float stripWidth = GetDimensions().Width;
            if (stripWidth <= 0f)
                return false;   // not laid out yet: keep the one-row default

            float innerWidth = _background.GetInnerDimensions().Width;
            bool titleAbove = stripWidth < BehaviourPanelLayout.TitleBesideMinWidth;
            float buttonsWidth = titleAbove
                ? innerWidth
                : innerWidth - BehaviourPanelLayout.StripTitleWidth - BehaviourPanelLayout.StripRowGap;

            int rows = RowsFor(buttonsWidth);
            bool scrolls = rows > BehaviourPanelLayout.MaxStripRows;
            int visibleRows = Math.Clamp(rows, 1, BehaviourPanelLayout.MaxStripRows);

            float height = HeightFor(titleAbove, visibleRows);
            bool changed = height != _fittedHeight || titleAbove != _titleAbove || scrolls != _scrolls;
            if (changed)
                ApplyLayout(titleAbove, scrolls, visibleRows);

            return changed;
        }

        /// <summary>Rows the buttons wrap into in a grid <paramref name="gridWidth"/> wide (never fewer than the grid itself makes).</summary>
        private int RowsFor(float gridWidth)
        {
            float cell = ActionBlockButton.ButtonSize + BehaviourPanelLayout.StripButtonGap;
            // The slack makes this count at most the grid's own columns, so the fitted height is never a row short.
            int columns = Math.Max(1, (int)MathF.Floor((gridWidth - BehaviourPanelLayout.ColumnFitSlack + BehaviourPanelLayout.StripButtonGap) / cell));
            return (int)MathF.Ceiling(_buttonCount / (float)columns);
        }

        private static float HeightFor(bool titleAbove, int visibleRows)
        {
            float height = BehaviourPanelLayout.StripRowsHeight(visibleRows) + (2f * BehaviourPanelLayout.StripPadding);
            if (titleAbove)
                height += BehaviourPanelLayout.StripTitleHeight + BehaviourPanelLayout.StripRowGap;
            return height;
        }

        private void ApplyLayout(bool titleAbove, bool scrolls, int visibleRows)
        {
            _titleAbove = titleAbove;
            _scrolls = scrolls;
            _fittedHeight = HeightFor(titleAbove, visibleRows);
            Height.Set(_fittedHeight, 0f);

            if (titleAbove)
            {
                float buttonsTop = BehaviourPanelLayout.StripTitleHeight + BehaviourPanelLayout.StripRowGap;
                _titleArea.Width.Set(0f, 1f);
                _titleArea.Height.Set(BehaviourPanelLayout.StripTitleHeight, 0f);
                _buttonsArea.Left.Set(0f, 0f);
                _buttonsArea.Top.Set(buttonsTop, 0f);
                _buttonsArea.Width.Set(0f, 1f);
                _buttonsArea.Height.Set(-buttonsTop, 1f);
            }
            else
            {
                float buttonsLeft = BehaviourPanelLayout.StripTitleWidth + BehaviourPanelLayout.StripRowGap;
                _titleArea.Width.Set(BehaviourPanelLayout.StripTitleWidth, 0f);
                _titleArea.Height.Set(0f, 1f);
                _buttonsArea.Left.Set(buttonsLeft, 0f);
                _buttonsArea.Top.Set(0f, 0f);
                _buttonsArea.Width.Set(-buttonsLeft, 1f);
                _buttonsArea.Height.Set(0f, 1f);
            }

            // The scrollbar only takes room (and is only drawn: it is 0 px wide otherwise) past the row cap.
            float scrollbarRoom = scrolls ? BehaviourPanelLayout.StripScrollbarWidth + BehaviourPanelLayout.StripScrollbarGap : 0f;
            _scrollbar.Width.Set(scrolls ? BehaviourPanelLayout.StripScrollbarWidth : 0f, 0f);
            _grid.Width.Set(-scrollbarRoom, 1f);
        }

        private string BuildHoverText(GraphLink link)
        {
            string text = link.Action.BlockName;
            TriggerLimit triggerLimit = link.Limit;
            if (GraphEventInfo.CanRepeat(_eventType))
            {
                string limit = triggerLimit != null && triggerLimit.IsLimited
                    ? $"max {triggerLimit.MaxTriggers} triggers{(triggerLimit.DespawnAfterMaxTriggers ? ", then despawns" : string.Empty)}"
                    : "unlimited triggers";
                text += $" ({limit})";
            }

            text += $". {GraphEventInfo.Description(_eventType)}.";
            if (!IsPreviewed)
            {
                text += $" {GraphEventInfo.NotSimulatedHint}.";
            }
            return $"{text} {UsageText}";
        }

        /// <summary>A text that shows a tooltip while hovered (the event's explanation on the strip title).</summary>
        private sealed class HoverText : UIText
        {
            private readonly string _hoverText;

            public HoverText(string text, float textScale, string hoverText) : base(text, textScale)
            {
                _hoverText = hoverText;
            }

            protected override void DrawSelf(SpriteBatch spriteBatch)
            {
                base.DrawSelf(spriteBatch);
                if (IsMouseHovering)
                {
                    Main.instance.MouseText(_hoverText);
                }
            }
        }
    }
}
