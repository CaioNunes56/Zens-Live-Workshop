using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria.UI;

namespace ZensLiveWorkshop.Content.UI.Components.Layout
{
    /// <summary>Direction of the line drawn by a <see cref="Separator"/>.</summary>
    public enum SeparatorOrientation
    {
        /// <summary>A horizontal line: full width, <see cref="Separator.DefaultThickness"/> pixels high. For <see cref="StackPanel"/>s.</summary>
        Horizontal,

        /// <summary>A vertical line: full height, <see cref="Separator.DefaultThickness"/> pixels wide. For <see cref="Row"/>s.</summary>
        Vertical,
    }

    /// <summary>
    /// Just a separator to space out items, drawn as a gray line.
    /// The size is set in the constructor (not OnInitialize) so <see cref="Row"/> and <see cref="StackPanel"/>
    /// see it as soon as the separator is inserted. Use <see cref="StackPanel.InsertSpace"/> or
    /// <see cref="Row.InsertSpace"/> to get a separator centered in a gap.
    /// </summary>
    internal class Separator : UIElement
    {
        public const float DefaultThickness = 4f;

        public SeparatorOrientation Orientation { get; }

        public Separator(SeparatorOrientation orientation = SeparatorOrientation.Horizontal, float thickness = DefaultThickness)
        {
            Orientation = orientation;

            if (orientation == SeparatorOrientation.Vertical)
            {
                this.WithSize(Dim.Px(thickness), Dim.Fill());
            }
            else
            {
                this.WithSize(Dim.Fill(), Dim.Px(thickness));
            }
        }

        protected override void DrawSelf(SpriteBatch spriteBatch)
        {
            Rectangle separator = GetDimensions().ToRectangle();

            spriteBatch.Draw(Terraria.GameContent.TextureAssets.MagicPixel.Value, separator, Color.DimGray);
        }
    }
}
