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
using ZensLiveWorkshop.Content.UI.Components;
using ZensLiveWorkshop.Content.UI.EventStrips;
using ZensLiveWorkshop.Content.UI.GraphView;
using ZensLiveWorkshop.Content.UI.Timeline;
using ZensLiveWorkshop.Content.Workshop;
using ZensLiveWorkshop.Content.Behavior;

namespace ZensLiveWorkshop.Content.UI.ControlPanels
{
    /// <summary>
    /// The control panel that holds everything related to action blocks (Plans/BehaviourControlPanel.md).
    /// Layout: a Row with a fixed-width sidebar on the left and an overlay area filling the rest.
    /// The sidebar holds the block groups (BlockPicker/BlockGroupPicker) and, under them, the "Graph view" toggle.
    /// The overlay area shows one of two views of WorkshopValues.Behavior:
    /// - timeline view (Timeline/BehaviorTimelineView): the event strips (On impact, On hit NPC, On death) side by side
    ///   at the top, growing with their buttons, then the scrollable list of timeline lanes;
    /// - graph view: the same data as nodes and wires (BehaviorGraphView), lit up while the previewer runs them.
    /// The previewer is appended last (on top) and the user slides it down over the view with its knob.
    /// This panel owns the graph edits; the views only raise requests. Sizes: BehaviourPanelLayout.
    /// </summary>
    internal class TimelineControlPanel : UIElement, IPreviewerHost, IBlockConfigRequester, IPopupHostUser
    {
        private const string ViewToggleText = "Graph view";

        private readonly UIPanel _backgroundPanel;
        private readonly Row _content;
        private readonly BlockGroupPicker _blockGroupPicker;
        private readonly UIElement _overlayHost;
        /// <summary>The strips and lanes, swapped with <see cref="_graphView"/> by the toggle.</summary>
        private readonly BehaviorTimelineView _timelineView;
        private readonly BehaviorGraphView _graphView;
        private readonly LabeledButton _viewToggle;
        /// <summary>The previewer while attached here; kept on top when the views are swapped.</summary>
        private PlayerPreviewerBox _previewer;
        private bool _showingGraph;

        /// <summary>Shows popups over the whole window (flow-node settings); set by the window hosting this panel.</summary>
        public IPopupHost PopupHost { get; set; }

        /// <summary>Raised to open the block configuration menu (picking a block, editing a placed one).</summary>
        public event Action<BlockConfigRequest> BlockConfigRequested;

        /// <param name="hostsPreviewer">True when the window will attach the previewer box over the lanes (the main menu):
        /// the lanes and the graph view then leave its knob strip free at the bottom. False in the arena: nothing is reserved.</param>
        public TimelineControlPanel(bool hostsPreviewer)
        {
            // The bottom strip of the overlay area is left free in the menu: the previewer's knob strip always stays
            // visible there, even when the previewer is slid fully down, so it must never cover the last lane.
            float bottomReserve = hostsPreviewer ? PlayerPreviewerBox.MinVisibleStripHeight : 0f;

            _backgroundPanel = UIFactory.Create<UIPanel>(Dim.Fill(), Dim.Fill());

            _content = new Row(BehaviourPanelLayout.SidebarGap).WithHeight(Dim.Fill());
            _content.AutoHeight = false;

            float sidebarWidth = BlockGroupPicker.ColumnWidth;
            UIElement sidebar = UIFactory.Create<UIElement>(Dim.Px(sidebarWidth), Dim.Fill());

            _blockGroupPicker = UIFactory.Create<BlockGroupPicker>(Dim.Fill(),
                Dim.Fill(-(BehaviourPanelLayout.ViewToggleHeight + BehaviourPanelLayout.SidebarGap)));
            _blockGroupPicker.BlockPicked += OnBlockPicked;

            _viewToggle = new LabeledButton(ViewToggleText, sidebarWidth, BehaviourPanelLayout.ViewToggleHeight,
                BehaviourPanelLayout.ViewToggleTextScale).WithVAlign(1f);
            _viewToggle.OnLeftClick += (evt, element) => ToggleView();

            sidebar.Append(_blockGroupPicker);
            sidebar.Append(_viewToggle);

            _overlayHost = new UIElement().WithHeight(Dim.Fill());

            _timelineView = new BehaviorTimelineView(bottomReserve).WithSize(Dim.Fill(), Dim.Fill());
            _timelineView.LaneRemoveRequested += RemoveLane;
            _timelineView.BlockDeleteRequested += RemoveActionBlock;
            _timelineView.BlockEditRequested += OnBlockEditRequested;
            _timelineView.AutomationAddRequested += OpenAutomationPicker;
            _timelineView.AutomationRemoveRequested += RemoveAutomation;
            _timelineView.AutomationPointEditRequested += OpenAutomationPointEditor;
            _timelineView.BundlesRequested += OpenBundleManager;
            _overlayHost.Append(_timelineView);

            // Leaves the previewer's knob strip free at the bottom, like the lanes.
            _graphView = UIFactory.Create<BehaviorGraphView>(Dim.Fill(), Dim.Fill(-bottomReserve));
            _graphView.ActionEditRequested += OnBlockEditRequested;
            _graphView.ActionDeleteRequested += RemoveActionBlock;
            _graphView.FlowNodeEditRequested += OpenFlowNodeConfig;
            _graphView.GraphChanged += RebuildLanes;

            _content.InsertChild(sidebar);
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
            _previewer = previewer;
            _overlayHost.Append(previewer);
            _overlayHost.Recalculate();
        }

