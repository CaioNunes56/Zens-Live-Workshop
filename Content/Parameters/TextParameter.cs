using System;
using System.Linq;

namespace ZensLiveWorkshop.Content.Parameters
{
    /// <summary>
    /// A line of text (e.g. the weapon's name), typed into a box (UI.Components.TextField). Every write keeps only the
    /// <see cref="AllowedCharacter"/>s, trims spaces, cuts it to <see cref="MaxLength"/> and falls back to the default when
    /// nothing is left, so the stored text is always usable.
    /// </summary>
    public class TextParameter : Parameter<string>
    {
        public const int DefaultMaxLength = 32;

        public int MaxLength { get; init; } = DefaultMaxLength;

        /// <summary>Which characters the text may contain (also what the box lets you type); null = any.</summary>
        public Func<char, bool> AllowedCharacter { get; init; }

        /// <param name="defaultValue">Must already be valid: allowed characters only, no outer spaces, not empty.</param>
        public TextParameter(string key, string label, string defaultValue)
            : base(key, label, defaultValue)
        {
        }

        public override string Normalize(string value)
        {
            string kept = new string((value ?? string.Empty).Where(c => AllowedCharacter == null || AllowedCharacter(c)).ToArray()).Trim();
            if (kept.Length > MaxLength)
                kept = kept.Substring(0, MaxLength).TrimEnd();
            return kept.Length == 0 ? Default : kept;
        }
    }
}
