using System;
using System.Collections.Generic;
using System.Linq;
using Terraria.GameContent.UI.Elements;
using Terraria.UI;
using ZensLiveWorkshop.Content.ActionBlocks;
using ZensLiveWorkshop.Content.Behavior;
using ZensLiveWorkshop.Content.UI.Components;
using ZensLiveWorkshop.Content.UI.Components.Layout;
using ZensLiveWorkshop.Content.Workshop;
using ZensLiveWorkshop.Content.UI.ControlPanels;
using ZensLiveWorkshop.Content.UI.EventStrips;

namespace ZensLiveWorkshop.Content.UI.Timeline
{
    /// <summary>
    /// The timeline view of the behaviour graph: one strip per non-timeline event (On impact, On hit NPC, On death)
    /// side by side at the top, and under them the scrollable list of timeline lanes (one per block type on the Spawn
    /// event), then the automation lanes (<see cref="AutomationLane"/>, one per automated parameter,
    /// Plans/AutomationTracks.md) and the "+ Automation" button. The strips grow with their buttons, so this element lays itself out in two steps in
    /// <see cref="Recalculate"/>: after the base pass the strips know their widths and fit their heights
    /// (<see cref="EventActionStrip.FitHeight"/>), the strip row takes the tallest and the lanes start below it; when
    /// that changed anything, the base pass runs once more (ui-dimension-timing.md).
    /// A view only: it raises requests and the owner (ControlPanels/TimelineControlPanel) changes the graph and calls
    /// <see cref="Rebuild"/>.
    /// </summary>
    internal class BehaviorTimelineView : UIElement
    {
        /// <summary>The events shown as strips above the lanes (the timeline is the lanes themselves).</summary>
        private static readonly GraphEventType[] StripEvents = { GraphEventType.TileImpact, GraphEventType.HitNPC, GraphEventType.Death };

        private readonly float _bottomReserve;
        private readonly Row _stripRow;
        private readonly Dictionary<GraphEventType, EventActionStrip> _eventStrips = new();
        private readonly UIList _lanesList;
        private readonly UIScrollbar _lanesScrollbar;
        /// <summary>The strip row's height the lanes are laid out under (-1 until the first fit).</summary>
        private float _stripRowHeight = -1f;

        /// <summary>The user clicked a lane's remove button. Nothing has been removed yet.</summary>
        public event Action<TimelineLane> LaneRemoveRequested;

        /// <summary>The user asked to delete one block (a needle or a strip button). Nothing has been removed yet.</summary>
        public event Action<ActionBlock> BlockDeleteRequested;

        /// <summary>The user asked to edit one block (a needle or a strip button). Nothing has been changed yet.</summary>
        public event Action<ActionBlock> BlockEditRequested;

        /// <summary>The user clicked "+ Automation" (the button's rectangle, to anchor the picker). Nothing has been bound yet.</summary>
        public event Action<Microsoft.Xna.Framework.Rectangle> AutomationAddRequested;

        /// <summary>The user clicked an automation lane's remove button. Nothing has been removed yet.</summary>
        public event Action<AutomationTarget> AutomationRemoveRequested;

        /// <summary>The user double-clicked an automation point (lane, index, the point's square on screen). Nothing has changed yet.</summary>
        public event Action<AutomationTarget, int, Microsoft.Xna.Framework.Rectangle> AutomationPointEditRequested;

        /// <summary>The user clicked "Bundles" (its rectangle, to anchor the popup). Nothing has changed yet.</summary>
        public event Action<Microsoft.Xna.Framework.Rectangle> BundlesRequested;

        private const string BundlesText = "Bundles";
        private const string BundlesHint = "Timeline bundles: blocks that start together and repeat together.\nRename them, set their time and repeat, or delete them.";
        private const string AddAutomationText = "+ Automation";
        private const string AddAutomationHint = "Make a value change over the projectile's life: a lane of points you drag.\nEach projectile reads it at its own age (previewer, arena and exported code).";

        /// <param name="bottomReserve">Height left free under the lanes (the menu previewer's knob strip; 0 in the arena).</param>
        public BehaviorTimelineView(float bottomReserve)
        {
            _bottomReserve = bottomReserve;

            // Actions on other events have no time, so they sit in strips at the top instead of in lanes.
            _stripRow = new Row(BehaviourPanelLayout.EventStripGap);
            _stripRow.AutoHeight = false;

            float stripShare = 1f / StripEvents.Length;
            float stripGapShare = BehaviourPanelLayout.EventStripGap * (StripEvents.Length - 1) / StripEvents.Length;
            foreach (GraphEventType eventType in StripEvents)
            {
                EventActionStrip strip = new EventActionStrip(eventType).WithWidth(Dim.Of(-stripGapShare, stripShare));
                strip.BlockDeleteRequested += block => BlockDeleteRequested?.Invoke(block);
                strip.BlockEditRequested += block => BlockEditRequested?.Invoke(block);
                _eventStrips[eventType] = strip;
                _stripRow.InsertChild(strip);
            }

            float scrollbarRoom = BehaviourPanelLayout.ScrollbarWidth + BehaviourPanelLayout.ScrollbarGap;
            _lanesList = new UIList().WithWidth(Dim.Fill(-scrollbarRoom));
            _lanesList.ListPadding = BehaviourPanelLayout.LaneSpacing;

            _lanesScrollbar = new UIScrollbar().WithWidth(Dim.Px(BehaviourPanelLayout.ScrollbarWidth)).WithHAlign(1f);
            _lanesList.SetScrollbar(_lanesScrollbar);

            Append(_stripRow);
            Append(_lanesList);
            Append(_lanesScrollbar);

            ApplyStripRowHeight(TallestStrip());
        }

