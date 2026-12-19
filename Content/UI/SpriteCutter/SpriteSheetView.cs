using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria.GameContent;
using Terraria.UI;
using ZensLiveWorkshop.Content.UI.Components;
using ZensLiveWorkshop.Content.Workshop;

namespace ZensLiveWorkshop.Content.UI.SpriteCutter
{
    /// <summary>
    /// Draws the whole sprite sheet scaled to fit (nearest-neighbour) with the cut grid on top. Pixels the grid doesn't
    /// use (sheet not divisible) are tinted.
    /// </summary>
    internal class SpriteSheetView : UIElement
    {
        private const int GridLineThickness = 1;
        private static readonly Color BackdropColor = Color.Black * 0.5f;
        private static readonly Color GridColor = Color.Yellow * 0.9f;
        private static readonly Color UnusedAreaColor = Color.Red * 0.35f;

        private readonly Texture2D _texture;

        public SpriteSheetCut Cut { get; set; }

        public SpriteSheetView(Texture2D texture)
        {
            _texture = texture;
            // Pixel art: no smoothing when scaled up. UNVERIFIED that UIElement.Draw applies this to DrawSelf (vanilla field).
            OverrideSamplerState = SamplerState.PointClamp;
        }

        protected override void DrawSelf(SpriteBatch spriteBatch)
        {
            Rectangle area = GetInnerDimensions().ToRectangle();
            Texture2D pixel = TextureAssets.MagicPixel.Value;

            spriteBatch.Draw(pixel, area, BackdropColor);

            Rectangle sheet = TextureFit.FitInto(area, _texture.Width, _texture.Height, out float scale);
            spriteBatch.Draw(_texture, sheet, Color.White);

            if (Cut == null || scale <= 0f)
                return;

            int usedWidth = (int)(Cut.Columns * Cut.FrameWidth * scale);
            int usedHeight = (int)(Cut.Rows * Cut.FrameHeight * scale);

            // Leftover strips the grid doesn't cover.
            if (usedWidth < sheet.Width)
                spriteBatch.Draw(pixel, new Rectangle(sheet.X + usedWidth, sheet.Y, sheet.Width - usedWidth, sheet.Height), UnusedAreaColor);
            if (usedHeight < sheet.Height)
                spriteBatch.Draw(pixel, new Rectangle(sheet.X, sheet.Y + usedHeight, usedWidth, sheet.Height - usedHeight), UnusedAreaColor);

            // Vertical lines (including the outer edges of the used area).
            for (int column = 0; column <= Cut.Columns; column++)
            {
                int x = sheet.X + (int)(column * Cut.FrameWidth * scale);
                spriteBatch.Draw(pixel, new Rectangle(x, sheet.Y, GridLineThickness, usedHeight), GridColor);
            }

            // Horizontal lines.
            for (int row = 0; row <= Cut.Rows; row++)
            {
                int y = sheet.Y + (int)(row * Cut.FrameHeight * scale);
                spriteBatch.Draw(pixel, new Rectangle(sheet.X, y, usedWidth, GridLineThickness), GridColor);
            }
        }
    }
}
