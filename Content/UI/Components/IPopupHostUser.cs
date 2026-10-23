namespace ZensLiveWorkshop.Content.UI.Components
{
    /// <summary>
    /// A panel that opens popups larger than itself. The window hosting it hands it an <see cref="IPopupHost"/> when the
    /// panel is shown (WorkshopWindow), so the panel never has to look for one up its parents.
    /// </summary>
    internal interface IPopupHostUser
    {
        IPopupHost PopupHost { get; set; }
    }
}
