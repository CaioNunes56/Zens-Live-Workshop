using System.Collections.Generic;

namespace ZensLiveWorkshop.Content.Saving
{
    /// <summary>
    /// What opening a project skipped or changed, in user-facing sentences (the popup after opening, and the log). Empty
    /// = it opened exactly as saved.
    /// </summary>
    public sealed class LoadReport
    {
        private readonly List<string> _lines = new();

        public IReadOnlyList<string> Lines => _lines;

        public bool IsEmpty => _lines.Count == 0;

        public void Add(string line)
        {
            if (!string.IsNullOrWhiteSpace(line) && !_lines.Contains(line))
                _lines.Add(line);
        }
    }
}
