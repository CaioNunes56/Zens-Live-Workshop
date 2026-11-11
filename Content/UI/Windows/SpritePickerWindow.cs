using Microsoft.Xna.Framework.Graphics;
using System;
using System.IO;
using Terraria.GameContent.UI.Elements;
using Terraria.UI;
using ZensLiveWorkshop.Content.CodeGeneration;
using ZensLiveWorkshop.Content.UI.Components;
using ZensLiveWorkshop.Content.UI.Components.Layout;
using ZensLiveWorkshop.Content.UI.SpriteCutter;
using ZensLiveWorkshop.Content.Utilities;
using ZensLiveWorkshop.Content.Workshop;

namespace ZensLiveWorkshop.Content.UI.Windows
{
    /// <summary>
    /// The sprites of a weapon class's input folder as a scrollable list of <see cref="SpriteSelectionCard"/>s.
    /// Choosing one opens the <see cref="SpriteCutterWindow"/> as a modal popup over this element; Confirm raises
    /// <see cref="SpriteChosen"/> with the file and its cut, Cancel goes back to the list. It doesn't store the result
    /// anywhere: the owner decides (the projectile's own sprite in ClassSelectionWindow, a Transform Block's sprite).
    /// Size it at least as large as the cutter (<see cref="SpriteCutterWindow.WindowWidth"/> x
    /// <see cref="SpriteCutterWindow.WindowHeight"/>) so the cutter fits inside.
    /// </summary>
    internal class SpritePickerWindow : UIElement, ICancellable
    {
        private const float TitleTextScale = 0.6f;
        private const float SectionGap = 8f;
        private const float CardSpacing = 5f;
        private const float ScrollbarWidth = 15f;
        private const float ScrollbarGap = 5f;
        private const float ButtonWidth = 140f;
        private const float ButtonHeight = 36f;
        private const float ButtonTextScale = 0.9f;
        private const string CancelText = "Cancel";

        private readonly SupportedWeaponClass _weaponClass;
        private readonly string _title;
        private readonly bool _showCancelButton;
        /// <summary>The open sprite cutter popup, or null. At most one at a time.</summary>
        private ModalPopup _spriteCutterPopup;

        /// <summary>The user chose a sprite and confirmed its cut: (file path, cut).</summary>
        public event Action<string, SpriteSheetCut> SpriteChosen;

        /// <summary>The Cancel button was clicked (only shown when asked for).</summary>
        public event Action Cancelled;

        /// <summary>Same as the Cancel button (Escape in the arena, <see cref="ICancellable"/>).</summary>
        public void Cancel() => Cancelled?.Invoke();

        /// <param name="title">Shown above the list; null for none.</param>
        /// <param name="showCancelButton">Adds a Cancel button under the list that raises <see cref="Cancelled"/>.</param>
        public SpritePickerWindow(SupportedWeaponClass weaponClass, string title = null, bool showCancelButton = false)
        {
            _weaponClass = weaponClass;
            _title = title;
            _showCancelButton = showCancelButton;
        }

        public override void OnInitialize()
        {
            base.OnInitialize();

            StackPanel layout = new StackPanel().WithSize(Dim.Fill(), Dim.Fill());

            if (_title != null)
            {
                layout.InsertChild(new UIText(_title, TitleTextScale, large: true));
                layout.InsertSpace(SectionGap, true);
            }

            UIElement listArea = new UIElement().WithWidth(Dim.Fill());
            UIList cardList = UIFactory.Create<UIList>(Dim.Fill(-(ScrollbarWidth + ScrollbarGap)), Dim.Fill());
            cardList.ListPadding = CardSpacing;
            UIScrollbar scrollbar = UIFactory.Create<UIScrollbar>(Dim.Px(ScrollbarWidth), Dim.Fill()).WithHAlign(1f);
            cardList.SetScrollbar(scrollbar);

            foreach (string filePath in WeaponCompiler.FetchUploadedWeaponSprites(_weaponClass))
            {
                SpriteSelectionCard card = new SpriteSelectionCard(filePath);
                // Choosing a sprite first opens the sprite cutter; the selection only continues on Confirm.
                card.CardSelected += OpenSpriteCutter;
                card.Activate();
                cardList.Add(card);
            }

            listArea.Append(cardList);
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
        }

        /// <summary>
        /// Shows the sprite cutter as a modal popup over this element. It starts at 1 x 1, which is the same as
        /// choosing the sprite directly.
        /// </summary>
        private void OpenSpriteCutter(string spritePath)
        {
            if (_spriteCutterPopup != null)
                return;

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
            // The cutter's own copy of the sprite; the previewer loads its own.
            texture.Dispose();
        }
    }
}
