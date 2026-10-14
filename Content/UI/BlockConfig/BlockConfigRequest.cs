using System;
using ZensLiveWorkshop.Content.ActionBlocks;

namespace ZensLiveWorkshop.Content.UI.BlockConfig
{
    /// <summary>
    /// A request to open the block configuration menu on <see cref="Draft"/>, a copy that the menu may freely edit.
    /// If the user confirms, <see cref="OnConfirm"/> is called with the edited draft; on cancel the draft is dropped.
    /// </summary>
    internal sealed class BlockConfigRequest
    {
        public ActionBlock Draft { get; }

        public Action<ActionBlock> OnConfirm { get; }

        public BlockConfigRequest(ActionBlock draft, Action<ActionBlock> onConfirm)
        {
            Draft = draft;
            OnConfirm = onConfirm;
        }
    }
}
