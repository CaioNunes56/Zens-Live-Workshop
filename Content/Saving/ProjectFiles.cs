using Newtonsoft.Json.Linq;
using System;
using System.Buffers.Binary;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;

namespace ZensLiveWorkshop.Content.Saving
{
    /// <summary>
    /// The user's files in a project (Plans/ProjectSaveLoad.md, decision 3): on save every referenced file is copied into
    /// the project's Files folder (once per content: SHA-256), and the files section records the copy and the original
    /// path; on open the original wins while it exists, else the copy is used, else the file is gone (reported). Also the
    /// atomic file write every project file goes through, and the PNG size check. Plain System.IO, no tModLoader API.
    /// </summary>
    internal static class ProjectFiles
    {
        /// <summary>"Star-2.png" when another file called Star.png is already in the project.</summary>
        private const string DuplicateNameSeparator = "-";
        private const int FirstDuplicateNumber = 2;

        /// <summary>Hashes by path, reused while the file's length and write time stay the same (autosave re-checks every file).</summary>
        private static readonly Dictionary<string, (long Length, DateTime WrittenUtc, string Hash)> HashCache = new(StringComparer.OrdinalIgnoreCase);

        private static readonly UTF8Encoding Utf8WithoutBom = new(encoderShouldEmitUTF8Identifier: false);

        // ---------------------------------------------------------------- open

        /// <summary>Reads the files section into <paramref name="resolver"/>, resolving each file (see the class summary) and reporting the ones not found where saved.</summary>
        public static void Resolve(JObject filesSection, string projectFolder, FileResolver resolver, LoadReport report)
        {
            if (filesSection == null)
                return;

            foreach (JProperty property in filesSection.Properties())
            {
                JObject entry = property.Value as JObject;
                string original = ProjectJson.String(entry?[ProjectKeys.FileOriginal]);
                string copy = ProjectJson.String(entry?[ProjectKeys.FileCopy]);
                string copyPath = CopyPath(projectFolder, copy);
                string name = FileResolver.FileNameOf(original ?? copy);

                if (!string.IsNullOrEmpty(original) && File.Exists(original))
                {
                    resolver.Add(property.Name, original, original);
                }
                else if (copyPath != null && File.Exists(copyPath))
                {
                    resolver.Add(property.Name, copyPath, original);
                    report.Add($"{name} isn't where it was ({original}): the project's copy is used.");
                }
                else
                {
                    resolver.Add(property.Name, null, original);
                    report.Add($"{name} is missing (it was at {original}) and the project has no copy of it.");
                }
            }
        }

        // ---------------------------------------------------------------- save

        /// <summary>
        /// Copies every file of <paramref name="table"/> into the project's Files folder (when its content isn't there yet)
        /// and returns the files section. <paramref name="originalsOfCopies"/>: for a file the workshop uses from the
        /// project's copy (its original was gone when it was opened), the original path to keep recording. Copies no file
        /// refers to any more are deleted. Throws on IO errors (the caller reports a failed save).
        /// </summary>
        public static JObject Store(string projectFolder, FileIdTable table, IReadOnlyDictionary<string, string> originalsOfCopies)
        {
            string filesFolder = Path.Combine(projectFolder, ProjectKeys.FilesFolderName);
            JObject section = new JObject();
            HashSet<string> kept = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            foreach ((string id, string path) in table.Entries)
            {
                bool isCopy = IsInside(path, filesFolder);
                // A copy in use (this project's, or the one "Save a copy" started from) keeps recording the true original.
                string original = originalsOfCopies != null && originalsOfCopies.TryGetValue(path, out string known) ? known : path;
                JObject entry = new JObject();

                if (File.Exists(path))
                {
                    string hash = HashOf(path);
                    string copyPath = isCopy ? path : CopyInto(filesFolder, path, hash);
                    kept.Add(Path.GetFullPath(copyPath));
                    entry[ProjectKeys.FileCopy] = RelativeCopyPath(copyPath);
                    entry[ProjectKeys.FileOriginal] = original;
                    entry[ProjectKeys.FileHash] = hash;
                }
                else
                {
                    entry[ProjectKeys.FileOriginal] = original;
                }
                section[id] = entry;
            }

            if (Directory.Exists(filesFolder))
            {
                foreach (string file in Directory.GetFiles(filesFolder).Where(file => !kept.Contains(Path.GetFullPath(file))))
                {
                    File.Delete(file);
                }
            }
            return section;
        }

