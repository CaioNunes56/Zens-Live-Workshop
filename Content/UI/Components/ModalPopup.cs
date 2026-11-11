using System.Linq;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria.GameContent;
using Terraria.UI;

namespace ZensLiveWorkshop.Content.UI.Components
{
    /// <summary>
    /// A modal popup: a full-size, dimmed backdrop with the content centred on it. Append it LAST to the element it
    /// should cover; the backdrop then takes every click, hover and scroll over that element, so nothing underneath
    /// can be used until <see cref="Close"/> is called. See the ui-modal-popup pattern (DRAFT).
    /// </summary>
    internal class ModalPopup : UIElement
    {
        private static readonly Color BackdropColor = Color.Black * 0.6f;

        private readonly UIElement _content;

        public ModalPopup(UIElement content)
        {
            Width.Set(0f, 1f);
            Height.Set(0f, 1f);

            _content = content;
            content.HAlign = 0.5f;
            content.VAlign = 0.5f;
            Append(content);
        }

        /// <summary>Removes the popup (backdrop and content) from its parent.</summary>
        public void Close()
        {
            Remove();
        }

        /// <summary>
        /// Cancels the content like its Cancel button would (<see cref="ICancellable"/>); its owner then closes the popup.
        /// False if the content can't be cancelled from outside.
        /// </summary>
        public bool TryCancel()
        {
            if (_content is not ICancellable cancellable)
                return false;

            cancellable.Cancel();
            return true;
        }

        /// <summary>
        /// The popup on top under <paramref name="root"/>: the one drawn last and hit first by the mouse. Children are
        /// searched last-first (later children are on top), and inside a child first (a popup opened from a popup sits
        /// inside or after it). Null when no popup is open.
        /// </summary>
        public static ModalPopup FindTopmost(UIElement root)
        {
            foreach (UIElement child in root.Children.Reverse())
            {
                ModalPopup nested = FindTopmost(child);
                if (nested != null)
                    return nested;

                if (child is ModalPopup popup)
                    return popup;
            }
            return null;
        }

        protected override void DrawSelf(SpriteBatch spriteBatch)
        {
            spriteBatch.Draw(TextureAssets.MagicPixel.Value, GetDimensions().ToRectangle(), BackdropColor);
        }
    }
}
