using ZensLiveWorkshop.Content.Previewer;

namespace ZensLiveWorkshop.Content.UI.ControlPanels
{
    /// <summary>
    /// A control panel that shows the previewer inside itself instead of below it. WorkshopWindow gives such a panel
    /// all the space below the selector and hands it the single <see cref="PlayerPreviewerBox"/> instance
    /// (the simulation state lives on that instance, so it is moved, never recreated).
    /// </summary>
    internal interface IPreviewerHost
    {
        /// <summary>Appends the previewer into this panel. The previewer is not attached to anything else when this is called.</summary>
        void AttachPreviewer(PlayerPreviewerBox previewer);

        /// <summary>Removes the previewer from this panel so it can be moved elsewhere.</summary>
        void DetachPreviewer(PlayerPreviewerBox previewer);
    }
}