        public void DetachPreviewer(PlayerPreviewerBox previewer)
        {
            _overlayHost.RemoveChild(previewer);
            _previewer = null;
        }

        /// <summary>Swaps the timeline view and the graph view, keeping the previewer on top.</summary>
        private void ToggleView()
        {
            _showingGraph = !_showingGraph;
            _overlayHost.RemoveChild(_showingGraph ? _timelineView : _graphView);
            _overlayHost.Append(_showingGraph ? _graphView : _timelineView);

            if (_previewer != null)
            {
                _overlayHost.RemoveChild(_previewer);
                _overlayHost.Append(_previewer);
            }

            _viewToggle.Selected = _showingGraph;
            _overlayHost.Activate();
            _overlayHost.Recalculate();
        }

        /// <summary>
        /// Rebuilds the timeline view (the strips and the lanes) from WorkshopValues.Behavior, the single source of
        /// truth. Only that view is touched; the picker and the previewer are not. Views only, so every change to the
        /// graph is followed by this.
        /// </summary>
        public void RebuildLanes()
        {
            _timelineView.Rebuild(WorkshopValues.Behavior);
        }

        /// <summary>
        /// A fresh block was picked: open the config menu on it and add it only if the user confirms.
        /// Without a listener (no window to show the menu), the block is added directly as before.
        /// </summary>
        private void OnBlockPicked(ActionBlock freshBlock)
        {
            // Default times past the lifetime would put it off the track's end: shrink them to fit (TimelineFit).
            TimelineFit.FitBlock(freshBlock, WorkshopValues.Lifetime);

            // Starts on the block's default event; the menu lets the user pick another event it supports.
            BlockConfigRequest request = null;
            request = new BlockConfigRequest(freshBlock, freshBlock.DefaultEvent, new TriggerLimit(), null, (block, eventType, limit, repeat) =>
            {
                float start = block.StartTime;
                AddActionBlock(block, eventType, limit, repeat);
                ApplyBundleChoice(request, block, start, repeat);
            });

            if (BlockConfigRequested == null)
            {
                request.Confirm();
                return;
            }

            BlockConfigRequested.Invoke(request);
        }

        /// <summary>The only place a picked block is added to the graph, linked from the chosen event.</summary>
        public void AddActionBlock(ActionBlock actionBlock, GraphEventType eventType, TriggerLimit limit, TimelineRepeat repeat)
        {
            WorkshopValues.Behavior.AddAction(actionBlock, eventType, limit, repeat);
            RebuildLanes();
        }

        /// <summary>Opens the config menu on a clone of a placed block; the original is only replaced on Confirm.</summary>
        private void OnBlockEditRequested(ActionBlock original)
        {
            GraphEventType eventType = WorkshopValues.Behavior.EventOf(original) ?? original.DefaultEvent;
            TriggerLimit limitDraft = WorkshopValues.Behavior.LinkInto(original)?.Limit?.Clone();
            TimelineRepeat repeatDraft = WorkshopValues.Behavior.LinkInto(original)?.Repeat?.Clone();

            // Chained after another node (or a draft): the wiring decides when it runs, only its settings change here.
            if (!WorkshopValues.Behavior.IsDirectlyOnEvent(original))
            {
                BlockConfigRequested?.Invoke(new BlockConfigRequest(original.Clone(), eventType, limitDraft, repeatDraft,
                    (edited, editedEvent, limit, repeat) => { WorkshopValues.Behavior.ReplaceActionInPlace(original, edited); RebuildLanes(); })
                { RunsFromGraphWiring = true });
                return;
            }

            BlockConfigRequest editRequest = null;
            editRequest = new BlockConfigRequest(original.Clone(), eventType, limitDraft, repeatDraft, (edited, editedEvent, limit, repeat) =>
            {
                // Read before the graph syncs the old bundle's values onto the edited copy.
                float start = edited.StartTime;
                ReplaceActionBlock(original, edited, editedEvent, limit, repeat);
                ApplyBundleChoice(editRequest, edited, start, repeat);
            })
            { BundleDraft = WorkshopValues.Behavior.BundleOf(original) };
            BlockConfigRequested?.Invoke(editRequest);
        }

        /// <summary>Puts the edited copy (and limit) in the original's place, or moves it when its event changed.</summary>
        private void ReplaceActionBlock(ActionBlock original, ActionBlock edited, GraphEventType eventType, TriggerLimit limit, TimelineRepeat repeat)
        {
            WorkshopValues.Behavior.ReplaceAction(original, edited, eventType, limit, repeat);
            RebuildLanes();
        }

