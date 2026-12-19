using System.IO;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;

namespace ZensLiveWorkshop.Content.CodeGeneration
{
    /// <summary>
    /// Writes one of this mod's own textures (e.g. RuntimeItem.png) to disk as a normal PNG, for the generated mod.
    /// When tModLoader builds a mod it converts every .png into a ".rawimg" file inside the .tmod
    /// (Core/ContentConverters.Convert), so the bytes are turned back into a PNG with ImageIO.RawToPng, the same
    /// converter tModLoader uses to extract a mod (ContentConverters.Reverse). See the mod-asset-export pattern (DRAFT).
    /// </summary>
    internal static class ModAssetExporter
    {
        private const string RawImageExtension = ".rawimg";
        private const string PngExtension = ".png";

        /// <summary>
        /// Saves the texture at <paramref name="texture"/> (an asset path such as ModItem.Texture or
        /// ModTexturedType.Texture: "&lt;ModName&gt;/&lt;path without extension&gt;") from <paramref name="mod"/> as a PNG
        /// at <paramref name="destinationPath"/>. Returns false (and writes nothing) when the texture isn't in the mod file.
        /// </summary>
        public static bool WriteTextureAsPng(Mod mod, string texture, string destinationPath)
        {
            // Files in the .tmod are named without the mod name.
            string pathInMod = texture.Substring(mod.Name.Length + 1);

            byte[] rawImage = mod.GetFileBytes(pathInMod + RawImageExtension);
            if (rawImage != null)
            {
                using MemoryStream source = new MemoryStream(rawImage);
                using FileStream destination = File.Create(destinationPath);
                ImageIO.RawToPng(source, destination);
                return true;
            }

            // icon.png and images ImageIO couldn't convert stay as plain PNGs in the .tmod.
            byte[] png = mod.GetFileBytes(pathInMod + PngExtension);
            if (png != null)
            {
                File.WriteAllBytes(destinationPath, png);
                return true;
            }

            return false;
        }
    }
}
