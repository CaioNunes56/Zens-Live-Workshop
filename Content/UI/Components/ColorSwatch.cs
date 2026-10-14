using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria.GameContent;
using Terraria.UI;

namespace ZensLiveWorkshop.Content.UI.Components
{
    /// <summary>A clickable colour square (subscribe to OnLeftClick). A frame is drawn around it when selected or hovered.</summary>
    internal class ColorSwatch : UIElement
    {
        private const int FrameThickness = 2;
        private static readonly Color SelectedFrameColor = Color.White;
        private static readonly Color HoverFrameColor = Color.Gray;

        public Color SwatchColor { get; }

        public bool Selected { get; set; }

        public ColorSwatch(Color color, float size)
        {
            SwatchColor = color;
            Width.Set(size, 0f);
            Height.Set(size, 0f);
        }

        protected override void DrawSelf(SpriteBatch spriteBatch)
        {
            Rectangle area = GetDimensions().ToRectangle();

            if (Selected || IsMouseHovering)
            {
                Rectangle frame = area;
                frame.Inflate(FrameThickness, FrameThickness);
                spriteBatch.Draw(TextureAssets.MagicPixel.Value, frame, Selected ? SelectedFrameColor : HoverFrameColor);
            }

            spriteBatch.Draw(TextureAssets.MagicPixel.Value, area, SwatchColor);
        }
    }
}
