using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using System;
using Terraria.UI;

namespace ZensLiveWorkshop.Content.UI.Components
{
    /// <summary>
    /// Draws a texture scaled to fit this element's rectangle (aspect ratio kept, centered).
    /// Unlike UIImage / UIImageButton, the element's size decides the drawn size, so it can be shrunk to fit
    /// small rows. Use OnLeftClick for a clickable icon; <see cref="HoverColor"/> tints it while hovered.
    /// </summary>
    internal class ScaledIcon : UIElement
    {
        private readonly Asset<Texture2D> _texture;

        public Color IdleColor { get; set; } = Color.White;

        public Color HoverColor { get; set; } = Color.White;

        public ScaledIcon(Asset<Texture2D> texture, float size)
        {
            _texture = texture;
            Width.Set(size, 0f);
            Height.Set(size, 0f);
        }

        protected override void DrawSelf(SpriteBatch spriteBatch)
        {
            Texture2D texture = _texture.Value;
            Rectangle area = GetDimensions().ToRectangle();

            if (texture.Width <= 0 || texture.Height <= 0 || area.Width <= 0 || area.Height <= 0)
                return;

            float scale = Math.Min((float)area.Width / texture.Width, (float)area.Height / texture.Height);
            int drawWidth = (int)(texture.Width * scale);
            int drawHeight = (int)(texture.Height * scale);

            Rectangle destination = new Rectangle(
                area.X + ((area.Width - drawWidth) / 2),
                area.Y + ((area.Height - drawHeight) / 2),
                drawWidth,
                drawHeight);

            spriteBatch.Draw(texture, destination, IsMouseHovering ? HoverColor : IdleColor);
        }
    }
}
