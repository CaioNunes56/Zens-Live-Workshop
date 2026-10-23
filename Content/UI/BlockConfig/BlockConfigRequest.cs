using System;
using ZensLiveWorkshop.Content.ActionBlocks;
using ZensLiveWorkshop.Content.Behavior;

namespace ZensLiveWorkshop.Content.UI.BlockConfig
{
    /// <summary>
    /// A request to open the block configuration menu on <see cref="Draft"/>, a copy that the menu may freely edit,
    /// together with the "when" of the link that runs it: <see cref="EventDraft"/> (which event) and
    /// <see cref="LimitDraft"/> (a copy of its trigger limit). <see cref="Confirm"/> hands all three to the owner; on
    /// cancel they are dropped.
    /// </summary>
    internal sealed class BlockConfigRequest
    {
        private readonly Action<ActionBlock, GraphEventType, TriggerLimit> _onConfirm;

        public ActionBlock Draft { get; }

        /// <summary>The event the action runs on. Only events the action supports are offered in the menu.</summary>
        public GraphEventType EventDraft { get; set; }

        /// <summary>Always present while editing; only kept on confirm for events that can repeat (GraphEventInfo.CanRepeat).</summary>
        public TriggerLimit LimitDraft { get; }

        /// <summary>
        /// True when the action is chained after another node in the graph (or not connected yet): where it runs is
        /// set by its wiring, so the menu shows that instead of the event choice, timing and trigger limit.
        /// </summary>
        public bool RunsFromGraphWiring { get; init; }

        public BlockConfigRequest(ActionBlock draft, GraphEventType eventDraft, TriggerLimit limitDraft,
            Action<ActionBlock, GraphEventType, TriggerLimit> onConfirm)
        {
            Draft = draft;
            EventDraft = eventDraft;
            LimitDraft = limitDraft ?? new TriggerLimit();
            _onConfirm = onConfirm;
        }

        public void Confirm() =>
            _onConfirm(Draft, EventDraft, GraphEventInfo.CanRepeat(EventDraft) ? LimitDraft : null);
    }
}
