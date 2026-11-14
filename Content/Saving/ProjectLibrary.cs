using Newtonsoft.Json.Linq;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using ZensLiveWorkshop.Content.CodeGeneration;
using ZensLiveWorkshop.Content.Workshop;

namespace ZensLiveWorkshop.Content.Saving
{
    /// <summary>One row of the project list: what the list shows, read from the file's header only.</summary>
    public sealed class ProjectSummary
    {
        public string Folder { get; init; }

        public string Name { get; init; }

        public string WeaponClass { get; init; }

        /// <summary>When it was last saved (UTC); null when the file can't be read.</summary>
        public DateTime? SavedAtUtc { get; init; }

        /// <summary>The sprite to show: the original while it exists, else the project's copy, else null.</summary>
        public string SpritePath { get; init; }

        /// <summary>Why the file can't be read (the row still shows, so it can be deleted); null when it can.</summary>
        public string Error { get; init; }
    }

    /// <summary>
    /// The saved projects (Plans/ProjectSaveLoad.md): one folder per project under <see cref="RootFolder"/>, each with its
    /// project.json and Files folder. Lists them for the "My projects" list (header fields only), names a new project's
    /// folder, copies and deletes them. The open project itself is <see cref="ProjectSession"/>'s.
    /// </summary>
    internal static class ProjectLibrary
    {
        /// <summary>The folder under ZensWeaponWorkshop that holds every project (created with the others on mod load).</summary>
        public const string ProjectsFolderName = "Projects";

        /// <summary>Added to a copy's name ("Star Fury copy"); the weapon's Name rules apply (no brackets).</summary>
        public const string CopyNameSuffix = " copy";

        /// <summary>"StarFury2" when "StarFury" is taken.</summary>
        private const int FirstFolderNumber = 2;

        public static string RootFolder => Path.Combine(WeaponCompiler.WorkshopFolder, ProjectsFolderName);

        public static string ProjectFile(string folder) => Path.Combine(folder, ProjectKeys.ProjectFileName);

        /// <summary>Every project folder with a project file, the most recently saved first (unreadable ones last).</summary>
        public static IReadOnlyList<ProjectSummary> List(string root)
        {
            if (!Directory.Exists(root))
                return Array.Empty<ProjectSummary>();

            List<ProjectSummary> projects = new List<ProjectSummary>();
            foreach (string folder in Directory.GetDirectories(root))
            {
                if (File.Exists(ProjectFile(folder)))
                    projects.Add(Summarize(folder));
            }
            return projects
                .OrderByDescending(project => project.SavedAtUtc ?? DateTime.MinValue)
                .ThenBy(project => project.Name, StringComparer.OrdinalIgnoreCase)
                .ToList();
        }

