using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using Terraria.GameContent.UI.Elements;
using Terraria.UI;
using ZensLiveWorkshop.Content.UI.Components;
using ZensLiveWorkshop.Content.Workshop;

namespace ZensLiveWorkshop.Content.UI.Windows
{
    internal class ClassSelectionWindow : UIElement
    {
        private readonly List<UIPanel> _weaponClassPanels = new();
        private UIPanel _backgroundPanel;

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
                // Remembered so later sprite choices (Transform Block) list the same input folder.
                WorkshopValues.SelectedWeaponClass = weaponClass;
                _backgroundPanel.RemoveAllChildren();
                ShowWeaponSpriteSelectionMenu(weaponClass);
            };

            return weaponPanel;

            // --- Commented-out / temporary code ---
            //weaponIcon.SetPadding(10f);
            //weaponIcon.ImageScale = 3;
        }

        /// <summary>
        /// Lists the class's sprites (SpritePickerWindow: choosing one opens the sprite cutter). Confirming the cut
        /// stores it in WorkshopValues.ProjectileSpriteCut and continues with the selected sprite (CardSelected).
        /// </summary>
        private void ShowWeaponSpriteSelectionMenu(SupportedWeaponClass selectedClass)
        {
            SpritePickerWindow picker = new SpritePickerWindow(selectedClass).WithSize(Dim.Fill(), Dim.Fill());
            picker.SpriteChosen += (spritePath, cut) =>
            {
                WorkshopValues.ProjectileSpriteCut = cut;
                CardSelected?.Invoke(spritePath);
            };

            _backgroundPanel.Append(picker);
            picker.Activate();
            _backgroundPanel.Recalculate();
        }
    }
}
