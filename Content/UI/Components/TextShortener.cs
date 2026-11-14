using ReLogic.Graphics;
using Terraria.GameContent;

namespace ZensLiveWorkshop.Content.UI.Components
{
    /// <summary>
    /// Fits a text into a width by cutting its end and adding "...": a UIText never shrinks or wraps by itself, it grows
    /// past its column. Measured with the font UIText draws with (FontAssets.MouseText) at the text's scale.
    /// </summary>
    internal static class TextShortener
    {
        public const string Ellipsis = "...";

        /// <summary>How wide <paramref name="text"/> draws at <paramref name="scale"/> (UIText's font), in pixels.</summary>
        public static float Width(string text, float scale) => FontAssets.MouseText.Value.MeasureString(text ?? string.Empty).X * scale;

        /// <summary>
        /// How wide <paramref name="text"/> draws in a <c>large: true</c> UIText at <paramref name="scale"/>: the big font
        /// (FontAssets.DeathText, which tModLoader's UIAutoScaleTextTextPanel also uses for large text), in pixels.
        /// </summary>
        public static float LargeWidth(string text, float scale) => FontAssets.DeathText.Value.MeasureString(text ?? string.Empty).X * scale;

        /// <summary><paramref name="text"/> as is when it fits <paramref name="width"/> at <paramref name="scale"/>, else cut with "...".</summary>
        public static string Shorten(string text, float width, float scale)
        {
            text ??= string.Empty;
            DynamicSpriteFont font = FontAssets.MouseText.Value;
            if (font.MeasureString(text).X * scale <= width)
                return text;

            string shortened = text;
            while (shortened.Length > 1 && font.MeasureString(shortened + Ellipsis).X * scale > width)
            {
                shortened = shortened.Substring(0, shortened.Length - 1);
            }
            return shortened.TrimEnd() + Ellipsis;
        }
    }
}
