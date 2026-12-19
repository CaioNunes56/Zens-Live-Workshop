using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using System;
using Terraria.GameContent.UI.Elements;
using Terraria.UI;

namespace ZensLiveWorkshop.Content.UI.SpritePicker
{
    /// <summary>
    /// A sprite sheet drawn from this element's top-left corner (plus <see cref="SheetInset"/>) at its natural size, or
    /// at x<see cref="UpscaleFactor"/> when the sheet is small enough for the doubled sheet to fit the strip's height
    /// (so 16 px sprites aren't dots); whatever doesn't fit is cropped by the draw call's source rectangle, never scaled
    /// down (the cutter is the viewer that shows the whole sheet). A null texture shows <see cref="UnreadableText"/>
    /// instead. The row's recogniser: "is this the file I mean?" (Plans/SpriteSelectionMenu.md, ui-texture-fit-overlay).
    /// </summary>
    internal class SheetPreviewStrip : UIElement
    {
        /// <summary>Space between the strip's edges and the sheet, in pixels.</summary>
        public const int SheetInset = 8;
        /// <summary>Whole-number upscale for sheets whose doubled height still fits the strip; everything else is 1:1.</summary>
        public const int UpscaleFactor = 2;
        private const float UnreadableTextScale = 0.85f;
        private const string UnreadableText = "Can't read this image";
        private static readonly Color UnreadableTextColor = Color.Gray;

        private readonly Texture2D _texture;

        /// <param name="texture">The sheet, shared through PreviewTextureCache (not owned, never disposed here); null = unreadable.</param>
        public SheetPreviewStrip(Texture2D texture)
        {
            _texture = texture;
            // Pixel art: no smoothing at x2 (same UNVERIFIED note as SpriteSheetView; irrelevant at 1:1).
            OverrideSamplerState = SamplerState.PointClamp;

            if (texture == null)
            {
                UIText message = new UIText(UnreadableText, UnreadableTextScale).WithLeft(Dim.Px(SheetInset)).WithVAlign(0.5f);
                message.TextColor = UnreadableTextColor;
                message.IgnoresMouseInteraction = true;
                Append(message);
            }
        }

        protected override void DrawSelf(SpriteBatch spriteBatch)
        {
            if (_texture == null)
                return;

            Rectangle area = GetInnerDimensions().ToRectangle();
            int availableWidth = area.Width - (2 * SheetInset);
            int availableHeight = area.Height - (2 * SheetInset);
            if (availableWidth <= 0 || availableHeight <= 0)
                return;

            int scale = _texture.Height * UpscaleFactor <= availableHeight ? UpscaleFactor : 1;
            // The visible part, in source pixels, then back to screen pixels so every source pixel is a scale x scale block.
            int sourceWidth = Math.Min(_texture.Width, availableWidth / scale);
            int sourceHeight = Math.Min(_texture.Height, availableHeight / scale);
            if (sourceWidth <= 0 || sourceHeight <= 0)
                return;

            Rectangle source = new Rectangle(0, 0, sourceWidth, sourceHeight);
            Rectangle destination = new Rectangle(area.X + SheetInset, area.Y + SheetInset, sourceWidth * scale, sourceHeight * scale);
            spriteBatch.Draw(_texture, destination, source, Color.White);
        }
    }
}
