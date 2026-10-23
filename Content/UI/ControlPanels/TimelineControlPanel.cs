using System;
using System.Collections.Generic;
using System.Linq;
using Terraria.GameContent.UI.Elements;
using Terraria.UI;
using ZensLiveWorkshop.Content.ActionBlocks;
using ZensLiveWorkshop.Content.Previewer;
using ZensLiveWorkshop.Content.UI.BlockConfig;
using ZensLiveWorkshop.Content.UI.BlockPicker;
using ZensLiveWorkshop.Content.UI.Components.Layout;
using ZensLiveWorkshop.Content.UI.ImpactBlocks;
using ZensLiveWorkshop.Content.UI.Timeline;
using ZensLiveWorkshop.Content.Workshop;
using ZensLiveWorkshop.Content.Behavior;

namespace ZensLiveWorkshop.Content.UI.ControlPanels
{
    /// <summary>
    /// The control panel that holds everything related to action blocks.
    /// Layout: a Row with the block picker as a fixed-width sidebar on the left, and an overlay area filling the rest.
    /// The overlay area holds the scrollable list of timeline lanes and, appended last (on top), the previewer,
    /// which the user slides down over the lanes with its knob.
    /// </summary>
    internal class TimelineControlPanel : UIElement, IPreviewerHost, IBlockConfigRequester
    {
        /// <summary>Horizontal gap between the picker sidebar and the lanes area.</summary>
        private const float SidebarGap = 8f;
        /// <summary>Number of block buttons per row in the picker sidebar.</summary>
        private const int PickerColumns = 3;
        /// <summary>Same scrollbar width as the other scrollable lists (ClassSelectionWindow).</summary>
        private const float ScrollbarWidth = 15f;
        private const float ScrollbarGap = 5f;
        private const float LaneSpacing = 2f;
        /// <summary>Gap between the impact-block strip and the lanes below it.</summary>
        private const float ImpactStripGap = 4f;
        /// <summary>Distance from the top of the overlay area to the lanes: the impact strip and its gap.</summary>
        private const float LanesTop = ImpactStripHeight + ImpactStripGap;
        private const float ImpactStripHeight = ImpactBlockStrip.StripHeight;

        private readonly UIPanel _backgroundPanel;
        private readonly Row _content;
        private readonly ActionBlockPicker _actionBlockPicker;
        private readonly UIElement _overlayHost;
        private readonly UIList _lanesList;
        private readonly UIScrollbar _lanesScrollbar;
        private readonly ImpactBlockStrip _impactStrip;

        /// <summary>Raised to open the block configuration menu (picking a block, editing a placed one).</summary>
        public event Action<BlockConfigRequest> BlockConfigRequested;

        public TimelineControlPanel()
        {
            _backgroundPanel = UIFactory.Create<UIPanel>(Dim.Fill(), Dim.Fill());

            _content = new Row(SidebarGap).WithHeight(Dim.Fill());
            _content.AutoHeight = false;

            _actionBlockPicker = UIFactory.Create<ActionBlockPicker>(Dim.Px(ActionBlockPicker.WidthForColumns(PickerColumns)), Dim.Fill());
            _actionBlockPicker.PopulateButtons();
            _actionBlockPicker.BlockPicked += OnBlockPicked;

            _overlayHost = new UIElement().WithHeight(Dim.Fill());

            // The bottom strip of the overlay area is left free: the previewer's knob strip always stays visible there,
            // even when the previewer is slid fully down, so it must never cover the last lane.
            // The impact blocks have no time, so they sit in a strip at the top instead of in a lane.
            _impactStrip = new ImpactBlockStrip();
            _impactStrip.BlockDeleteRequested += RemoveActionBlock;
            _impactStrip.BlockEditRequested += OnBlockEditRequested;

            _lanesList = UIFactory.Create<UIList>(Dim.Fill(-(ScrollbarWidth + ScrollbarGap)), Dim.Fill(-(PlayerPreviewerBox.MinVisibleStripHeight + LanesTop)))
                .WithTop(Dim.Px(LanesTop));
            _lanesList.ListPadding = LaneSpacing;

            _lanesScrollbar = UIFactory.Create<UIScrollbar>(Dim.Px(ScrollbarWidth), Dim.Fill(-(PlayerPreviewerBox.MinVisibleStripHeight + LanesTop)))
                .WithTop(Dim.Px(LanesTop))
                .WithHAlign(1f);

            _lanesList.SetScrollbar(_lanesScrollbar);

            _overlayHost.Append(_impactStrip);
            _overlayHost.Append(_lanesList);
            _overlayHost.Append(_lanesScrollbar);

            _content.InsertChild(_actionBlockPicker);
            _content.InsertFillingChild(_overlayHost);

            _backgroundPanel.Append(_content);
            Append(_backgroundPanel);

            // A new panel is created every time the timeline is opened: show the blocks picked earlier.
            RebuildLanes();
        }

