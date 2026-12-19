using Microsoft.Xna.Framework;
using System;

namespace ZensLiveWorkshop.Content.UI.Components
{
    /// <summary>
    /// Fits an image of a given size into an area, keeping its aspect ratio and centring it. When the image is smaller
    /// than the area it is scaled up by a whole number only, so pixel art stays crisp (every source pixel becomes an
    /// N x N block). See the ui-texture-fit-overlay pattern (DRAFT).
    /// </summary>
    internal static class TextureFit
    {
        /// <summary>Returns the destination rectangle and the scale used (destination px per source px).</summary>
        public static Rectangle FitInto(Rectangle area, int imageWidth, int imageHeight, out float scale)
        {
            scale = 0f;
            if (imageWidth <= 0 || imageHeight <= 0 || area.Width <= 0 || area.Height <= 0)
                return new Rectangle(area.Center.X, area.Center.Y, 0, 0);

            float fitScale = Math.Min((float)area.Width / imageWidth, (float)area.Height / imageHeight);
            scale = fitScale >= 1f ? MathF.Floor(fitScale) : fitScale;

            int width = (int)(imageWidth * scale);
            int height = (int)(imageHeight * scale);
            return new Rectangle(area.X + ((area.Width - width) / 2), area.Y + ((area.Height - height) / 2), width, height);
        }
    }
}
