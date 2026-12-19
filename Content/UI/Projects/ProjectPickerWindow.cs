using System;
using System.Collections.Generic;
using System.IO;
using Terraria;
using Terraria.GameContent.UI.Elements;
using Terraria.UI;
using ZensLiveWorkshop.Content.Saving;
using ZensLiveWorkshop.Content.UI.Components;
using ZensLiveWorkshop.Content.UI.Components.Layout;

namespace ZensLiveWorkshop.Content.UI.Projects
{
    /// <summary>
    /// The saved projects list (Plans/ProjectSaveLoad.md): the "My projects" card's step in the creation menu, and the
    /// workshop's "Open another project..." popup (with a Cancel button). SpritePickerWindow's shape: a header (title +
    /// Refresh), one <see cref="ProjectFileRow"/> per project in a scrolling UIList, most recently saved first, or a line
    /// saying there are none yet. Opening goes through <see cref="_open"/> (the host's: it returns null, or why the file
    /// couldn't be opened, which this window shows with "Open the backup" when there is one). Copy and Delete act at once
    /// (Delete asks first) and refresh the list. Popups (the delete question, errors) are appended over this window.
    /// </summary>
    internal sealed class ProjectPickerWindow : UIElement, ICancellable
    {
        private const string TitleText = "Your saved projects";
        private const string RefreshText = "Refresh";
        private const string CancelText = "Cancel";
        private const string EmptyText = "No saved projects yet. A project is saved as soon as you change something in the workshop.";
        private const string OkText = "OK";
        private const string OpenBackupText = "Open the backup";
        private const string CouldNotOpenFormat = "Couldn't open {0}";
        private const string CouldNotCopyFormat = "Couldn't copy {0}";
        private const string CouldNotDeleteFormat = "Couldn't delete {0}";
        private const string DeleteQuestionFormat = "Delete {0}?";
        private const string DeleteExplanation = "Its folder in ZensWeaponWorkshop/Projects, with the copies of its sprites and sounds, is removed for good. Exported weapons are not touched.";
        private const string BackupExplanation = "The project keeps a backup of how it was when it was last opened.";
        private const string DeleteButtonText = "Delete";
        private const float TitleTextScale = 0.6f;
        private const float HeaderHeight = 36f;
        private const float HeaderGap = 10f;
        private const float SectionGap = 8f;
        private const float RowSpacing = 10f;
        private const float ScrollbarWidth = 15f;
        private const float ScrollbarGap = 5f;
        private const float ButtonHeight = 36f;
        private const float ButtonTextScale = 0.9f;
        private const float EmptyTextScale = 0.85f;
        private const float RefreshButtonWidth = 110f;
        private const float CancelButtonWidth = 140f;
        /// <summary>The message popups' size (they fit the narrowest host, the arena's left part at 1280 x 720).</summary>
        private const float MessageWidth = 460f;
        private const float MessageHeight = 220f;

        private readonly Func<string, bool, string> _open;
        private readonly bool _showCancelButton;
        private UIList _list;
        private ModalPopup _message;

        public event Action Cancelled;

        /// <param name="open">Opens a project (folder, from its backup): null when it opened, else the reason it couldn't.</param>
        public ProjectPickerWindow(Func<string, bool, string> open, bool showCancelButton)
        {
            _open = open;
            _showCancelButton = showCancelButton;
        }

        public void Cancel()
        {
            if (_message != null)
                CloseMessage();
            else
                Cancelled?.Invoke();
        }

        public override void OnInitialize()
        {
            base.OnInitialize();
            StackPanel layout = new StackPanel().WithSize(Dim.Fill(), Dim.Fill());

            Row header = new Row(HeaderGap) { AutoHeight = false };
            header.Height.Set(HeaderHeight, 0f);
            header.InsertFillingChild(new UIText(TitleText, TitleTextScale, large: true).WithVAlign(0.5f));
            LabeledButton refresh = new LabeledButton(RefreshText, Math.Max(RefreshButtonWidth, LabeledButton.WidthFor(RefreshText, ButtonTextScale)), HeaderHeight, ButtonTextScale);
            refresh.OnLeftClick += (evt, element) => RebuildRows();
            header.InsertChild(refresh);
            layout.InsertChild(header);
            layout.InsertSpace(SectionGap, true);

            UIElement listArea = new UIElement().WithWidth(Dim.Fill());
            _list = UIFactory.Create<UIList>(Dim.Fill(-(ScrollbarWidth + ScrollbarGap)), Dim.Fill());
            _list.ListPadding = RowSpacing;
            UIScrollbar scrollbar = UIFactory.Create<UIScrollbar>(Dim.Px(ScrollbarWidth), Dim.Fill()).WithHAlign(1f);
            _list.SetScrollbar(scrollbar);
            listArea.Append(_list);
            listArea.Append(scrollbar);
            layout.InsertFillingChild(listArea);

            if (_showCancelButton)
            {
                layout.InsertSpace(SectionGap);
                float width = Math.Max(CancelButtonWidth, LabeledButton.WidthFor(CancelText, ButtonTextScale));
                LabeledButton cancel = new LabeledButton(CancelText, width, ButtonHeight, ButtonTextScale).WithHAlign(0.5f);
                cancel.OnLeftClick += (evt, element) => Cancelled?.Invoke();
                layout.InsertChild(cancel);
            }

            Append(layout);
            RebuildRows();
        }

