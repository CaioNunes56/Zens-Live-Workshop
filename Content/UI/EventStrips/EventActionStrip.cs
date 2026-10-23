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
using ZensLiveWorkshop.Content.UI.Components.Layout;

namespace ZensLiveWorkshop.Content.UI.EventStrips
{
    /// <summary>
    /// Strip listing the actions one event runs (On impact, On hit NPC, On death): they have no time, so they get no
    /// timeline lane. One <see cref="PlacedBlockButton"/> per link, in run order (several of the same kind each get
    /// their own). Buttons wrap into rows inside a scrollable grid, one row tall: more rows are reached with the scroll
    /// wheel or the scrollbar. Like the lanes it is only a view of the event in WorkshopValues.Behavior: it raises
    /// <see cref="BlockEditRequested"/> / <see cref="BlockDeleteRequested"/> and the owner rebuilds it with
    /// <see cref="SetLinks"/>. Hovering the title explains the event.
    /// </summary>
    internal class EventActionStrip : UIElement
    {
        private const float StripPadding = 4f;
        /// <summary>Height of the whole strip: one row of block buttons plus the panel padding.</summary>
        public const float StripHeight = ActionBlockButton.ButtonSize + (2f * StripPadding);

        private const float TitleTextScale = 0.8f;
        private const float TitleWidth = 84f;
        private const float RowGap = 6f;
        private const float ButtonGap = 4f;
        private const float ScrollbarWidth = 10f;
        private const float ScrollbarGap = 4f;
        private const string EmptyText = "None yet";
        private const string NotPreviewedSuffix = " (not previewed)";
        /// <summary>Empty strip whose event runs flow nodes: "{0} in graph view".</summary>
        private const string GraphOnlyFormat = "{0} in graph view";
        private const float EmptyTextScale = 0.7f;
        private static readonly Color EmptyTextColor = Color.Gray;
        private const string UsageText = "Left click: settings, right click: delete";
        private const string AddHint = "Add one by picking a block and choosing this event under \"When\"";

        private readonly GraphEventType _eventType;
        private readonly ScrollRefreshingGrid _grid;
        private readonly UIText _emptyText;

        /// <summary>Left click on a button: the user wants to change that block's settings. Nothing has been changed yet.</summary>
        public event Action<ActionBlock> BlockEditRequested;

        /// <summary>Right click on a button: the user wants to delete that block. Nothing has been removed yet.</summary>
        public event Action<ActionBlock> BlockDeleteRequested;

        public EventActionStrip(GraphEventType eventType)
        {
            _eventType = eventType;
            this.WithHeight(Dim.Px(StripHeight));

            UIPanel background = UIFactory.Create<UIPanel>(Dim.Fill(), Dim.Fill()).WithPadding(StripPadding);

            Row content = new Row(RowGap).WithHeight(Dim.Fill());
            content.AutoHeight = false;

            UIElement titleArea = UIFactory.Create<UIElement>(Dim.Px(TitleWidth), Dim.Fill());
            titleArea.Append(new HoverText(GraphEventInfo.DisplayName(eventType), TitleTextScale, TitleHoverText).WithVAlign(0.5f));
            content.InsertChild(titleArea);

            UIElement buttonsArea = new UIElement().WithHeight(Dim.Fill());

            _grid = UIFactory.Create<ScrollRefreshingGrid>(Dim.Fill(-(ScrollbarWidth + ScrollbarGap)), Dim.Fill());
            _grid.ListPadding = ButtonGap;

            UIScrollbar scrollbar = UIFactory.Create<UIScrollbar>(Dim.Px(ScrollbarWidth), Dim.Fill()).WithHAlign(1f);
            _grid.SetScrollbar(scrollbar);

            _emptyText = new UIText(EmptyStateText, EmptyTextScale).WithVAlign(0.5f);
            _emptyText.TextColor = EmptyTextColor;
            _emptyText.IgnoresMouseInteraction = true;

            buttonsArea.Append(_grid);
            buttonsArea.Append(scrollbar);
            buttonsArea.Append(_emptyText);
            content.InsertFillingChild(buttonsArea);

            background.Append(content);
            Append(background);
        }

        private bool IsPreviewed => GraphEventInfo.IsSimulatedInPreviewer(_eventType);

        private string EmptyStateText => IsPreviewed ? EmptyText : EmptyText + NotPreviewedSuffix;

        private string TitleHoverText => IsPreviewed
            ? $"{GraphEventInfo.Description(_eventType)}. {AddHint}"
            : $"{GraphEventInfo.Description(_eventType)}. {GraphEventInfo.NotSimulatedHint}. {AddHint}";

        /// <summary>
        /// Replaces the buttons with one per link (event to action), in run order. Without buttons it shows the empty
        /// hint, or, when the event only runs flow nodes (Delay, Branch), that they are in the graph view.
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

            string emptyText = graphOnlyCount > 0 ? string.Format(GraphOnlyFormat, graphOnlyCount) : EmptyStateText;
            _emptyText.SetText(links.Count == 0 ? emptyText : string.Empty);
            Recalculate();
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
