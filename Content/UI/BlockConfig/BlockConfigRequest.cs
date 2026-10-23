using System;
using ZensLiveWorkshop.Content.ActionBlocks;
using ZensLiveWorkshop.Content.Behavior;

namespace ZensLiveWorkshop.Content.UI.BlockConfig
{
    /// <summary>
    /// A request to open the block configuration menu on <see cref="Draft"/>, a copy that the menu may freely edit,
    /// and on <see cref="LimitDraft"/>, a copy of the trigger limit of the link that runs it (null = the link has none,
    /// e.g. timeline actions). If the user confirms, <see cref="OnConfirm"/> is called with both edited drafts; on
    /// cancel they are dropped.
    /// </summary>
    internal sealed class BlockConfigRequest
    {
        public ActionBlock Draft { get; }

        public TriggerLimit LimitDraft { get; }

        public Action<ActionBlock, TriggerLimit> OnConfirm { get; }

        public BlockConfigRequest(ActionBlock draft, TriggerLimit limitDraft, Action<ActionBlock, TriggerLimit> onConfirm)
        {
            Draft = draft;
            LimitDraft = limitDraft;
            OnConfirm = onConfirm;
        }
    }
}
