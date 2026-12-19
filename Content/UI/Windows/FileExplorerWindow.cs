using Microsoft.Xna.Framework;
using System;
using System.IO;
using Terraria;
using Terraria.GameContent.UI.Elements;
using Terraria.IO;
using Terraria.UI;
using ZensLiveWorkshop.Content.CodeGeneration;
using ZensLiveWorkshop.Content.UI.Components;

namespace ZensLiveWorkshop.Content.UI.Windows
{
    /// <summary>
    /// Browse folders and pick where the generated weapon goes: the output-folder step, and later the same window as a
    /// popup from the workshop's export folder button. It starts in tModLoader's ModSources folder
    /// (<see cref="DefaultStartDirectory"/>), where every mod's source lives, or in the folder it is given. The "<" button
    /// at the top left raises <see cref="BackRequested"/>: the owner goes back to the sprite list (the step) or closes the
    /// popup; <see cref="Cancel"/> (Escape on the topmost popup) does the same.
    /// </summary>
    internal class FileExplorerWindow : UIState, ICancellable
    {
        private const float HeaderTop = 6f;
        private const float BackButtonSize = 30f;
        private const float BackButtonTextScale = 1f;
        private const string BackButtonText = "<";
        public const string BackToSpritesHoverText = "Back to the sprite selection";

        private readonly string _startDirectory;
        private readonly string _backHoverText;
        /// <summary>Space between the Back button and the current path.</summary>
        private const float HeaderGap = 8f;

        private UIPanel _explorerContainer;
        private UIList _fileList;
        private UIText _currentPathText;

        public string SelectedPath { get; private set; }

        public string CurrentDirectoryPath { get; private set; }

        public event Action<string> FileSelected;

        /// <summary>The user clicked Back: the owner returns to the previous step. Nothing else has happened.</summary>
        public event Action BackRequested;

        /// <summary>
        /// tModLoader's ModSources folder (Main.SavePath/ModSources, the folder this mod's own source sits in), so a
        /// new user starts where their mods are; the save folder itself when it doesn't exist (no mod made yet).
        /// </summary>
        private static string DefaultStartDirectory
        {
            get
            {
                string modSources = Path.Combine(Main.SavePath, GeneratedIdentifiers.ModSourcesFolderName);
                return Directory.Exists(modSources) ? modSources : Main.SavePath;
            }
        }

        /// <param name="startDirectory">The folder shown first (e.g. the current export folder); ModSources when null or missing.</param>
        /// <param name="backHoverText">What the "<" button's tooltip says it does.</param>
        public FileExplorerWindow(string startDirectory = null, string backHoverText = BackToSpritesHoverText)
        {
            _startDirectory = startDirectory;
            _backHoverText = backHoverText;
        }

        /// <summary>Same as the "<" button (Escape on the topmost popup, ModalPopup.FindTopmost).</summary>
        public void Cancel() => BackRequested?.Invoke();

        public override void OnInitialize()
        {
            CurrentDirectoryPath = !string.IsNullOrEmpty(_startDirectory) && Directory.Exists(_startDirectory) ? _startDirectory : DefaultStartDirectory;

            _explorerContainer = UIFactory.Create<UIPanel>(Dim.Px(500f), Dim.Px(400f))
                .WithAlign(0.5f, 0.5f);
            Append(_explorerContainer);

            BackButton back = new BackButton(_backHoverText).WithPosition(Dim.Px(0f), Dim.Px(0f));
            back.OnLeftClick += (evt, element) => BackRequested?.Invoke();
            _explorerContainer.Append(back);

            _currentPathText = new UIText(CurrentDirectoryPath, 0.8f)
                .WithPosition(Dim.Px(BackButtonSize + HeaderGap), Dim.Px(HeaderTop));
            _explorerContainer.Append(_currentPathText);

            _fileList = UIFactory.Create<UIList>(Dim.Fill(-20f), Dim.Fill(-60f))
                .WithTop(Dim.Px(40f));
            _explorerContainer.Append(_fileList);

            UIScrollbar scrollbar = new UIScrollbar()
                .WithHeight(Dim.Fill(-60f))
                .WithTop(Dim.Px(40f))
                .WithHAlign(1f);
            scrollbar.SetView(100f, 1000f);
            _explorerContainer.Append(scrollbar);
            _fileList.SetScrollbar(scrollbar);

            RefreshDirectoryView();
        }