        public void AttachPreviewer(PlayerPreviewerBox previewer)
        {
            previewer
                .WithPosition(Dim.Px(0f), Dim.Px(0f))
                .WithSize(Dim.Fill(), Dim.Fill());

            // Appended last so it is drawn on top of the lanes and checked first for the mouse.
            _overlayHost.Append(previewer);
            _overlayHost.Recalculate();
        }

        public void DetachPreviewer(PlayerPreviewerBox previewer)
        {
            _overlayHost.RemoveChild(previewer);
        }

        /// <summary>
        /// Rebuilds the lanes from WorkshopValues.Behavior (the single source of truth): one lane per block
        /// type, in order of the type's first appearance in the list. Only the lanes list is touched; the picker and
        /// the previewer are not. Lanes are views, so every change to the graph is followed by this.
        /// The lanes show the Spawn event's (timeline) actions; the impact strip above them shows the TileImpact
        /// event's actions and is rebuilt here too.
        /// </summary>
        public void RebuildLanes()
        {
            _impactStrip.SetLinks(WorkshopValues.Behavior.ActionLinks(GraphEventType.TileImpact).ToList());
            List<ActionBlock> timelineActions = WorkshopValues.Behavior.Actions(GraphEventType.Spawn).ToList();

            _lanesList.Clear();

            List<int> laneTypes = new List<int>();
            foreach (ActionBlock block in timelineActions)
            {
                if (!laneTypes.Contains(block.Type))
                    laneTypes.Add(block.Type);
            }

            foreach (int laneType in laneTypes)
            {
                List<ActionBlock> laneBlocks = timelineActions.Where(block => block.Type == laneType).ToList();

                TimelineLane lane = new TimelineLane(laneType, laneBlocks);
                lane.RemoveRequested += RemoveLane;
                lane.BlockDeleteRequested += RemoveActionBlock;
                lane.BlockEditRequested += OnBlockEditRequested;

                _lanesList.Add(lane);
            }

            _lanesList.Recalculate();
        }

        /// <summary>
        /// A fresh block was picked: open the config menu on it and add it only if the user confirms.
        /// Without a listener (no window to show the menu), the block is added directly as before.
        /// </summary>
        private void OnBlockPicked(ActionBlock freshBlock)
        {
            // Event-run actions get a (by default unlimited) trigger limit on their link; timeline actions none.
            TriggerLimit limit = freshBlock.DefaultEvent == GraphEventType.Spawn ? null : new TriggerLimit();

            if (BlockConfigRequested == null)
            {
                AddActionBlock(freshBlock, limit);
                return;
            }

            BlockConfigRequested.Invoke(new BlockConfigRequest(freshBlock, limit, AddActionBlock));
        }

        /// <summary>The only place a picked block is added to the graph (linked from its default event).</summary>
        public void AddActionBlock(ActionBlock actionBlock, TriggerLimit limit)
        {
            WorkshopValues.Behavior.AddAction(actionBlock, limit);
            RebuildLanes();
        }

        /// <summary>Opens the config menu on a clone of a placed block; the original is only replaced on Confirm.</summary>
        private void OnBlockEditRequested(ActionBlock original)
        {
            TriggerLimit limitDraft = WorkshopValues.Behavior.LinkInto(original)?.Limit?.Clone();
            BlockConfigRequested?.Invoke(new BlockConfigRequest(original.Clone(), limitDraft, (edited, limit) => ReplaceActionBlock(original, edited, limit)));
        }

        /// <summary>Puts the edited copy (and limit) in the original's place (same node and link, so the order is kept).</summary>
        private void ReplaceActionBlock(ActionBlock original, ActionBlock edited, TriggerLimit limit)
        {
            WorkshopValues.Behavior.ReplaceAction(original, edited, limit);
            RebuildLanes();
        }

        private void RemoveActionBlock(ActionBlock actionBlock)
        {
            WorkshopValues.Behavior.RemoveAction(actionBlock);
            RebuildLanes();
        }

        private void RemoveLane(TimelineLane laneToRemove)
        {
            WorkshopValues.Behavior.RemoveActions(block => block.Type == laneToRemove.LaneType && block.DefaultEvent == GraphEventType.Spawn);
            RebuildLanes();
        }
    }
}
