namespace ZensLiveWorkshop.Content.UI.Components
{
    /// <summary>
    /// Popup content that can be dismissed from outside, the same way as its own Cancel button: Escape in the arena
    /// cancels the topmost popup (<see cref="ModalPopup.FindTopmost"/>). <see cref="Cancel"/> only raises the content's
    /// cancel event, so whoever opened it closes it through its usual handler and nothing is left half-open.
    /// </summary>
    internal interface ICancellable
    {
        void Cancel();
    }
}
