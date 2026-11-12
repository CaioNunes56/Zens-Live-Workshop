using Microsoft.Xna.Framework.Graphics;
using System;
using System.IO;
using Terraria;
using Terraria.GameContent.UI.Elements;
using Terraria.UI;
using ZensLiveWorkshop.Content.CodeGeneration;
using ZensLiveWorkshop.Content.Previewer;
using ZensLiveWorkshop.Content.UI.Components;
using ZensLiveWorkshop.Content.UI.Components.Layout;
using ZensLiveWorkshop.Content.UI.SpriteCutter;
using ZensLiveWorkshop.Content.Utilities;
using ZensLiveWorkshop.Content.Workshop;

namespace ZensLiveWorkshop.Content.UI.SpritePicker
{
    /// <summary>
    /// The sprites of a weapon class's input folder as a scrollable list of <see cref="SpriteFileRow"/>s (one per .png,
    /// by name) under a header: "Sprites in {folder relative to the save path}" (the full path on hover) and a Refresh
    /// button that rescans the folder; an optional title above it. An empty folder shows one row saying where to put the
    /// files. Choosing a row opens the <see cref="SpriteCutterWindow"/> as a modal popup over this element; Confirm
    /// raises <see cref="SpriteChosen"/> with the file and its cut, Cancel goes back to the list as it was. It doesn't
    /// store the result anywhere: the owner decides (the projectile's own sprite in CreationSelectionWindow, a Transform
    /// Block's sprite). Row textures come from <see cref="PreviewTextureCache"/> (shared, never disposed here).
    /// Size it at least as large as the cutter (<see cref="SpriteCutterWindow.WindowWidth"/> x
    /// <see cref="SpriteCutterWindow.WindowHeight"/>) so the cutter fits inside.
    /// </summary>
    internal class SpritePickerWindow : UIElement, ICancellable
    {
        private const float TitleTextScale = 0.6f;
        private const float FolderTextScale = 0.8f;
        private const float HeaderHeight = 36f;
        private const float HeaderGap = 10f;
        private const float SectionGap = 8f;
        /// <summary>Space between two rows (the sketch's gap).</summary>
        private const float RowSpacing = 10f;
        private const float ScrollbarWidth = 15f;
        private const float ScrollbarGap = 5f;
        private const float ButtonWidth = 140f;
        private const float ButtonHeight = 36f;
        private const float ButtonTextScale = 0.9f;
        private const float RefreshButtonWidth = 110f;
        private const float EmptyTextScale = 0.85f;
        private const string CancelText = "Cancel";
        private const string RefreshText = "Refresh";
        private const string FolderTitleFormat = "Sprites in {0}";
        private const string EmptyFolderFormat = "No .png files yet. Put your sprite sheets in {0} and press Refresh.";

        private readonly SupportedWeaponClass _weaponClass;
        private readonly string _title;
        private readonly bool _showCancelButton;
        private readonly string _currentPath;
        private readonly string _folder;
        private UIList _list;
        /// <summary>The line naming the folder (the title line when no title was given): the full path on hover.</summary>
        private UIText _folderText;
        /// <summary>The open sprite cutter popup, or null. At most one at a time.</summary>
        private ModalPopup _spriteCutterPopup;

        /// <summary>The user chose a sprite and confirmed its cut: (file path, cut).</summary>
        public event Action<string, SpriteSheetCut> SpriteChosen;

        /// <summary>The Cancel button was clicked (only shown when asked for).</summary>
        public event Action Cancelled;

        /// <summary>Same as the Cancel button (Escape in the arena, <see cref="ICancellable"/>).</summary>
        public void Cancel() => Cancelled?.Invoke();

        /// <param name="title">Shown above the folder line; null for none (the folder line is then the title).</param>
        /// <param name="showCancelButton">Adds a Cancel button under the list that raises <see cref="Cancelled"/>.</param>
        /// <param name="currentPath">The sprite file already in use, its row drawn as current; null for none.</param>
        public SpritePickerWindow(SupportedWeaponClass weaponClass, string title = null, bool showCancelButton = false, string currentPath = null)
        {
            _weaponClass = weaponClass;
            _title = title;
            _showCancelButton = showCancelButton;
            _currentPath = currentPath;
            _folder = WeaponCompiler.InputFolder(weaponClass);
        }

