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

        /// <summary>
        /// Shows <paramref name="content"/> under <paramref name="anchor"/> (a dropdown's list), above everything else, without
        /// dimming; a click outside it cancels it (<see cref="ICancellable"/>, so content should implement it), like Escape.
        /// </summary>
        /// <param name="anchor">The opening element's GetDimensions() rectangle (UI coordinates).</param>
        void ShowPopupAt(UIElement content, Microsoft.Xna.Framework.Rectangle anchor);

        /// <summary>Removes the popup showing <paramref name="content"/>. Does nothing if it isn't shown.</summary>
        void ClosePopup(UIElement content);
    }
}
