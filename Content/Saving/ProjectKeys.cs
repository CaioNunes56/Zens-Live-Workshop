namespace ZensLiveWorkshop.Content.Saving
{
    /// <summary>
    /// The project file's format name, version and every JSON key (Plans/ProjectSaveLoad.md, pattern project-save-load).
    /// A key that shipped is never renamed without a step in <see cref="ProjectMigrations"/>.
    /// </summary>
    internal static class ProjectKeys
    {
        /// <summary>The value of <see cref="Format"/> in every project file.</summary>
        public const string FormatName = "ZensLiveWorkshop.Project";

        /// <summary>The version this build writes and reads (older files are migrated up to it first).</summary>
        public const int CurrentVersion = 1;

        /// <summary>The project file inside a project's folder.</summary>
        public const string ProjectFileName = "project.json";

        /// <summary>The project file as it was when last opened (one backup).</summary>
        public const string OpenedBackupFileName = "project.opened.json";

        /// <summary>Written first, then moved over the project file (an atomic replace).</summary>
        public const string TemporaryFileSuffix = ".tmp";

        /// <summary>The copies of the user's files, inside the project's folder.</summary>
        public const string FilesFolderName = "Files";

        // ---------------------------------------------------------------- header
        public const string Format = "format";
        public const string FormatVersion = "formatVersion";
        public const string ModVersion = "modVersion";
        public const string SavedAt = "savedAt";
        public const string Id = "id";
        public const string Name = "name";
        public const string WeaponClass = "weaponClass";
        public const string ExportFolder = "exportFolder";

        // ---------------------------------------------------------------- user files
        public const string Files = "files";
        public const string FileCopy = "copy";
        public const string FileOriginal = "original";
        public const string FileHash = "sha256";
        /// <summary>File ids: "f1", "f2"... in the order the project first refers to them.</summary>
        public const string FileIdPrefix = "f";

        // ---------------------------------------------------------------- definitions
        public const string Items = "items";
        public const string Projectiles = "projectiles";
        public const string Stats = "stats";
        public const string Motion = "motion";
        public const string Sprite = "sprite";
        public const string FrameTicks = "frameTicks";
        public const string Physics = "physics";
        public const string Graph = "graph";
        public const string Stage = "stage";
        public const string PlayerPosition = "playerPosition";
        public const string Aim = "aim";
        public const string AutoSwing = "autoSwing";

        // ---------------------------------------------------------------- settings (one ParameterSet)
        public const string Values = "values";
        public const string Automation = "automation";
        public const string Rank = "rank";
        public const string Points = "points";

        // ---------------------------------------------------------------- sprite
        public const string File = "file";
        public const string Sheet = "sheet";
        public const string Cut = "cut";
        public const string Facing = "facing";
        public const string CenterOfMass = "centerOfMass";
        public const string Hitbox = "hitbox";
        public const string X = "x";
        public const string Y = "y";

        // ---------------------------------------------------------------- graph
        public const string NextId = "nextId";
        public const string NextBundleColor = "nextBundleColor";
        public const string Nodes = "nodes";
        public const string Links = "links";
        public const string Bundles = "bundles";
        public const string Kind = "kind";
        public const string KindEvent = "Event";
        public const string KindAction = "Action";
        public const string Event = "event";
        public const string Block = "block";
        public const string Start = "start";
        public const string Duration = "duration";
        public const string Color = "color";
        public const string Settings = "settings";
        public const string Conditions = "conditions";
        public const string Canvas = "canvas";
        public const string From = "from";
        public const string Pin = "pin";
        public const string To = "to";
        public const string Limit = "limit";
        public const string Repeat = "repeat";
        public const string Bundle = "bundle";
    }
}
