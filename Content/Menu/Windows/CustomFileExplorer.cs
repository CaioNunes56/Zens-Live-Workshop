using Microsoft.Xna.Framework;
using System;
using System.IO;
using Terraria;
using Terraria.GameContent.UI.Elements;
using Terraria.IO;
using Terraria.UI;
using ZensLiveWorkshop.Content.DataControl;

namespace ZensLiveWorkshop.Content.Menu.Windows
{
    public class CustomFileExplorer : UIState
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

            _explorerContainer = new UIPanel();
            _explorerContainer.Width.Set(500f, 0f);
            _explorerContainer.Height.Set(400f, 0f);
            _explorerContainer.HAlign = 0.5f;
            _explorerContainer.VAlign = 0.5f;
            Append(_explorerContainer);

            _currentPathText = new UIText(CurrentDirectoryPath, 0.8f);
            _currentPathText.Top.Set(10f, 0f);
            _currentPathText.Left.Set(10f, 0f);
            _explorerContainer.Append(_currentPathText);

            _fileList = new UIList();
            _fileList.Width.Set(-20f, 1f);
            _fileList.Height.Set(-60f, 1f);
            _fileList.Top.Set(40f, 0f);
            _explorerContainer.Append(_fileList);

            UIScrollbar scrollbar = new UIScrollbar();
            scrollbar.SetView(100f, 1000f);
            scrollbar.Height.Set(-60f, 1f);
            scrollbar.Top.Set(40f, 0f);
            scrollbar.HAlign = 1f;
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
            UIPanel rowElement = new UIPanel();
            rowElement.Width.Set(0f, 1f);
            rowElement.Height.Set(35f, 0f);
            rowElement.BackgroundColor = new Color(63, 82, 151) * 0.4f;

            UIText label = new UIText(text);
            label.TextColor = textColor;
            label.VAlign = 0.5f;
            label.Left.Set(5f, 0f);
            rowElement.Append(label);

            UIImageButton selectButton = new(TextureFetcher.ConfirmChoiceButton);
            selectButton.VAlign = 0.5f;
            selectButton.HAlign = 1f;

            selectButton.Width.Set(30f, 0f);
            selectButton.Height.Set(30f, 0f);

            selectButton.Left.Set(-5f, 0f);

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
