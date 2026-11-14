using Microsoft.Xna.Framework;
using System;
using System.Globalization;
using System.IO;
using Terraria.GameContent.UI.Elements;
using Terraria.UI;
using ZensLiveWorkshop.Content.Saving;
using ZensLiveWorkshop.Content.UI.Components;
using ZensLiveWorkshop.Content.UI.Components.Layout;

namespace ZensLiveWorkshop.Content.UI.Projects
{
    /// <summary>
    /// The workshop's "Project" menu (Plans/ProjectSaveLoad.md), an anchored popup under the Project button: the save
    /// status line, then Save now, Save a copy, Open another project..., New project.... As wide as its longest label or
    /// status (measured, pattern ui-text-fit), as tall as its fixed-height rows. The owner acts on the events and closes it.
    /// </summary>
    internal sealed class ProjectMenu : UIPanel, ICancellable
    {
        public const string SaveNowText = "Save now";
        public const string SaveCopyText = "Save a copy";
        public const string OpenText = "Open another project...";
        public const string NewText = "New project...";
        private const float Padding = 6f;
        private const float RowHeight = 28f;
        private const float RowGap = 4f;
        private const float TextScale = 0.85f;
        private const float StatusTextScale = 0.75f;
        private static readonly Color StatusColor = Color.LightGray;

        private readonly UIText _status;
        private readonly float _statusWidth;

        public event Action SaveNowClicked;
        public event Action SaveCopyClicked;
        public event Action OpenClicked;
        public event Action NewClicked;
        public event Action Cancelled;

        public ProjectMenu()
        {
            string[] labels = { SaveNowText, SaveCopyText, OpenText, NewText };
            float width = TextShortener.Width(ProjectStatusText.LongestSample, StatusTextScale) + (2f * LabeledButton.TextSidePadding);
            foreach (string label in labels)
            {
                width = Math.Max(width, LabeledButton.WidthFor(label, TextScale));
            }
            _statusWidth = width - (2f * LabeledButton.TextSidePadding);

            StackPanel list = new StackPanel { ChildGap = RowGap };
            UIElement statusRow = UIFactory.Create<UIElement>(Dim.Fill(), Dim.Px(RowHeight));
            _status = new UIText(string.Empty, StatusTextScale).WithLeft(Dim.Px(LabeledButton.TextSidePadding)).WithVAlign(0.5f);
            _status.TextColor = StatusColor;
            statusRow.Append(_status);
            list.InsertChild(statusRow);

            list.InsertChild(Button(SaveNowText, width, () => SaveNowClicked?.Invoke()));
            list.InsertChild(Button(SaveCopyText, width, () => SaveCopyClicked?.Invoke()));
            list.InsertChild(Button(OpenText, width, () => OpenClicked?.Invoke()));
            list.InsertChild(Button(NewText, width, () => NewClicked?.Invoke()));
            list.WithSize(Dim.Fill(), Dim.Px(list.ContentHeight));

            SetPadding(Padding);
            this.WithSize(Dim.Px(width + (2f * Padding)), Dim.Px(list.ContentHeight + (2f * Padding)));
            Append(list);
            UpdateStatus();
        }

        private static LabeledButton Button(string text, float width, Action clicked)
        {
            LabeledButton button = new LabeledButton(text, width, RowHeight, TextScale);
            button.OnLeftClick += (evt, element) => clicked();
            return button;
        }

        public void Cancel() => Cancelled?.Invoke();

        public override void Update(GameTime gameTime)
        {
            base.Update(gameTime);
            UpdateStatus();
        }

        private void UpdateStatus() => _status.SetText(TextShortener.Shorten(ProjectStatusText.Line(), _statusWidth, StatusTextScale));
    }

    /// <summary>The open project's save status in words: the Project menu's line and the Project button's hover.</summary>
    internal static class ProjectStatusText
    {
        private const string SavedFormat = "All changes saved ({0})";
        private const string UnsavedText = "Unsaved changes: saving soon";
        private const string NotSavedText = "Not saved yet: nothing changed";
        private const string FailedFormat = "Couldn't save: {0}";
        private const string SecondsFormat = "{0} s ago";
        private const string MinutesFormat = "{0} min ago";
        private const string HoursFormat = "{0} h ago";
        private const string InFolderFormat = "In ZensWeaponWorkshop/Projects/{0}";
        private const int SecondsPerMinute = 60;
        private const int MinutesPerHour = 60;

        /// <summary>The widest line it gives (the menu's width is measured on it; a failure's reason is cut to fit).</summary>
        public static string LongestSample => "All changes saved (59 min ago)";

        public static string Line() => ProjectSession.State switch
        {
            ProjectSaveState.Saved => string.Format(CultureInfo.InvariantCulture, SavedFormat, Ago(ProjectSession.LastSavedUtc)),
            ProjectSaveState.Unsaved => UnsavedText,
            ProjectSaveState.Failed => string.Format(CultureInfo.InvariantCulture, FailedFormat, ProjectSession.LastError),
            _ => NotSavedText,
        };

        /// <summary>The line, plus where the project lives once it has a folder.</summary>
        public static string Hover()
        {
            string folder = ProjectSession.Folder;
            return folder == null ? Line() : Line() + "\n" + string.Format(CultureInfo.InvariantCulture, InFolderFormat, Path.GetFileName(folder));
        }

        private static string Ago(DateTime? savedUtc)
        {
            if (savedUtc == null)
                return string.Empty;
            TimeSpan age = DateTime.UtcNow - savedUtc.Value;
            int seconds = Math.Max(0, (int)age.TotalSeconds);
            if (seconds < SecondsPerMinute)
                return string.Format(CultureInfo.InvariantCulture, SecondsFormat, seconds);
            int minutes = seconds / SecondsPerMinute;
            return minutes < MinutesPerHour
                ? string.Format(CultureInfo.InvariantCulture, MinutesFormat, minutes)
                : string.Format(CultureInfo.InvariantCulture, HoursFormat, minutes / MinutesPerHour);
        }
    }
}
