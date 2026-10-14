using Microsoft.Xna.Framework;
using System;
using System.IO;
using Terraria;
using Terraria.GameContent.UI.Elements;
using Terraria.IO;
using Terraria.UI;

namespace ZensLiveWorkshop.Content.UI.Windows
{
    public class FileExplorerWindow : UIState
    {
        private UIPanel _explorerContainer;
        private UIList _fileList;
        private UIText _currentPathText;

        public string SelectedPath { get; private set; }

        public string CurrentDirectoryPath { get; private set; }

        public event Action<string> FileSelected;

        public override void OnInitialize()
        {
            CurrentDirectoryPath = Main.SavePath;

            _explorerContainer = UIFactory.Create<UIPanel>(Dim.Px(500f), Dim.Px(400f))
                .WithAlign(0.5f, 0.5f);
            Append(_explorerContainer);

            _currentPathText = new UIText(CurrentDirectoryPath, 0.8f)
                .WithPosition(Dim.Px(10f), Dim.Px(10f));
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
    }
}
