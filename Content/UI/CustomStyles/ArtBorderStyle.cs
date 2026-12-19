using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using Terraria.GameContent;
using Terraria.ModLoader;

namespace ZensLiveWorkshop.Content.UI.CustomStyles
{
    /// <summary>
    /// A hand-drawn box border from one strip image (Content/Assets/CustomBorders): the TOP-LEFT corner, a LEFT side
    /// piece and a TOP side piece, each with its outer edge up / left. The other three corners and sides are the same
    /// pieces mirrored; the sides repeat their piece along the edge (the last one cut short), so details stay as drawn.
    /// Everything is drawn at <see cref="Scale"/> with whole-pixel sizes. <see cref="Draw"/> is the one way to draw it:
    /// <see cref="ArtBorderPanel"/> (a UIPanel look) and GroupBox use it.
    /// </summary>
    public sealed class ArtBorderStyle
    {
        /// <summary>
        /// The user's first border, Content/Assets/CustomBorders/TestBorder.png (56 x 24): corner x 0-22, left side
        /// x 23-34 (12 wide, repeats down), top side x 35-55 (12 tall, repeats across); the band is 12 px thick.
        /// Drawn at half size, as the user's first draft intended (a 6 px thick border).
        /// </summary>
        public static readonly ArtBorderStyle Test = new ArtBorderStyle(
            "ZensLiveWorkshop/Content/Assets/CustomBorders/TestBorder",
            corner: new Rectangle(0, 0, 23, 23),
            leftSide: new Rectangle(23, 0, 12, 24),
            topSide: new Rectangle(35, 0, 21, 12),
            scale: 0.5f);

        /// <summary>The style the workshop's boxes use while the custom borders are being tried out.</summary>
        public static ArtBorderStyle Current => Test;

        private readonly string _texturePath;
        private Asset<Texture2D> _texture;

        /// <summary>The top-left corner, in image pixels.</summary>
        public Rectangle Corner { get; }

        /// <summary>The left side's piece (its width is the band's thickness), repeated downwards.</summary>
        public Rectangle LeftSide { get; }

        /// <summary>The top side's piece (its height is the band's thickness), repeated across.</summary>
        public Rectangle TopSide { get; }

        /// <summary>Screen pixels per image pixel.</summary>
        public float Scale { get; }

        /// <summary>
        /// The band's thickness on screen: content inside the box must be inset at least this much (both GroupBox's and
        /// UIPanel's default paddings are).
        /// </summary>
        public int Thickness => ToScreen(Math.Max(LeftSide.Width, TopSide.Height));

        public ArtBorderStyle(string texturePath, Rectangle corner, Rectangle leftSide, Rectangle topSide, float scale)
        {
            _texturePath = texturePath;
            Corner = corner;
            LeftSide = leftSide;
            TopSide = topSide;
            Scale = scale;
        }

        /// <summary>
        /// Draws a solid <paramref name="fill"/> (skipped when transparent) inside the band, then the border around
        /// <paramref name="area"/>. The owner should draw with SamplerState.PointClamp (OverrideSamplerState) for crisp
        /// pixels.
        /// </summary>
        public void Draw(SpriteBatch spriteBatch, Rectangle area, Color fill)
        {
            int corner = ToScreen(Corner.Width);
            int left = ToScreen(LeftSide.Width);
            int top = ToScreen(TopSide.Height);

            if (fill.A > 0)
            {
                // Under the band's inner line, so no gap shows; never outside its outer edge.
                int inset = Math.Max(0, Math.Min(left, top) - 1);
                spriteBatch.Draw(TextureAssets.MagicPixel.Value, Inset(area, inset), fill);
            }

            Texture2D texture = Texture;
            if (texture == null || area.Width < 2 * corner || area.Height < 2 * corner)
                return;

            int right = area.Right - corner;
            int bottom = area.Bottom - corner;

            DrawPiece(spriteBatch, texture, new Rectangle(area.X, area.Y, corner, corner), Corner, SpriteEffects.None);
            DrawPiece(spriteBatch, texture, new Rectangle(right, area.Y, corner, corner), Corner, SpriteEffects.FlipHorizontally);
            DrawPiece(spriteBatch, texture, new Rectangle(area.X, bottom, corner, corner), Corner, SpriteEffects.FlipVertically);
            DrawPiece(spriteBatch, texture, new Rectangle(right, bottom, corner, corner), Corner,
                SpriteEffects.FlipHorizontally | SpriteEffects.FlipVertically);

            // Sides between the corners: top / bottom across, left / right down.
            int across = area.Width - (2 * corner);
            int down = area.Height - (2 * corner);
            DrawRepeated(spriteBatch, texture, TopSide, area.X + corner, area.Y, across, top, true, SpriteEffects.None);
            DrawRepeated(spriteBatch, texture, TopSide, area.X + corner, area.Bottom - top, across, top, true, SpriteEffects.FlipVertically);
            DrawRepeated(spriteBatch, texture, LeftSide, area.X, area.Y + corner, down, left, false, SpriteEffects.None);
            DrawRepeated(spriteBatch, texture, LeftSide, area.Right - left, area.Y + corner, down, left, false, SpriteEffects.FlipHorizontally);
        }

        private Texture2D Texture
        {
            get
            {
                _texture ??= ModContent.Request<Texture2D>(_texturePath, AssetRequestMode.ImmediateLoad);
                return _texture.IsLoaded ? _texture.Value : null;
            }
        }

        private int ToScreen(int imagePixels) => Math.Max(1, (int)Math.Round(imagePixels * Scale));

        private static Rectangle Inset(Rectangle area, int by) =>
            new Rectangle(area.X + by, area.Y + by, Math.Max(0, area.Width - (2 * by)), Math.Max(0, area.Height - (2 * by)));

        /// <summary>
        /// The piece one after another along the edge; the last copy shows only the part that fits (cut from the piece's
        /// start, mirrored or not, so a flipped side is cut at the same end as its unflipped twin).
        /// </summary>
        private void DrawRepeated(SpriteBatch spriteBatch, Texture2D texture, Rectangle piece, int x, int y, int length,
            int thickness, bool horizontal, SpriteEffects effects)
        {
            int pieceLength = horizontal ? piece.Width : piece.Height;
            int step = ToScreen(pieceLength);
            for (int done = 0; done < length; done += step)
            {
                int screenLength = Math.Min(step, length - done);
                int sourceLength = Math.Max(1, Math.Min(pieceLength, (int)Math.Round(screenLength / Scale)));
                Rectangle source;
                Rectangle destination;
                if (horizontal)
                {
                    source = new Rectangle(piece.X, piece.Y, sourceLength, piece.Height);
                    destination = new Rectangle(x + done, y, screenLength, thickness);
                }
                else
                {
                    source = new Rectangle(piece.X, piece.Y, piece.Width, sourceLength);
                    destination = new Rectangle(x, y + done, thickness, screenLength);
                }

                DrawPiece(spriteBatch, texture, destination, source, effects);
            }
        }

        private static void DrawPiece(SpriteBatch spriteBatch, Texture2D texture, Rectangle destination, Rectangle source, SpriteEffects effects)
        {
            spriteBatch.Draw(texture, destination, source, Color.White, 0f, Vector2.Zero, effects, 0f);
        }
    }
}
