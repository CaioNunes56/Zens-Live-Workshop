using Newtonsoft.Json.Linq;
using System;
using System.Collections.Generic;
using System.IO;
using Terraria.ModLoader;
using ZensLiveWorkshop.Content.Workshop;

namespace ZensLiveWorkshop.Content.Saving
{
    /// <summary>Where the open project stands (the Project button's dot and status line).</summary>
    public enum ProjectSaveState
    {
        /// <summary>Never saved, nothing changed since the workshop opened (nothing to write yet).</summary>
        NotSaved,
        /// <summary>The file holds every change.</summary>
        Saved,
        /// <summary>Changes not written yet (autosave writes them <see cref="ProjectSession.AutosaveDelaySeconds"/> after the first one).</summary>
        Unsaved,
        /// <summary>The last save failed (<see cref="ProjectSession.LastError"/>); retried at the next autosave.</summary>
        Failed,
    }

    /// <summary>
    /// The open project (Plans/ProjectSaveLoad.md, decision 1: autosave, no dialogs): its folder (null until first
    /// written), its id, and the content JSON at the last save / open / workshop start (<c>_baseline</c>). "Changed" =
    /// the content written now differs from it (checked every <see cref="ChangeCheckSeconds"/> while the workshop
    /// window is shown, through <see cref="Update"/>): no edit has to report itself. Autosave writes
    /// <see cref="AutosaveDelaySeconds"/> after the first unsaved change; <see cref="SaveIfChanged"/> flushes on leaving,
    /// opening, starting another project and exporting. <see cref="Revision"/> counts the projects made current (open,
    /// new, copy): each UI host rebuilds its workshop window when it changes.
    /// </summary>
    internal static class ProjectSession
    {
        public const float AutosaveDelaySeconds = 30f;

        /// <summary>How often the content is compared with the last save (a project is a few KB of JSON).</summary>
        public const float ChangeCheckSeconds = 0.5f;

        private const string DamagedFileFormat = "The project file is damaged ({0}).";
        private const string NotProjectFormat = "The project file can't be used: {0}.";
        private const char SentenceEnd = '.';

        private static string _baseline;
        private static IReadOnlyDictionary<string, string> _originalsOfCopies = new Dictionary<string, string>();
        private static DateTime? _unsavedSinceUtc;
        private static DateTime? _lastFailureUtc;
        private static DateTime _nextCheckUtc;
        private static bool _unsaved;

        /// <summary>The project's folder; null until it is first written.</summary>
        public static string Folder { get; private set; }

        public static string ProjectId { get; private set; } = ProjectState.NewId();

        /// <summary>Bumped every time another project becomes the open one (open, new, Save a copy).</summary>
        public static int Revision { get; private set; }

        public static DateTime? LastSavedUtc { get; private set; }

        /// <summary>Why the last save failed; null after a good one.</summary>
        public static string LastError { get; private set; }

        /// <summary>What the last open skipped (the host shows it once, <see cref="TakeReport"/>); null when nothing.</summary>
        private static LoadReport _pendingReport;

        public static ProjectSaveState State =>
            LastError != null ? ProjectSaveState.Failed
            : _unsaved ? ProjectSaveState.Unsaved
            : Folder == null ? ProjectSaveState.NotSaved
            : ProjectSaveState.Saved;

        /// <summary>The report of the last open, once (null when there is none or it was taken).</summary>
        public static LoadReport TakeReport()
        {
            LoadReport report = _pendingReport;
            _pendingReport = null;
            return report;
        }

        private static string ContentText() => ProjectJson.ToText(ProjectWriter.WriteContent(ProjectState.Capture(ProjectId), new FileIdTable()));

        /// <summary>
        /// Whether the content differs from the last save. Runs from the UI's update twice a second: a bug in writing
        /// some value must never take the game down, so anything it throws is logged once and counts as "no change".
        /// </summary>
        private static bool HasChanges()
        {
            if (_baseline == null)
                return false;
            try
            {
                return ContentText() != _baseline;
            }
            catch (Exception exception) when (exception is not OutOfMemoryException)
            {
                if (!_loggedCheckFailure)
                    Log($"Couldn't check the project for changes: {exception}");
                _loggedCheckFailure = true;
                return false;
            }
        }

        private static bool _loggedCheckFailure;

        // ---------------------------------------------------------------- which project is open