        /// <summary>Rescans the projects folder and rebuilds the rows.</summary>
        private void RebuildRows()
        {
            _list.Clear();
            IReadOnlyList<ProjectSummary> projects = ProjectLibrary.List(ProjectLibrary.RootFolder);
            if (projects.Count == 0)
            {
                UIPanel empty = UIFactory.Create<UIPanel>(Dim.Fill(), Dim.Px(ProjectFileRow.RowHeight));
                empty.Append(UIFactory.WrappedText(EmptyText, EmptyTextScale));
                empty.Activate();
                _list.Add(empty);
                return;
            }

            for (int i = 0; i < projects.Count; i++)
            {
                ProjectFileRow row = new ProjectFileRow(projects[i], i);
                row.Opened += project => Open(project, fromBackup: false);
                row.CopyClicked += Copy;
                row.DeleteClicked += AskDelete;
                row.Activate();
                _list.Add(row);
            }
        }

        private void Open(ProjectSummary project, bool fromBackup)
        {
            CloseMessage();
            string error = _open(project.Folder, fromBackup);
            if (error == null)
                return;

            List<(string, Action)> buttons = new List<(string, Action)>();
            List<string> lines = new List<string> { error };
            if (!fromBackup && ProjectSession.HasOpenedBackup(project.Folder))
            {
                lines.Add(BackupExplanation);
                buttons.Add((OpenBackupText, () => Open(project, fromBackup: true)));
            }
            buttons.Add((OkText, CloseMessage));
            ShowMessage(string.Format(CouldNotOpenFormat, project.Name), lines, buttons);
        }

        private void Copy(ProjectSummary project)
        {
            if (ProjectLibrary.TryCopy(ProjectLibrary.RootFolder, project.Folder, out _, out string error))
                RebuildRows();
            else
                ShowMessage(string.Format(CouldNotCopyFormat, project.Name), new[] { error }, new (string, Action)[] { (OkText, CloseMessage) });
        }

        private void AskDelete(ProjectSummary project)
        {
            ShowMessage(string.Format(DeleteQuestionFormat, project.Name), new[] { DeleteExplanation }, new (string, Action)[]
            {
                (DeleteButtonText, () => Delete(project)),
                (CancelText, CloseMessage),
            });
        }

        private void Delete(ProjectSummary project)
        {
            CloseMessage();
            // The open project's own folder may go: it is then written again as a new one at its next save.
            if (ProjectLibrary.TryDelete(ProjectLibrary.RootFolder, project.Folder, out string error))
            {
                ProjectSession.ForgetFolder(project.Folder);
                RebuildRows();
            }
            else
            {
                ShowMessage(string.Format(CouldNotDeleteFormat, project.Name), new[] { error }, new (string, Action)[] { (OkText, CloseMessage) });
            }
        }

        private void ShowMessage(string title, IReadOnlyList<string> lines, IReadOnlyList<(string, Action)> buttons)
        {
            CloseMessage();
            MessagePopup content = new MessagePopup(title, lines, new StyleDimensionPair(Dim.Px(MessageWidth), Dim.Px(MessageHeight)), buttons);
            // Appended last: drawn over the list and hit first by the mouse (ui-modal-popup).
            _message = new ModalPopup(content);
            Append(_message);
            _message.Activate();
            _message.Recalculate();
        }

        /// <summary>Closes the message after the click that closed it is handled (never inside its own event).</summary>
        private void CloseMessage()
        {
            ModalPopup message = _message;
            _message = null;
            if (message != null)
                DeferredUIActions.Enqueue(message.Close);
        }
    }
}
