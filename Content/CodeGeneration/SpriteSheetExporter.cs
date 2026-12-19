using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using System;
using System.IO;
using Terraria.Utilities;
using ZensLiveWorkshop.Content.Workshop;

namespace ZensLiveWorkshop.Content.CodeGeneration
{
    /// <summary>
    /// Writes an animated sprite the way Terraria expects projectile sheets: a vertical strip, frame 0 at the top,
    /// one frame per row (Main.projFrames / Projectile.frame). Works on raw RGBA bytes on the CPU, like tModLoader's
    /// own icon export (Texture2D.TextureDataFromStreamEXT + PlatformUtilities.SavePng). See the texture-file-io
    /// pattern (DRAFT).
    /// </summary>
    internal static class SpriteSheetExporter
    {
        private const int BytesPerPixel = 4;

        /// <summary>
        /// Re-packs the frames of <paramref name="cut"/> (taken from the PNG at <paramref name="sourcePath"/>) top to
        /// bottom into a new PNG at <paramref name="destinationPath"/>, in frame order.
        /// </summary>
        public static void WriteVerticalStrip(string sourcePath, string destinationPath, SpriteSheetCut cut)
        {
            int sheetWidth;
            int sheetHeight;
            byte[] sheetPixels;
            using (FileStream source = File.OpenRead(sourcePath))
            {
                Texture2D.TextureDataFromStreamEXT(source, out sheetWidth, out sheetHeight, out sheetPixels);
            }

            if (sheetWidth != cut.SheetWidth || sheetHeight != cut.SheetHeight)
                throw new InvalidOperationException($"The sprite changed size since it was cut ({cut.SheetWidth}x{cut.SheetHeight} -> {sheetWidth}x{sheetHeight}). Cut it again.");

            int frameWidth = cut.FrameWidth;
            int frameHeight = cut.FrameHeight;
            int stripHeight = frameHeight * cut.FrameCount;
            int rowBytes = frameWidth * BytesPerPixel;
            byte[] stripPixels = new byte[frameWidth * stripHeight * BytesPerPixel];

            for (int frameIndex = 0; frameIndex < cut.FrameCount; frameIndex++)
            {
                Rectangle frame = cut.Frames[frameIndex];
                for (int y = 0; y < frameHeight; y++)
                {
                    int sourceOffset = (((frame.Y + y) * sheetWidth) + frame.X) * BytesPerPixel;
                    int destinationOffset = ((frameIndex * frameHeight) + y) * rowBytes;
                    Buffer.BlockCopy(sheetPixels, sourceOffset, stripPixels, destinationOffset, rowBytes);
                }
            }

            using FileStream destination = File.Create(destinationPath);
            PlatformUtilities.SavePng(destination, frameWidth, stripHeight, frameWidth, stripHeight, stripPixels);
        }
    }
}
