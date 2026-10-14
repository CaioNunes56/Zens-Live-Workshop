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

        public ModalPopup(UIElement content)
        {
            Width.Set(0f, 1f);
            Height.Set(0f, 1f);

            content.HAlign = 0.5f;
            content.VAlign = 0.5f;
            Append(content);
        }

        /// <summary>Removes the popup (backdrop and content) from its parent.</summary>
        public void Close()
        {
            Remove();
        }

        protected override void DrawSelf(SpriteBatch spriteBatch)
        {
            spriteBatch.Draw(TextureAssets.MagicPixel.Value, GetDimensions().ToRectangle(), BackdropColor);
        }
    }
}
