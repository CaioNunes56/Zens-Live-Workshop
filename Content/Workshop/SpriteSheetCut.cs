using Microsoft.Xna.Framework;
using System;
using System.Collections.Generic;

namespace ZensLiveWorkshop.Content.Workshop
{
    /// <summary>
    /// How the projectile sprite sheet is cut into animation frames: a grid of <see cref="Columns"/> x <see cref="Rows"/>
    /// equal cells. Frames are source rectangles over the one loaded texture, in frame order (left to right, then top
    /// to bottom). When the sheet doesn't divide evenly, the frame size is rounded down and the leftover pixels on the
    /// right/bottom edge are not used.
    /// </summary>
    public sealed class SpriteSheetCut
    {
        public const int MinCells = 1;

        public int SheetWidth { get; }

        public int SheetHeight { get; }

        public int Columns { get; }

        public int Rows { get; }

        public int FrameWidth { get; }

        public int FrameHeight { get; }

        public IReadOnlyList<Rectangle> Frames { get; }

        public int FrameCount => Frames.Count;

        public bool IsAnimated => Frames.Count > 1;

        /// <summary>True when the grid uses every pixel of the sheet (no leftover strip on the right or bottom).</summary>
        public bool DividesEvenly => SheetWidth % Columns == 0 && SheetHeight % Rows == 0;

        private SpriteSheetCut(int sheetWidth, int sheetHeight, int columns, int rows)
        {
            SheetWidth = sheetWidth;
            SheetHeight = sheetHeight;
            Columns = columns;
            Rows = rows;
            FrameWidth = sheetWidth / columns;
            FrameHeight = sheetHeight / rows;

            List<Rectangle> frames = new List<Rectangle>(columns * rows);
            for (int row = 0; row < rows; row++)
            {
                for (int column = 0; column < columns; column++)
                {
                    frames.Add(new Rectangle(column * FrameWidth, row * FrameHeight, FrameWidth, FrameHeight));
                }
            }
            Frames = frames;
        }

        /// <summary>
        /// Cuts a sheet into a columns x rows grid. Columns/rows are clamped to [1, sheet size] so every frame is at
        /// least one pixel.
        /// </summary>
        public static SpriteSheetCut Create(int sheetWidth, int sheetHeight, int columns, int rows)
        {
            int safeWidth = Math.Max(MinCells, sheetWidth);
            int safeHeight = Math.Max(MinCells, sheetHeight);
            return new SpriteSheetCut(
                safeWidth,
                safeHeight,
                Math.Clamp(columns, MinCells, safeWidth),
                Math.Clamp(rows, MinCells, safeHeight));
        }

        /// <summary>A single frame covering the whole sheet (the behaviour before sprite cutting existed).</summary>
        public static SpriteSheetCut Whole(int sheetWidth, int sheetHeight) => Create(sheetWidth, sheetHeight, MinCells, MinCells);
    }
}