        private void RefreshDirectoryView()
        {
            _fileList.Clear();
            _currentPathText.SetText(CurrentDirectoryPath);

            try
            {
                DirectoryInfo parentDir = Directory.GetParent(CurrentDirectoryPath);
                if (parentDir != null)
                {
                    AddExplorerItem(".. [Go Up A Folder]", () =>
                    {
                        CurrentDirectoryPath = parentDir.FullName;
                        RefreshDirectoryView();
                    }, () => { }, Color.Yellow);
                }
                string[] subDirectories = Directory.GetDirectories(CurrentDirectoryPath);
                foreach (string dir in subDirectories)
                {
                    string dirName = Path.GetFileName(dir);
                    AddExplorerItem($"📁 {dirName}", () =>
                    {
                        CurrentDirectoryPath = dir;
                        RefreshDirectoryView();
                    },
                    () =>
                    {
                        OnLocationSelected(dir);
                    }, Color.LightBlue);
                }

                string[] files = Directory.GetFiles(CurrentDirectoryPath, "*.png");
                foreach (string filePath in files)
                {
                    string fileName = Path.GetFileName(filePath);
                    AddExplorerItem($"{fileName}", () =>
                    {
                        OnLocationSelected(filePath);
                    },
                    () =>
                    {
                        OnLocationSelected(filePath);
                    }, Color.White);
                }
            }
            catch (UnauthorizedAccessException)
            {
                AddExplorerItem("[Access Denied - Go Back]", () =>
                {
                    CurrentDirectoryPath = Directory.GetParent(CurrentDirectoryPath)?.FullName ?? Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
                    RefreshDirectoryView();
                }, () => { }, Color.Red);
            }
        }

        private void AddExplorerItem(string text, Action onClickAction, Action onSelectAction, Color textColor)
        {
            UIPanel rowElement = UIFactory.Create<UIPanel>(Dim.Fill(), Dim.Px(35f));
            rowElement.BackgroundColor = new Color(63, 82, 151) * 0.4f;

            UIText label = new UIText(text)
                .WithLeft(Dim.Px(5f))
                .WithVAlign(0.5f);
            label.TextColor = textColor;
            rowElement.Append(label);

            UIImageButton selectButton = new UIImageButton(TextureFetcher.ConfirmChoiceButton)
                .WithSize(Dim.Px(30f), Dim.Px(30f))
                .WithLeft(Dim.Px(-5f))
                .WithAlign(1f, 0.5f);

            selectButton.OnLeftClick += (s, e) =>
            {
                onSelectAction?.Invoke();
            };
            rowElement.Append(selectButton);

            rowElement.OnLeftClick += (evt, element) => onClickAction?.Invoke();

            _fileList.Add(rowElement);
        }

        private void OnLocationSelected(string fullFilePath)
        {
            FileSelected?.Invoke(fullFilePath);
        }

        /// <summary>The "<" button; hovering it says where it goes.</summary>
        private sealed class BackButton : LabeledButton
        {
            private readonly string _hoverText;

            public BackButton(string hoverText) : base(BackButtonText, BackButtonSize, BackButtonSize, BackButtonTextScale)
            {
                _hoverText = hoverText;
            }

            protected override void DrawSelf(Microsoft.Xna.Framework.Graphics.SpriteBatch spriteBatch)
            {
                base.DrawSelf(spriteBatch);
                if (IsMouseHovering)
                    Main.instance.MouseText(_hoverText);
            }
        }
    }
}
