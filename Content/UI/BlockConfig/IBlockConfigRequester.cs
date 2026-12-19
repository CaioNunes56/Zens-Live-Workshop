using System;

namespace ZensLiveWorkshop.Content.UI.BlockConfig
{
    /// <summary>
    /// A control panel that asks for the block configuration menu to be opened. WorkshopWindow subscribes and shows
    /// the menu as a modal popup over the whole window (only one at a time).
    /// </summary>
    internal interface IBlockConfigRequester
    {
        event Action<BlockConfigRequest> BlockConfigRequested;
    }
}