        /// <summary>
        /// A new project from the creation menu (decision 5b): every setting at its default, with the class, sprite and
        /// export folder just chosen. The project before it is saved first when it changed.
        /// </summary>
        public static void StartNew(SupportedWeaponClass weaponClass, string spritePath, SpriteSheetCut cut, string exportFolder)
        {
            SaveIfChanged();
            ProjectState state = ProjectState.Fresh(weaponClass);
            state.SpritePath = spritePath;
            state.SpriteCut = cut;
            state.ExportFolder = exportFolder;
            state.Apply();
            Folder = null;
            ProjectId = state.ProjectId;
            _originalsOfCopies = new Dictionary<string, string>();
            LastSavedUtc = null;
            BecameCurrent();
        }

        /// <summary>
        /// Opens the project in <paramref name="folder"/> (the current one is saved first when it changed). False with
        /// the reason when the file can't be read at all; the workshop is then untouched. A file from a newer version
        /// opens as a copy (decision 4). What was skipped waits in <see cref="TakeReport"/>.
        /// </summary>
        public static bool TryOpen(string folder, out string error) => TryOpen(folder, fromBackup: false, out error);

        /// <summary>Whether <paramref name="folder"/> has the backup taken when it was last opened (offered when its file is damaged).</summary>
        public static bool HasOpenedBackup(string folder) => File.Exists(Path.Combine(folder, ProjectKeys.OpenedBackupFileName));