        public override void OnInitialize()
        {
            base.OnInitialize();

            StackPanel layout = new StackPanel().WithSize(Dim.Fill(), Dim.Fill());

            string folderTitle = string.Format(FolderTitleFormat, Path.GetRelativePath(Main.SavePath, _folder));
            Row header = new Row(HeaderGap) { AutoHeight = false };
            header.Height.Set(HeaderHeight, 0f);
            UIText headerText = new UIText(_title ?? folderTitle, TitleTextScale, large: true).WithVAlign(0.5f);
            header.InsertFillingChild(headerText);
            LabeledButton refresh = new LabeledButton(RefreshText, RefreshButtonWidth, HeaderHeight, ButtonTextScale);
            refresh.OnLeftClick += (evt, element) => RebuildRows();
            header.InsertChild(refresh);
            layout.InsertChild(header);

            if (_title != null)
            {
                _folderText = new UIText(folderTitle, FolderTextScale);
                layout.InsertChild(_folderText);
            }
            else
            {
                _folderText = headerText;
            }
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
                LabeledButton cancel = new LabeledButton(CancelText, ButtonWidth, ButtonHeight, ButtonTextScale).WithHAlign(0.5f);
                cancel.OnLeftClick += (evt, element) => Cancelled?.Invoke();
                layout.InsertChild(cancel);
            }

            Append(layout);
            RebuildRows();
        }

        /// <summary>Rescans the folder and rebuilds the rows (first build and Refresh).</summary>
        private void RebuildRows()
        {
            _list.Clear();

            string[] files = WeaponCompiler.FetchUploadedWeaponSprites(_weaponClass);
            if (files.Length == 0)
            {
                _list.Add(BuildEmptyRow());
                return;
            }

            foreach (string filePath in files)
            {
                // Null when the file can't be read: the row says so and can't be picked (the old card crashed here).
                Texture2D texture = PreviewTextureCache.Get(filePath);
                bool current = _currentPath != null && string.Equals(filePath, _currentPath, StringComparison.OrdinalIgnoreCase);
                SpriteFileRow row = new SpriteFileRow(filePath, texture, current);
                // Choosing a sprite first opens the sprite cutter; the selection only continues on Confirm.
                row.Selected += OpenSpriteCutter;
                row.Activate();
                _list.Add(row);
            }
        }

        /// <summary>The empty folder's one row: where to put the files. Not clickable.</summary>
        private UIPanel BuildEmptyRow()
        {
            UIPanel row = UIFactory.Create<UIPanel>(Dim.Fill(), Dim.Px(SpriteFileRow.RowHeight));
            UIText message = new UIText(string.Format(EmptyFolderFormat, _folder), EmptyTextScale).WithWidth(Dim.Fill());
            message.IsWrapped = true;
            row.Append(message);
            row.Activate();
            return row;
        }

        protected override void DrawSelf(SpriteBatch spriteBatch)
        {
            base.DrawSelf(spriteBatch);
            if (_folderText != null && _folderText.IsMouseHovering)
                Main.instance.MouseText(_folder);
        }

        /// <summary>
        /// Shows the sprite cutter as a modal popup over this element. It starts at 1 x 1, which is the same as
        /// choosing the sprite directly.
        /// </summary>
        private void OpenSpriteCutter(string spritePath)
        {
            if (_spriteCutterPopup != null)
                return;

            // The cutter's own copy of the sprite (disposed with it); the rows draw the cached one.
            Texture2D texture = TextureFileLoader.Load(spritePath);
            SpriteCutterWindow cutter = new SpriteCutterWindow(texture, Path.GetFileName(spritePath), SpriteSheetCut.Whole(texture.Width, texture.Height));

            cutter.Confirmed += cut =>
            {
                CloseSpriteCutter(texture);
                SpriteChosen?.Invoke(spritePath, cut);
            };
            cutter.Cancelled += () => CloseSpriteCutter(texture);

            // Appended last: drawn on top of the list and hit first by the mouse (ui-modal-popup).
            _spriteCutterPopup = new ModalPopup(cutter);
            Append(_spriteCutterPopup);
            _spriteCutterPopup.Activate();
            _spriteCutterPopup.Recalculate();
        }

        private void CloseSpriteCutter(Texture2D texture)
        {
            _spriteCutterPopup?.Close();
            _spriteCutterPopup = null;
            texture.Dispose();
        }
    }
}
