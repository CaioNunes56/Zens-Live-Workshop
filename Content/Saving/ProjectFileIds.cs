using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;

namespace ZensLiveWorkshop.Content.Saving
{
    /// <summary>
    /// Writer side of the user files: every file path the project refers to gets an id ("f1", "f2"... in the order the
    /// writer first meets it), so the JSON names a file once and the files section (ProjectFiles.Store) copies each once.
    /// Paths are compared ignoring case (Windows paths).
    /// </summary>
    internal sealed class FileIdTable
    {
        private readonly Dictionary<string, string> _idByPath = new(StringComparer.OrdinalIgnoreCase);
        private readonly List<(string Id, string Path)> _entries = new();

        /// <summary>Every referenced file, in id order.</summary>
        public IReadOnlyList<(string Id, string Path)> Entries => _entries;

        /// <summary>The id of <paramref name="path"/> (given on first use); null for no path.</summary>
        public string IdFor(string path)
        {
            if (string.IsNullOrEmpty(path))
                return null;
            if (_idByPath.TryGetValue(path, out string id))
                return id;

            id = ProjectKeys.FileIdPrefix + (_entries.Count + 1).ToString(CultureInfo.InvariantCulture);
            _idByPath[path] = id;
            _entries.Add((id, path));
            return id;
        }
    }

    /// <summary>
    /// Reader side: each file id with the path to use now (ProjectFiles.Resolve: the original while it exists, else the
    /// project's copy, else none) and the file's name for report lines.
    /// </summary>
    internal sealed class FileResolver
    {
        private readonly Dictionary<string, string> _pathById = new(StringComparer.Ordinal);
        private readonly Dictionary<string, string> _originalById = new(StringComparer.Ordinal);

        public void Add(string id, string pathOrNull, string originalPath)
        {
            _pathById[id] = pathOrNull;
            _originalById[id] = originalPath;
        }

        /// <summary>Where the file was when the project was saved (also when it is gone now).</summary>
        public string OriginalOf(string id) => id != null && _originalById.TryGetValue(id, out string original) ? original : null;

        /// <summary>The path to use for <paramref name="id"/>; false when the id is unknown or its file is gone.</summary>
        public bool TryGet(string id, out string path)
        {
            path = null;
            return id != null && _pathById.TryGetValue(id, out path) && path != null;
        }

        /// <summary>The file's name for a report line ("Star.png"), or the id itself.</summary>
        public string NameOf(string id)
        {
            string name = FileNameOf(OriginalOf(id));
            return name.Length > 0 ? name : id ?? string.Empty;
        }

        /// <summary>The file name of a path, for report lines.</summary>
        public static string FileNameOf(string path) => string.IsNullOrEmpty(path) ? string.Empty : Path.GetFileName(path);
    }
}
