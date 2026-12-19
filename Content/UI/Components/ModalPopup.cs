using System;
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
        /// <summary>Anchored popups (a dropdown list): the rectangle the content opens under, in UI coordinates; null = centred.</summary>
        private readonly Rectangle? _anchor;

        public ModalPopup(UIElement content)
        {
            Width.Set(0f, 1f);
            Height.Set(0f, 1f);

            _content = content;
            content.HAlign = 0.5f;
            content.VAlign = 0.5f;
            Append(content);
        }

        /// <summary>
        /// An anchored popup (a dropdown's list): the content opens right under <paramref name="anchor"/> (above it when
        /// there is no room below), the backdrop isn't dimmed, and a click on the backdrop (anywhere outside the content)
        /// cancels the content like Escape does (<see cref="TryCancel"/>), so its owner closes the popup.
        /// </summary>
        /// <param name="anchor">The element the list belongs to, from its GetDimensions(): the same UI coordinates as this popup.</param>
        public ModalPopup(UIElement content, Rectangle anchor)
        {
            Width.Set(0f, 1f);
            Height.Set(0f, 1f);

            _content = content;
            _anchor = anchor;
            content.HAlign = 0f;
            content.VAlign = 0f;
            Append(content);

            // Clicks on the content bubble up to here too (UIElement events go up the Parent chain): only the backdrop's own count.
            OnLeftClick += (evt, element) =>
            {
                if (evt.Target != this)
                    return;
                // Content with layers (the two-step automation picker) may close everything on a click outside, where
                // Escape only closes its top layer.
                if (_content is IOutsideClickCancellable outside)
                    outside.CancelFromOutsideClick();
                else
                    TryCancel();
            };
        }

        /// <summary>Anchored popups: places the content once this popup's own dimensions are known.</summary>
        public override void Recalculate()
        {
            base.Recalculate();

            if (_anchor is not Rectangle anchor)
                return;

            CalculatedStyle area = GetInnerDimensions();
            float contentWidth = _content.GetOuterDimensions().Width;
            float contentHeight = _content.GetOuterDimensions().Height;

            float left = Math.Clamp(anchor.X - area.X, 0f, Math.Max(0f, area.Width - contentWidth));
            float top = anchor.Bottom - area.Y;
            if (top + contentHeight > area.Height)
                top = anchor.Y - area.Y - contentHeight;
            top = Math.Clamp(top, 0f, Math.Max(0f, area.Height - contentHeight));

            _content.Left.Set(left, 0f);
            _content.Top.Set(top, 0f);
            _content.Recalculate();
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
            // Anchored popups (dropdown lists) keep the window visible: no dimming.
            if (_anchor == null)
                spriteBatch.Draw(TextureAssets.MagicPixel.Value, GetDimensions().ToRectangle(), BackdropColor);
        }
    }
}
