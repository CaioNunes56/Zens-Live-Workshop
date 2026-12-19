using Newtonsoft.Json.Linq;
using System;

namespace ZensLiveWorkshop.Content.Saving
{
    /// <summary>
    /// Brings an older project file up to <see cref="ProjectKeys.CurrentVersion"/> before it is read, one step per
    /// version (a JSON edit: rename a key, drop a removed block, split a value), so <see cref="ProjectReader"/> only knows
    /// the latest format. To change the format: raise CurrentVersion and add the step that turns the previous version
    /// into it. Renaming a block or condition class, a parameter key or an enum member that shipped needs a step too.
    /// </summary>
    internal static class ProjectMigrations
    {
        /// <summary><c>Steps[i]</c> turns version <c>i + 1</c> into <c>i + 2</c>. Version 1 is the first: nothing yet.</summary>
        private static readonly Func<JObject, JObject>[] Steps = Array.Empty<Func<JObject, JObject>>();

        /// <summary>The first version a file can have.</summary>
        public const int FirstVersion = 1;

        /// <summary>Runs the steps from <paramref name="fileVersion"/> (at least <see cref="FirstVersion"/>, below the current one) to the current version.</summary>
        public static JObject Migrate(JObject root, int fileVersion)
        {
            if (Steps.Length != ProjectKeys.CurrentVersion - FirstVersion)
                throw new InvalidOperationException("ProjectMigrations needs one step per format version.");

            for (int version = fileVersion; version < ProjectKeys.CurrentVersion; version++)
            {
                root = Steps[version - FirstVersion](root);
            }
            root[ProjectKeys.FormatVersion] = new JValue((long)ProjectKeys.CurrentVersion);
            return root;
        }
    }
}
