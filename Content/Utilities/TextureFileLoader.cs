using Microsoft.Xna.Framework.Graphics;
using System.IO;
using Terraria;

namespace ZensLiveWorkshop.Content.Utilities
{
    /// <summary>
    /// Loads an image file from disk (e.g. a PNG in the workshop input folder) into a new Texture2D, the way the sprite
    /// selection cards always did. The caller owns the texture and should Dispose it when it is no longer drawn.
    /// See the texture-file-io pattern (DRAFT).
    /// </summary>
    internal static class TextureFileLoader
    {
        public static Texture2D Load(string path)
        {
            using FileStream stream = new FileStream(path, FileMode.Open, FileAccess.Read);
            return Texture2D.FromStream(Main.instance.GraphicsDevice, stream);
        }
    }
}
