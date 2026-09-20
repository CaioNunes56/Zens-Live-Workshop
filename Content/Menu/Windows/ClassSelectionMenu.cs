using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using Terraria.GameContent.UI.Elements;
using Terraria.UI;
using ZensLiveWorkshop.Content.DataControl;
using ZensLiveWorkshop.Content.UIComponents;


namespace ZensLiveWorkshop.Content.Menu.Windows
{
    internal class ClassSelectionMenu : UIElement
    {

        UIPanel _backgroundPanel;
        List<UIPanel> _weaponClassPanels = new();
        public event Action<string> CardSelected;
        public event Action _resetStateCall;    
        public override void OnInitialize()
        {
            base.OnInitialize();

            _backgroundPanel = UIManager.CreateNewWidget<UIPanel>(0.5f, 0.5f, 1f, 1f);
            SetupMenu();
            ShowPanels();
            Append(_backgroundPanel);

        }

        private void ShowPanels()
        {
            foreach (var panel in _weaponClassPanels)
            {
                _backgroundPanel.Append(panel);
            }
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
                panel.Height.Set(0f, 1f);
                count++;
                panel.Width.Set(0f, cardWidthPct);
                panel.Left.Set(0f, cardWidthPct * count);


                _weaponClassPanels.Add(panel);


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
            UIImage weaponIcon = UIManager.CreateNewImageWidget(TextureFetcher.GetMenuCreationCardTexture(weaponClass), 0.5f, 0f, 0f, 0f);
            //weaponIcon.SetPadding(10f);

            string label = weaponClass.ToString();

            UIText panelLabel = new(label, 2, true);
            panelLabel.HAlign = 0.5f;
            panelLabel.VAlign = 1f;



            //weaponIcon.ImageScale = 3;


            weaponPanel.Append(panelLabel);
            weaponPanel.Append(weaponIcon);

            weaponPanel.OnLeftClick += (evt, args) =>
            {
                _backgroundPanel.RemoveAllChildren();
                ShowWeaponSpriteSelectionMenu(weaponClass);
            };

            return weaponPanel;

        }

        private void ShowWeaponSpriteSelectionMenu(SupportedWeaponClass selectedClass)
        {
            

            UIList _cardList = new UIList();
            _cardList.Left.Set(10f, 0f);
            _cardList.Top.Set(10f, 0f);
            _cardList.Width.Set(-30f, 1f);
            _cardList.Height.Set(-20f, 1f);
            _cardList.ListPadding = 5f;

            UIScrollbar _scrollbar = new UIScrollbar();
            _scrollbar.Left.Set(-20f, 1f);
            _scrollbar.Top.Set(10f, 0f);
            _scrollbar.Width.Set(15f, 0f);
            _scrollbar.Height.Set(-20f, 1f);


            _cardList.SetScrollbar(_scrollbar);

            
            string[] pngFiles = WeaponCompiler.FetchUploadedWeaponSprites(selectedClass);
            foreach (string filePath in pngFiles)
            {
                SpriteSelectionCard card = new SpriteSelectionCard(filePath);


                card.OnCardSelected += (path) =>
                {
                    CardSelected?.Invoke(path);
                };

                card.Activate();

                _cardList.Add(card);

            }

            

            
            _backgroundPanel.Recalculate();

            _backgroundPanel.Append(_cardList);
            _backgroundPanel.Append(_scrollbar);

            LogCollector.LogHierarchy(_backgroundPanel, 1);

            //_backgroundPanel.RecalculateChildren();
            //_backgroundPanel.Recalculate();

            

            //_cardList.Recalculate();

            
            //_scrollbar.Recalculate();
            //_backgroundPanel.Recalculate();
        }

        public override void Update(GameTime gameTime)
        {
            base.Update(gameTime);
            //LogCollector.LogHierarchy(_backgroundPanel, 1);
        }

    }
}
