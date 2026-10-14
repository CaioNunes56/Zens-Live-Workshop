using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using Terraria.GameContent.UI.Elements;
using Terraria.UI;
using ZensLiveWorkshop.Content.CodeGeneration;
using ZensLiveWorkshop.Content.UI.Components;
using ZensLiveWorkshop.Content.UI.SpriteCutter;
using ZensLiveWorkshop.Content.Utilities;
using ZensLiveWorkshop.Content.Workshop;

namespace ZensLiveWorkshop.Content.UI.Windows
{
    internal class ClassSelectionWindow : UIElement
    {
        private readonly List<UIPanel> _weaponClassPanels = new();
        private UIPanel _backgroundPanel;
        /// <summary>The open sprite cutter popup, or null. At most one at a time.</summary>
        private ModalPopup _spriteCutterPopup;

        public event Action<string> CardSelected;
        private event Action ResetStateCall;

        public override void OnInitialize()
        {
            base.OnInitialize();

            _backgroundPanel = UIFactory.Create<UIPanel>(Dim.Fill(), Dim.Fill()).WithAlign(0.5f, 0.5f);
            SetupMenu();
            ShowPanels();
            Append(_backgroundPanel);
        }

        public override void Update(GameTime gameTime)
        {
            base.Update(gameTime);

            // --- Commented-out / temporary code ---
            //LogCollector.LogHierarchy(_backgroundPanel, 1);
        }

        private void SetupMenu()
        {
            UIPanel panel;
            int count = -1;
            float cardWidthPct = 1f / Enum.GetValues<SupportedWeaponClass>().Length;
            foreach (SupportedWeaponClass weaponClass in Enum.GetValues<SupportedWeaponClass>())
            {
                panel = CreateWeaponClassCard(weaponClass);

                if (panel == null)
                {
                    continue;
                }
                count++;
                panel
                    .WithSize(Dim.Pct(cardWidthPct), Dim.Fill())
                    .WithLeft(Dim.Pct(cardWidthPct * count));

                _weaponClassPanels.Add(panel);
            }
        }

        private void ShowPanels()
        {
            foreach (var panel in _weaponClassPanels)
            {
                _backgroundPanel.Append(panel);
            }
        }

        private UIPanel CreateWeaponClassCard(SupportedWeaponClass weaponClass)
        {
            UIPanel weaponPanel = new();
            Asset<Texture2D> icon = TextureFetcher.GetMenuCreationCardTexture(weaponClass);

            if (icon is null)
            {
                return null;
            }
            UIImage weaponIcon = new UIImage(TextureFetcher.GetMenuCreationCardTexture(weaponClass))
                .WithSize(Dim.Px(0f), Dim.Px(0f))
                .WithAlign(0.5f, 0f);

            string label = weaponClass.ToString();

            UIText panelLabel = new UIText(label, 2, true).WithAlign(0.5f, 1f);

            weaponPanel.Append(panelLabel);
            weaponPanel.Append(weaponIcon);

            weaponPanel.OnLeftClick += (evt, args) =>
            {
                _backgroundPanel.RemoveAllChildren();
                ShowWeaponSpriteSelectionMenu(weaponClass);
            };

            return weaponPanel;

            // --- Commented-out / temporary code ---
            //weaponIcon.SetPadding(10f);
            //weaponIcon.ImageScale = 3;
        }

        /// <summary>
        /// Shows the sprite cutter as a modal popup over this window. Confirm stores the cut in
        /// WorkshopValues.ProjectileSpriteCut and continues with the selected sprite (CardSelected); Cancel goes back
        /// to the list. It starts at 1 x 1, which is the same as selecting the sprite directly.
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
                WorkshopValues.ProjectileSpriteCut = cut;
                CardSelected?.Invoke(spritePath);
            };
            cutter.Cancelled += () => CloseSpriteCutter(texture);

            // Appended last: drawn on top of the window and hit first by the mouse (ui-modal-popup).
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

        private void ShowWeaponSpriteSelectionMenu(SupportedWeaponClass selectedClass)
        {
            UIList cardList = UIFactory.Create<UIList>(Dim.Fill(-30f), Dim.Fill(-20f))
                .WithPosition(Dim.Px(10f), Dim.Px(10f));
            cardList.ListPadding = 5f;

            UIScrollbar scrollbar = UIFactory.Create<UIScrollbar>(Dim.Px(15f), Dim.Fill(-20f))
                .WithPosition(Dim.Fill(-20f), Dim.Px(10f));

            cardList.SetScrollbar(scrollbar);

            string[] pngFiles = WeaponCompiler.FetchUploadedWeaponSprites(selectedClass);
            foreach (string filePath in pngFiles)
            {
                SpriteSelectionCard card = new SpriteSelectionCard(filePath);

                // Choosing a sprite first opens the sprite cutter; the selection only continues on Confirm.
                card.CardSelected += OpenSpriteCutter;

                card.Activate();

                cardList.Add(card);
            }

            _backgroundPanel.Recalculate();

            _backgroundPanel.Append(cardList);
            _backgroundPanel.Append(scrollbar);

            LogCollector.LogHierarchy(_backgroundPanel, 1);

            _backgroundPanel.RecalculateChildren();
            _backgroundPanel.Recalculate();

            cardList.Recalculate();

            scrollbar.Recalculate();
            _backgroundPanel.Recalculate();
        }
    }
}
