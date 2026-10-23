using Microsoft.Xna.Framework;
using System;
using System.Collections.Generic;
using Terraria.GameContent.UI.Elements;
using Terraria.UI;
using ZensLiveWorkshop.Content.ActionBlocks;
using ZensLiveWorkshop.Content.UI.BlockPicker;
using ZensLiveWorkshop.Content.UI.Components;
using ZensLiveWorkshop.Content.UI.Components.Layout;
using ZensLiveWorkshop.Content.Behavior;

namespace ZensLiveWorkshop.Content.UI.ImpactBlocks
{
    /// <summary>
    /// Strip above the timeline lanes listing the placed impact blocks: they have no time, so they get no lane.
    /// One <see cref="PlacedBlockButton"/> per placed block (several of the same kind each get their own). Buttons
    /// wrap into rows inside a scrollable grid, one row tall: more rows are reached with the scroll wheel or the
    /// scrollbar. Like the lanes it is only a view of the TileImpact event in WorkshopValues.Behavior: it raises
    /// <see cref="BlockEditRequested"/> / <see cref="BlockDeleteRequested"/> and the owner rebuilds it with <see cref="SetLinks"/>.
    /// </summary>
    internal class ImpactBlockStrip : UIElement
    {
        private const float StripPadding = 4f;
        /// <summary>Height of the whole strip: one row of block buttons plus the panel padding.</summary>
        public const float StripHeight = ActionBlockButton.ButtonSize + (2f * StripPadding);

        private const string TitleText = "On impact";
        private const float TitleTextScale = 0.8f;
        private const float TitleWidth = 80f;
        private const float RowGap = 6f;
        private const float ButtonGap = 4f;
        private const float ScrollbarWidth = 10f;
        private const float ScrollbarGap = 4f;
        private const string EmptyText = "No impact blocks: pick one with an orange border to add it";
        private const float EmptyTextScale = 0.7f;
        private static readonly Color EmptyTextColor = Color.Gray;
        private const string TriggerText = "Runs every time the projectile hits a tile";
        private const string UsageText = "Left click: settings, right click: delete";

        private readonly ScrollRefreshingGrid _grid;
        private readonly UIText _emptyText;

        /// <summary>Left click on a button: the user wants to change that block's settings. Nothing has been changed yet.</summary>
        public event Action<ActionBlock> BlockEditRequested;

        /// <summary>Right click on a button: the user wants to delete that block. Nothing has been removed yet.</summary>
        public event Action<ActionBlock> BlockDeleteRequested;

        public ImpactBlockStrip()
        {
            this.WithSize(Dim.Fill(), Dim.Px(StripHeight));

            UIPanel background = UIFactory.Create<UIPanel>(Dim.Fill(), Dim.Fill()).WithPadding(StripPadding);

            Row content = new Row(RowGap).WithHeight(Dim.Fill());
            content.AutoHeight = false;

            UIElement titleArea = UIFactory.Create<UIElement>(Dim.Px(TitleWidth), Dim.Fill());
            titleArea.Append(new UIText(TitleText, TitleTextScale).WithVAlign(0.5f));
            content.InsertChild(titleArea);

            UIElement buttonsArea = new UIElement().WithHeight(Dim.Fill());

            _grid = UIFactory.Create<ScrollRefreshingGrid>(Dim.Fill(-(ScrollbarWidth + ScrollbarGap)), Dim.Fill());
            _grid.ListPadding = ButtonGap;

            UIScrollbar scrollbar = UIFactory.Create<UIScrollbar>(Dim.Px(ScrollbarWidth), Dim.Fill()).WithHAlign(1f);
            _grid.SetScrollbar(scrollbar);

            _emptyText = new UIText(EmptyText, EmptyTextScale).WithVAlign(0.5f);
            _emptyText.TextColor = EmptyTextColor;
            _emptyText.IgnoresMouseInteraction = true;

            buttonsArea.Append(_grid);
            buttonsArea.Append(scrollbar);
            buttonsArea.Append(_emptyText);
            content.InsertFillingChild(buttonsArea);

            background.Append(content);
            Append(background);
        }

        /// <summary>Replaces the buttons with one per link (event to action), in run order. Shows the empty hint when there are none.</summary>
        public void SetLinks(IReadOnlyList<GraphLink> links)
        {
            _grid.Clear();

            foreach (GraphLink link in links)
            {
                PlacedBlockButton button = new PlacedBlockButton(link.Action, BuildHoverText(link));
                button.EditRequested += placed => BlockEditRequested?.Invoke(placed);
                button.DeleteRequested += placed => BlockDeleteRequested?.Invoke(placed);
                _grid.Add(button);
            }

            _emptyText.SetText(links.Count == 0 ? EmptyText : string.Empty);
            Recalculate();
        }

        private static string BuildHoverText(GraphLink link)
        {
            TriggerLimit triggerLimit = link.Limit;
            string limit = triggerLimit != null && triggerLimit.IsLimited
                ? $"max {triggerLimit.MaxTriggers} triggers{(triggerLimit.DespawnAfterMaxTriggers ? ", then despawns" : string.Empty)}"
                : "unlimited triggers";
            return $"{link.Action.BlockName} ({limit}). {TriggerText}. {UsageText}";
        }
    }
}