        /// <summary>
        /// <see cref="TryOpen(string, out string)"/>, or with <paramref name="fromBackup"/> the backup taken when it was
        /// last opened (the project file is then rewritten from it at the next save).
        /// </summary>
        public static bool TryOpen(string folder, bool fromBackup, out string error)
        {
            string text;
            try
            {
                text = File.ReadAllText(fromBackup ? Path.Combine(folder, ProjectKeys.OpenedBackupFileName) : ProjectLibrary.ProjectFile(folder));
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
            {
                error = exception.Message;
                return false;
            }
            if (!ProjectJson.TryParse(text, out JObject root, out error))
            {
                error = string.Format(DamagedFileFormat, error?.TrimEnd(SentenceEnd));
                return false;
            }
            if (!ProjectReader.TryRead(root, folder, out ProjectReadResult result, out error))
            {
                error = string.Format(NotProjectFormat, error?.TrimEnd(SentenceEnd));
                return false;
            }

            SaveIfChanged();
            result.State.Apply();
            _originalsOfCopies = result.OriginalsOfCopies;
            if (result.IsFromNewerVersion)
            {
                Folder = null;
                ProjectId = ProjectState.NewId();
                WorkshopValues.CurrentWeapon.Name = ProjectLibrary.CopyName(WorkshopValues.CurrentWeapon.Name);
                LastSavedUtc = null;
            }
            else
            {
                Folder = folder;
                ProjectId = result.State.ProjectId;
                LastSavedUtc = File.GetLastWriteTimeUtc(ProjectLibrary.ProjectFile(folder));
                if (!fromBackup)
                    TryKeepOpenedBackup(folder);
            }
            BecameCurrent();
            // From the backup: an empty baseline differs from any content, so the damaged file is rewritten at the next
            // autosave. Otherwise the baseline is taken once the window shows it (WorkshopOpened).
            if (fromBackup && Folder != null)
            {
                _baseline = string.Empty;
                _baselineWhenShown = false;
            }
            _pendingReport = result.Report.IsEmpty ? null : result.Report;
            foreach (string line in result.Report.Lines)
            {
                Log($"Opening {folder}: {line}");
            }
            return true;
        }

        /// <summary>"Save a copy": the open project goes on as a new one (new id, name + " copy", its own folder), written now.</summary>
        public static bool SaveACopy()
        {
            Folder = null;
            ProjectId = ProjectState.NewId();
            WorkshopValues.CurrentWeapon.Name = ProjectLibrary.CopyName(WorkshopValues.CurrentWeapon.Name);
            LastSavedUtc = null;
            BecameCurrent();
            _baseline = string.Empty;   // differs from any content: the copy is written by the save below
            return SaveNow();
        }

        /// <summary>
        /// A project folder was deleted from the list: when it is the open project's, the project goes on unsaved (a new
        /// folder is made only if it changes again: deleting it was the user's choice).
        /// </summary>
        public static void ForgetFolder(string folder)
        {
            if (Folder == null || !string.Equals(Path.GetFullPath(Folder), Path.GetFullPath(folder), StringComparison.OrdinalIgnoreCase))
                return;
            Folder = null;
            LastSavedUtc = null;
            _baseline = ContentText();
            _unsaved = false;
            _unsavedSinceUtc = null;
        }

        private static void BecameCurrent()
        {
            _baseline = null;
            _baselineWhenShown = true;
            _unsaved = false;
            _unsavedSinceUtc = null;
            _lastFailureUtc = null;
            LastError = null;
            _pendingReport = null;
            Revision++;
        }

        /// <summary>True from the moment a project became current until its workshop window shows it (WorkshopOpened).</summary>
        private static bool _baselineWhenShown;

        /// <summary>
        /// The workshop window opened on the current project: what it shows now is the starting point, so only a real
        /// change makes the project worth writing. Taken after the window is built, because building it can add what the
        /// views create on first use (the event nodes) and a new project's export folder is chosen just before.
        /// </summary>
        public static void WorkshopOpened()
        {
            if (!_baselineWhenShown)
                return;
            _baselineWhenShown = false;
            _baseline = ContentText();
        }

        // ---------------------------------------------------------------- saving

        /// <summary>Called every frame by a UI host while the workshop window is shown: notices changes and autosaves.</summary>
        public static void Update()
        {
            DateTime now = DateTime.UtcNow;
            if (now < _nextCheckUtc || _baseline == null)
                return;
            _nextCheckUtc = now.AddSeconds(ChangeCheckSeconds);

            _unsaved = HasChanges();
            if (!_unsaved)
            {
                _unsavedSinceUtc = null;
                return;
            }
            _unsavedSinceUtc ??= now;
            bool due = (now - _unsavedSinceUtc.Value).TotalSeconds >= AutosaveDelaySeconds;
            bool retryWaited = _lastFailureUtc == null || (now - _lastFailureUtc.Value).TotalSeconds >= AutosaveDelaySeconds;
            if (due && retryWaited)
                SaveNow();
        }

        /// <summary>Writes the project when it changed since the last save (leaving, opening, new project, export).</summary>
        public static void SaveIfChanged()
        {
            if (HasChanges())
                SaveNow();
        }

        /// <summary>Writes the project now (its folder is made on the first save). False when it failed: <see cref="LastError"/> says why.</summary>
        public static bool SaveNow()
        {
            DateTime now = DateTime.UtcNow;
            try
            {
                string folder = Folder ?? ProjectLibrary.NewFolderFor(ProjectLibrary.RootFolder, WorkshopValues.CurrentWeapon.Name);
                Directory.CreateDirectory(folder);
                FileIdTable files = new FileIdTable();
                JObject content = ProjectWriter.WriteContent(ProjectState.Capture(ProjectId), files);
                JObject filesSection = ProjectFiles.Store(folder, files, _originalsOfCopies);
                JObject root = ProjectWriter.Compose(content, filesSection, ModVersion(), now);
                ProjectFiles.WriteAtomically(ProjectLibrary.ProjectFile(folder), ProjectJson.ToText(root));

                Folder = folder;
                _baseline = ProjectJson.ToText(content);
                _unsaved = false;
                _unsavedSinceUtc = null;
                _lastFailureUtc = null;
                LastSavedUtc = now;
                LastError = null;
                return true;
            }
            // Every failure, IO or a bug: the save is retried later and never takes the game down (the old file is intact).
            catch (Exception exception) when (exception is not OutOfMemoryException)
            {
                LastError = exception.Message;
                _lastFailureUtc = now;
                Log($"Couldn't save the project: {exception.Message}");
                return false;
            }
        }

        /// <summary>The file as it was when opened, kept beside it (one backup, offered when the file is damaged later).</summary>
        private static void TryKeepOpenedBackup(string folder)
        {
            try
            {
                File.Copy(ProjectLibrary.ProjectFile(folder), Path.Combine(folder, ProjectKeys.OpenedBackupFileName), overwrite: true);
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
            {
                Log($"Couldn't keep a backup of {folder}: {exception.Message}");
            }
        }

        private static string ModVersion() => ModContent.GetInstance<ZensLiveWorkshop>()?.Version?.ToString() ?? string.Empty;

        private static void Log(string message) => ModContent.GetInstance<ZensLiveWorkshop>()?.Logger.Warn(message);
    }
}