        /// <summary>The copy of <paramref name="source"/> in <paramref name="filesFolder"/>: an existing one with the same content, else a new one under its name (numbered when taken).</summary>
        private static string CopyInto(string filesFolder, string source, string hash)
        {
            Directory.CreateDirectory(filesFolder);
            string name = Path.GetFileNameWithoutExtension(source);
            string extension = Path.GetExtension(source);
            for (int number = FirstDuplicateNumber - 1; ; number++)
            {
                string candidateName = number < FirstDuplicateNumber ? name + extension : name + DuplicateNameSeparator + number + extension;
                string candidate = Path.Combine(filesFolder, candidateName);
                if (!File.Exists(candidate))
                {
                    File.Copy(source, candidate);
                    return candidate;
                }
                if (HashOf(candidate) == hash)
                    return candidate;
            }
        }

        /// <summary>The files section's "copy" ("Files/Star.png", always with "/") as a full path in this system's form; null without both.</summary>
        public static string CopyPath(string projectFolder, string copy) =>
            projectFolder != null && !string.IsNullOrEmpty(copy)
                ? Path.GetFullPath(Path.Combine(projectFolder, copy.Replace(CopySeparator, Path.DirectorySeparatorChar)))
                : null;

        /// <summary>The separator the files section writes in copy paths, whatever the system.</summary>
        private const char CopySeparator = '/';

        private static string RelativeCopyPath(string copyPath) => ProjectKeys.FilesFolderName + CopySeparator + Path.GetFileName(copyPath);

        private static bool IsInside(string path, string folder)
        {
            string fullFolder = Path.TrimEndingDirectorySeparator(Path.GetFullPath(folder)) + Path.DirectorySeparatorChar;
            return Path.GetFullPath(path).StartsWith(fullFolder, StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>SHA-256 of the file, lower-case hex.</summary>
        public static string HashOf(string path)
        {
            FileInfo info = new FileInfo(path);
            if (HashCache.TryGetValue(info.FullName, out var cached) && cached.Length == info.Length && cached.WrittenUtc == info.LastWriteTimeUtc)
                return cached.Hash;

            string hash;
            using (FileStream stream = File.OpenRead(path))
            {
                hash = Convert.ToHexString(SHA256.HashData(stream)).ToLowerInvariant();
            }
            HashCache[info.FullName] = (info.Length, info.LastWriteTimeUtc, hash);
            return hash;
        }

        // ---------------------------------------------------------------- writing files

        /// <summary>Writes <paramref name="text"/> (UTF-8, no BOM) to a temporary file next to <paramref name="path"/>, then moves it over: a crash mid-save never leaves half a file.</summary>
        public static void WriteAtomically(string path, string text)
        {
            string temporary = path + ProjectKeys.TemporaryFileSuffix;
            File.WriteAllText(temporary, text, Utf8WithoutBom);
            File.Move(temporary, path, overwrite: true);
        }

        // ---------------------------------------------------------------- PNG size

        private static readonly byte[] PngSignature = { 0x89, (byte)'P', (byte)'N', (byte)'G', 0x0D, 0x0A, 0x1A, 0x0A };
        /// <summary>Signature (8) + IHDR length (4) + "IHDR" (4) + width (4) + height (4).</summary>
        private const int PngHeaderBytes = 24;
        private const int PngWidthOffset = 16;
        private const int PngHeightOffset = 20;

        /// <summary>A PNG's size from its header (no texture is created); false for anything that isn't a readable PNG.</summary>
        public static bool TryReadPngSize(string path, out int width, out int height)
        {
            width = 0;
            height = 0;
            try
            {
                byte[] header = new byte[PngHeaderBytes];
                using (FileStream stream = File.OpenRead(path))
                {
                    if (stream.Read(header, 0, PngHeaderBytes) != PngHeaderBytes)
                        return false;
                }
                if (!header.AsSpan(0, PngSignature.Length).SequenceEqual(PngSignature))
                    return false;

                width = BinaryPrimitives.ReadInt32BigEndian(header.AsSpan(PngWidthOffset));
                height = BinaryPrimitives.ReadInt32BigEndian(header.AsSpan(PngHeightOffset));
                return width > 0 && height > 0;
            }
            catch (IOException)
            {
                return false;
            }
            catch (UnauthorizedAccessException)
            {
                return false;
            }
        }
    }
}