        /// <summary>
        /// The config menu's bundle choice (Plans/Bundles.md), after the block is in the graph: a new bundle is made at the
        /// draft's start and repeat; a chosen one takes the draft's start and repeat (the menu's controls edit the bundle),
        /// so every member follows; "No bundle" takes the block out, keeping the start and repeat it was given. Only for a
        /// block straight on the timeline.
        /// </summary>
        private void ApplyBundleChoice(BlockConfigRequest request, ActionBlock block, float start, TimelineRepeat repeat)
        {
            BehaviorGraph graph = WorkshopValues.Behavior;
            if (graph.EventOf(block) != GraphEventType.Spawn || !graph.IsDirectlyOnEvent(block))
                return;

            TimelineBundle bundle = request.NewBundleDraft ? graph.AddBundle(start, repeat) : request.BundleDraft;
            if (bundle != null)
            {
                bundle.StartTime = start;
                bundle.Repeat = repeat?.Clone() ?? new TimelineRepeat();
                graph.SetBundle(block, bundle);
            }
            else if (graph.BundleOf(block) != null)
            {
                graph.SetBundle(block, null);
                block.StartTime = start;
                graph.SetRepeat(block, repeat);
            }
            RebuildLanes();
        }

        /// <summary>Opens a flow node's settings (Delay length, Branch condition, Repeat interval and count) as a popup over the window.</summary>
        private void OpenFlowNodeConfig(FlowNode node)
        {
            if (PopupHost == null)
                return;

            FlowNodeConfigMenu menu = new FlowNodeConfigMenu(node);
            menu.Closed += () =>
            {
                PopupHost.ClosePopup(menu);
                RebuildLanes();
            };
            PopupHost.ShowPopup(menu);
        }

        private void RemoveActionBlock(ActionBlock actionBlock)
        {
            WorkshopValues.Behavior.RemoveAction(actionBlock);
            RebuildLanes();
        }

        /// <summary>
        /// "+ Automation": the list of values a lane can bind (AutomationTargets.Candidates), under the button; a pick binds a
        /// new lane (5 points, flat at the current value) and rebuilds the lanes. Closed after the click is handled.
        /// </summary>
        private void OpenAutomationPicker(Microsoft.Xna.Framework.Rectangle anchor)
        {
            if (PopupHost == null)
                return;

            AutomationPicker picker = new AutomationPicker(AutomationTargets.CandidatesByOwner());
            picker.Picked += target => DeferredUIActions.Enqueue(() =>
            {
                PopupHost.ClosePopup(picker);
                AutomationTargets.Bind(target);
                RebuildLanes();
            });
            picker.Cancelled += () => DeferredUIActions.Enqueue(() => PopupHost.ClosePopup(picker));
            PopupHost.ShowPopupAt(picker, anchor);
        }

        /// <summary>
        /// A double-clicked automation point: its Time (s) / Value boxes, anchored under the point. They apply as they are
        /// typed (the lane is edited in place: no rebuild needed); Escape or a click outside puts the point back. Closed
        /// after the click is handled.
        /// </summary>
        private void OpenAutomationPointEditor(AutomationTarget target, int index, Microsoft.Xna.Framework.Rectangle anchor)
        {
            if (PopupHost == null || target.Curve == null)
                return;

            AutomationPointEditor editor = new AutomationPointEditor(target, index, WorkshopValues.Lifetime);
            editor.Closed += () => DeferredUIActions.Enqueue(() => PopupHost.ClosePopup(editor));
            PopupHost.ShowPopupAt(editor, anchor);
        }

        /// <summary>The timeline bundles popup (Plans/Bundles.md), anchored to its button; the lanes are rebuilt when it closes (names, deleted bundles).</summary>
        private void OpenBundleManager(Microsoft.Xna.Framework.Rectangle anchor)
        {
            if (PopupHost == null)
                return;

            BundleManager manager = new BundleManager(WorkshopValues.Behavior);
            manager.Closed += () => DeferredUIActions.Enqueue(() =>
            {
                PopupHost.ClosePopup(manager);
                RebuildLanes();
            });
            PopupHost.ShowPopupAt(manager, anchor);
        }

        /// <summary>An automation lane's remove button: the parameter goes back to its control's value (deferred: the button is rebuilt away).</summary>
        private void RemoveAutomation(AutomationTarget target)
        {
            DeferredUIActions.Enqueue(() =>
            {
                AutomationTargets.Unbind(target);
                RebuildLanes();
            });
        }

        private void RemoveLane(TimelineLane laneToRemove)
        {
            // Only what the lane shows: actions of its type sitting straight on the timeline (not chained ones).
            EventNode timeline = WorkshopValues.Behavior.Event(GraphEventType.Spawn);
            WorkshopValues.Behavior.RemoveActions(block => block.Type == laneToRemove.LaneType && WorkshopValues.Behavior.LinkInto(block)?.From == timeline);
            RebuildLanes();
        }
    }
}
