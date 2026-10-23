using Terraria.UI;

namespace ZensLiveWorkshop.Content.UI.Components
{
    /// <summary>
    /// Something that can show a modal popup over a large area (WorkshopWindow), for elements that are too small to
    /// host one themselves, e.g. a block's options inside the block config menu opening the sprite picker.
    /// Popups stack: the newest is on top and takes the mouse.
    /// </summary>
    public interface IPopupHost
    {
        /// <summary>Shows <paramref name="content"/> centred on a dimmed backdrop, above everything else (ModalPopup).</summary>
        void ShowPopup(UIElement content);

        /// <summary>Removes the popup showing <paramref name="content"/>. Does nothing if it isn't shown.</summary>
        void ClosePopup(UIElement content);
    }
}