        private static ProjectSummary Summarize(string folder)
        {
            string fallbackName = Path.GetFileName(folder);
            string text;
            try
            {
                text = File.ReadAllText(ProjectFile(folder));
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
            {
                return new ProjectSummary { Folder = folder, Name = fallbackName, Error = exception.Message };
            }

            if (!ProjectJson.TryParse(text, out JObject root, out string error) || ProjectJson.String(root[ProjectKeys.Format]) != ProjectKeys.FormatName)
                return new ProjectSummary { Folder = folder, Name = fallbackName, Error = error ?? "it isn't a project file" };

            DateTime? savedAt = DateTime.TryParseExact(ProjectJson.String(root[ProjectKeys.SavedAt]), ProjectJson.SavedAtFormat, CultureInfo.InvariantCulture,
                DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal, out DateTime parsed) ? parsed : null;
            return new ProjectSummary
            {
                Folder = folder,
                Name = ProjectJson.String(root[ProjectKeys.Name]) ?? fallbackName,
                WeaponClass = ProjectJson.String(root[ProjectKeys.WeaponClass]) ?? string.Empty,
                SavedAtUtc = savedAt,
                SpritePath = SpriteOf(root, folder),
            };
        }

        /// <summary>The projectile's sprite file, resolved like opening does (original, else the copy).</summary>
        private static string SpriteOf(JObject root, string folder)
        {
            JObject projectile = (root[ProjectKeys.Projectiles] as JArray)?.FirstOrDefault() as JObject;
            string id = ProjectJson.String((projectile?[ProjectKeys.Sprite] as JObject)?[ProjectKeys.File]);
            if (id == null || (root[ProjectKeys.Files] as JObject)?[id] is not JObject entry)
                return null;

            string original = ProjectJson.String(entry[ProjectKeys.FileOriginal]);
            if (!string.IsNullOrEmpty(original) && File.Exists(original))
                return original;
            string copy = ProjectJson.String(entry[ProjectKeys.FileCopy]);
            string copyPath = string.IsNullOrEmpty(copy) ? null : Path.Combine(folder, copy);
            return copyPath != null && File.Exists(copyPath) ? copyPath : null;
        }

        /// <summary>A new, unused folder for a project called <paramref name="name"/>: its class name ("StarFury"), numbered when taken.</summary>
        public static string NewFolderFor(string root, string name)
        {
            string baseName = GeneratedIdentifiers.ToClassName(name, WeaponState.DefaultName);
            for (int number = FirstFolderNumber - 1; ; number++)
            {
                string candidate = Path.Combine(root, number < FirstFolderNumber ? baseName : baseName + number.ToString(CultureInfo.InvariantCulture));
                if (!Directory.Exists(candidate))
                    return candidate;
            }
        }

        /// <summary>A copy's name: the weapon's name + " copy", made valid by the Name parameter (allowed characters, length).</summary>
        public static string CopyName(string name) => WeaponState.NameParameter.Normalize((name ?? WeaponState.DefaultName) + CopyNameSuffix);

        /// <summary>Copies a saved project into a new folder: a new id, the name + " copy", the same files. False with the reason when it can't.</summary>
        public static bool TryCopy(string root, string folder, out string newFolder, out string error)
        {
            newFolder = null;
            try
            {
                if (!ProjectJson.TryParse(File.ReadAllText(ProjectFile(folder)), out JObject project, out error))
                    return false;

                string name = CopyName(ProjectJson.String(project[ProjectKeys.Name]));
                project[ProjectKeys.Id] = ProjectState.NewId();
                project[ProjectKeys.Name] = name;
                if ((project[ProjectKeys.Items] as JArray)?.FirstOrDefault() is JObject item
                    && item[ProjectKeys.Stats]?[ProjectKeys.Values] is JObject values)
                    values[WeaponState.NameParameter.Key] = name;

                newFolder = NewFolderFor(root, name);
                Directory.CreateDirectory(newFolder);
                string files = Path.Combine(folder, ProjectKeys.FilesFolderName);
                if (Directory.Exists(files))
                {
                    string copiedFiles = Path.Combine(newFolder, ProjectKeys.FilesFolderName);
                    Directory.CreateDirectory(copiedFiles);
                    foreach (string file in Directory.GetFiles(files))
                    {
                        File.Copy(file, Path.Combine(copiedFiles, Path.GetFileName(file)));
                    }
                }
                ProjectFiles.WriteAtomically(ProjectFile(newFolder), ProjectJson.ToText(project));
                error = null;
                return true;
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
            {
                error = exception.Message;
                return false;
            }
        }

        /// <summary>Deletes a project's folder (only one directly inside <paramref name="root"/>). False with the reason when it can't.</summary>
        public static bool TryDelete(string root, string folder, out string error)
        {
            error = null;
            try
            {
                string parent = Path.GetDirectoryName(Path.TrimEndingDirectorySeparator(Path.GetFullPath(folder)));
                if (!string.Equals(parent, Path.TrimEndingDirectorySeparator(Path.GetFullPath(root)), StringComparison.OrdinalIgnoreCase))
                {
                    error = "it isn't in the projects folder";
                    return false;
                }
                Directory.Delete(folder, recursive: true);
                return true;
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
            {
                error = exception.Message;
                return false;
            }
        }
    }
}