        /// <summary>
        /// Rebuilds the strips and the lanes from <paramref name="behavior"/> (the single source of truth): the strips
        /// show the non-timeline events' actions; the lanes show the Spawn event's (timeline) actions, one lane per
        /// block type in order of the type's first appearance. Views only, so every change to the graph is followed
        /// by this.
        /// </summary>
        public void Rebuild(BehaviorGraph behavior)
        {
            foreach (KeyValuePair<GraphEventType, EventActionStrip> strip in _eventStrips)
            {
                EventNode eventNode = behavior.Event(strip.Key);
                int graphOnly = behavior.LinksFrom(eventNode, GraphNode.ThenPin).Count(link => link.To is not ActionNode);
                strip.Value.SetLinks(behavior.ActionLinks(strip.Key).ToList(), graphOnly);
            }

            List<ActionBlock> timelineActions = behavior.Actions(GraphEventType.Spawn).ToList();

            _lanesList.Clear();

            List<int> laneTypes = new List<int>();
            foreach (ActionBlock block in timelineActions)
            {
                if (!laneTypes.Contains(block.Type))
                    laneTypes.Add(block.Type);
            }

            // Every list item carries its position: UIList re-sorts on Add and keeps equal items in order only up to 16.
            int listOrder = 0;
            foreach (int laneType in laneTypes)
            {
                List<ActionBlock> laneBlocks = timelineActions.Where(block => block.Type == laneType).ToList();

                TimelineLane lane = new TimelineLane(laneType, laneBlocks) { ListOrder = listOrder++ };
                lane.RemoveRequested += removed => LaneRemoveRequested?.Invoke(removed);
                lane.BlockDeleteRequested += block => BlockDeleteRequested?.Invoke(block);
                lane.BlockEditRequested += block => BlockEditRequested?.Invoke(block);

                _lanesList.Add(lane);
            }

            // Under the block lanes: one lane per automated parameter, in the order they were added, then the add button.
            foreach (AutomationTarget target in AutomationTargets.Lanes())
            {
                AutomationLane lane = new AutomationLane(target) { ListOrder = listOrder++ };
                lane.RemoveRequested += removed => AutomationRemoveRequested?.Invoke(removed);
                lane.PointEditRequested += (edited, index, anchor) => AutomationPointEditRequested?.Invoke(edited, index, anchor);
                _lanesList.Add(lane);
            }
            _lanesList.Add(BuildAddAutomationRow(listOrder));

            // Fits the strips to their new buttons and lays out the new lanes.
            Recalculate();
        }

        /// <summary>The "+ Automation" button, left-aligned in a full-width row (sized to its label, ui-text-fit.md).</summary>
        private OrderedListItem BuildAddAutomationRow(int listOrder)
        {
            OrderedListItem row = UIFactory.Create<OrderedListItem>(Dim.Fill(), Dim.Px(BehaviourPanelLayout.AddAutomationHeight));
            row.ListOrder = listOrder;

            float width = LabeledButton.WidthFor(AddAutomationText, BehaviourPanelLayout.AddAutomationTextScale);
            LabeledButton button = new LabeledButton(AddAutomationText, width, BehaviourPanelLayout.AddAutomationHeight, BehaviourPanelLayout.AddAutomationTextScale);
            button.OnLeftClick += (evt, element) => AutomationAddRequested?.Invoke(button.GetDimensions().ToRectangle());
            HoverHint.AttachTo(button, AddAutomationHint);
            row.Append(button);

            // Beside it (Plans/Bundles.md): the timeline bundles popup.
            float bundlesWidth = LabeledButton.WidthFor(BundlesText, BehaviourPanelLayout.AddAutomationTextScale);
            LabeledButton bundles = new LabeledButton(BundlesText, bundlesWidth, BehaviourPanelLayout.AddAutomationHeight, BehaviourPanelLayout.AddAutomationTextScale)
                .WithLeft(Dim.Px(width + BehaviourPanelLayout.LaneGap));
            bundles.OnLeftClick += (evt, element) => BundlesRequested?.Invoke(bundles.GetDimensions().ToRectangle());
            HoverHint.AttachTo(bundles, BundlesHint);
            row.Append(bundles);
            return row;
        }

        /// <summary>
        /// The strips' heights depend on their widths, which are only valid after base.Recalculate: fit them here, put
        /// the lanes under the tallest, and lay everything out once more when that changed anything.
        /// </summary>
        public override void Recalculate()
        {
            base.Recalculate();

            bool changed = false;
            foreach (EventActionStrip strip in _eventStrips.Values)
            {
                changed |= strip.FitHeight();
            }

            float tallest = TallestStrip();
            if (tallest != _stripRowHeight)
            {
                ApplyStripRowHeight(tallest);
                changed = true;
            }

            if (changed)
                base.Recalculate();
        }

        private float TallestStrip()
        {
            float tallest = 0f;
            foreach (EventActionStrip strip in _eventStrips.Values)
            {
                tallest = Math.Max(tallest, strip.Height.Pixels);
            }
            return tallest;
        }

        /// <summary>Runtime layout: the strip row as tall as its tallest strip, the lanes (and their scrollbar) from under it to the bottom reserve.</summary>
        private void ApplyStripRowHeight(float stripRowHeight)
        {
            _stripRowHeight = stripRowHeight;
            _stripRow.Height.Set(stripRowHeight, 0f);

            float lanesTop = stripRowHeight + BehaviourPanelLayout.EventStripGap;
            _lanesList.Top.Set(lanesTop, 0f);
            _lanesList.Height.Set(-(lanesTop + _bottomReserve), 1f);
            _lanesScrollbar.Top.Set(lanesTop, 0f);
            _lanesScrollbar.Height.Set(-(lanesTop + _bottomReserve), 1f);
        }
    }
}
