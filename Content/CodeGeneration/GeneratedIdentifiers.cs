using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;

namespace ZensLiveWorkshop.Content.CodeGeneration
{
    /// <summary>
    /// Turns the user's text and folders into the C# names the generated mod code uses: the item's class name (from the
    /// weapon's Name) and the namespace (from the output folder). Pure string code, no tModLoader API.
    /// </summary>
    internal static class GeneratedIdentifiers
    {
        /// <summary>Name of the folder tModLoader builds mods from; the mod's own folder is directly inside it.</summary>
        public const string ModSourcesFolderName = "ModSources";

        /// <summary>Put in front of a class name that would start with a digit (C# identifiers can't).</summary>
        public const string LeadingDigitPrefix = "Weapon";

        /// <summary>The namespace segment used for a folder whose name has no usable character at all.</summary>
        public const string EmptySegmentName = "Generated";

        /// <summary>Dropped from a class name without starting a new word ("it's" -> "Its").</summary>
        private const char WordApostrophe = '\'';

        /// <summary>
        /// A PascalCase C# class name from free text: words are split at anything that isn't an ASCII letter or digit, the
        /// first letter of each word is made upper case and the rest is KEPT as typed ("MyWeapon" -> "MyWeapon", accents and
        /// apostrophes dropped inside a word ("Épée" -> "Epee", "it's" -> "Its"),
        /// "sword of doom" -> "SwordOfDoom", "laser-2" -> "Laser2"). ASCII only, because the class name is also the
        /// texture's file and asset name. A name starting with a digit gets <see cref="LeadingDigitPrefix"/>; text with no
        /// letter or digit at all gives <paramref name="fallback"/>. C# keywords are all lower case, so a result that starts
        /// with an upper-case letter is never one.
        /// </summary>
        public static string ToClassName(string text, string fallback)
        {
            StringBuilder name = new StringBuilder();
            bool startOfWord = true;
            // Decomposed, an accented letter is its base letter + a combining mark ("é" -> "e" + U+0301): the mark is
            // dropped, so "Épée" becomes "Epee" instead of losing the letters.
            foreach (char c in (text ?? string.Empty).Normalize(NormalizationForm.FormD))
            {
                // Inside a word: accents and apostrophes ("it's" -> "Its").
                if (CharUnicodeInfo.GetUnicodeCategory(c) == UnicodeCategory.NonSpacingMark || c == WordApostrophe)
                    continue;

                if (!char.IsAsciiLetterOrDigit(c))
                {
                    startOfWord = true;
                    continue;
                }

                name.Append(startOfWord ? char.ToUpperInvariant(c) : c);
                startOfWord = false;
            }

            if (name.Length == 0)
                return fallback;
            if (char.IsAsciiDigit(name[0]))
                name.Insert(0, LeadingDigitPrefix);
            return name.ToString();
        }

        /// <summary>
        /// The namespace for files written into <paramref name="outputFolder"/>, following tModLoader's rule that a
        /// class's namespace is its folder path inside ModSources (the first segment is the mod's name): the default
        /// ModItem / ModProjectile <c>Texture</c> is that path + the class name, so the PNG next to the .cs is found only
        /// when they match. ".../ModSources/MyMod/Content/Items" -> "MyMod.Content.Items".
        /// <para>
        /// A folder outside ModSources (the mod can't be built from there) gets its own folder name as the namespace, and
        /// a folder name that isn't a valid identifier is cleaned up (the namespace then no longer matches the folder, so
        /// textures won't load): both cases set <paramref name="warning"/> (null otherwise).
        /// </para>
        /// </summary>
        public static string NamespaceForFolder(string outputFolder, out string warning)
        {
            warning = null;
            string fullPath = Path.GetFullPath(outputFolder ?? string.Empty).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
            string[] parts = SplitFolder(outputFolder);

            int modSources = Array.FindLastIndex(parts, part => string.Equals(part, ModSourcesFolderName, StringComparison.OrdinalIgnoreCase));
            List<string> folders;
            if (modSources >= 0 && modSources < parts.Length - 1)
            {
                folders = parts.Skip(modSources + 1).ToList();
            }
            else
            {
                folders = new List<string> { parts.Length > 0 ? parts[^1] : EmptySegmentName };
                warning = $"The output folder \"{fullPath}\" isn't inside a mod in {ModSourcesFolderName}: the namespace is just its name, and tModLoader can't build it from there.";
            }

            List<string> segments = new List<string>(folders.Count);
            foreach (string folder in folders)
            {
                string segment = ToNamespaceSegment(folder);
                if (segment != folder)
                    warning ??= $"The folder name \"{folder}\" isn't a valid C# namespace part: it is written as \"{segment}\", so the generated textures' paths won't match the folder.";
                segments.Add(segment);
            }
            return string.Join(".", segments);
        }

        /// <summary>
        /// Where <paramref name="outputFolder"/> is inside ModSources, starting with the mod's name
        /// ("MyMod/Content/Items"), for showing the user where the export goes; null when the folder isn't inside a mod
        /// in ModSources (or is ModSources itself). Same folder split as <see cref="NamespaceForFolder"/>.
        /// </summary>
        public static string PathInsideModSources(string outputFolder)
        {
            if (string.IsNullOrEmpty(outputFolder))
                return null;

            string[] parts = SplitFolder(outputFolder);
            int modSources = Array.FindLastIndex(parts, part => string.Equals(part, ModSourcesFolderName, StringComparison.OrdinalIgnoreCase));
            if (modSources < 0 || modSources >= parts.Length - 1)
                return null;
            return string.Join("/", parts.Skip(modSources + 1));
        }

        private static string[] SplitFolder(string folder)
        {
            string fullPath = Path.GetFullPath(folder ?? string.Empty).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
            return fullPath.Split(new[] { Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar }, StringSplitOptions.RemoveEmptyEntries);
        }

        /// <summary>A folder name as a namespace part: ASCII letters, digits and '_' kept, anything else dropped, '_' before a leading digit.</summary>
        private static string ToNamespaceSegment(string folder)
        {
            StringBuilder segment = new StringBuilder();
            foreach (char c in folder)
            {
                if (char.IsAsciiLetterOrDigit(c) || c == '_')
                    segment.Append(c);
            }

            if (segment.Length == 0)
                return EmptySegmentName;
            if (char.IsAsciiDigit(segment[0]))
                segment.Insert(0, '_');
            return segment.ToString();
        }
    }
}
