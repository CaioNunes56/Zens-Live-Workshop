using Microsoft.Xna.Framework;
using System;
using System.ComponentModel;
using Terraria.GameContent.UI.Elements;
using Terraria.UI;
using ZensLiveWorkshop.Content.DataControl;
using ZensLiveWorkshop.Content.LogicElements.ActionBlock;
using ZensLiveWorkshop.Content.UIComponents.ActionBlocks;
using ZensLiveWorkshop.Content.UIComponents.OrganizationalComponents;
using ZensLiveWorkshop.Content.Widgets.ControlPanels;
using ZensLiveWorkshop.Content.Widgets.PlayerPreview;

namespace ZensLiveWorkshop.Content.Menu.Windows
{
    internal class WorkshopWindow : UIElement
    {
        private UIPanel _backgroundPanel;
        private StackPanel _layout;
        private ControlPanelSelector _controlPanelSelector;
        private ControlPanelManager _controlPanelManager;
        private PlayerPreviewerBox _playerPreviewer;
        private UIElement _currentControlPanel;

        public override void OnInitialize()
        {
            _controlPanelSelector = new();
            _backgroundPanel = UIManager.CreateNewWidget<UIPanel>(0.5f, 0.5f, 1f, 1f);

            _layout = new();
            _layout.Width.Set(0, 1);
            _layout.Height.Set(0, 1);
            _controlPanelManager = new();
            _playerPreviewer = new();

            _currentControlPanel = _controlPanelManager.CreateMenu(ControlPanelType.ProjectileMotion);

            _controlPanelSelector.Width.Set(0, 1);
            _controlPanelSelector.Height.Set(50, 0);

            _currentControlPanel.Width.Set(0, 1);
            _currentControlPanel.Height.Set(200, 0);

            _playerPreviewer.Width.Set(0, 1);
            _playerPreviewer.Height.Set(0, 1);

            _backgroundPanel.Append(_layout);
            _backgroundPanel.Append(_playerPreviewer);

            _controlPanelSelector.MenuSelected += (type) =>
            {
                _currentControlPanel = _controlPanelManager.CreateMenu(type);

                if (type == ControlPanelType.LifeTime)
                {
                    ChangeLayoutForTimeLinePanel();
                }
                else
                {
                    ChangeLayoutToDefault();
                }
                RefreshControlPanel();
            };

            Append(_backgroundPanel);

            Refresh();

            // --- Commented-out / temporary code ---

            //controlPanelSelector = UIManager.CreateNewWidget<ControlPanelSelector>(0, 0, 1, 1);

            //topMenu = new();

            //lifeTimeControlPanel = UIManager.CreateNewWidget<LifeTimeControlPanel>(0.5f, 0, 0.9f, 0.8f);
            //actionBlockPicker = UIManager.CreateNewWidget<ActionBlockPicker>(0.5f, 1f, 0.9f, 0.1f);
            //actionBlockPicker.PopulateButtons();

            //actionBlockPicker.OnBlockPicked += (ActionBlock obj) =>
            //{
            //    lifeTimeControlPanel.AddActionBlock(obj);
            //};


            //topMenuToggleButton.OnLeftClick += (evt, element) =>
            //{

            //    menuVisible = !menuVisible;

            //    BackgroundPanel.RemoveAllChildren();

            //    if (menuVisible)
            //    {

            //        BackgroundPanel.Append(previewer);
            //        BackgroundPanel.Append(topMenu);
            //    }
            //    else
            //    {

            //        BackgroundPanel.Append(lifeTimeControlPanel);

            //        lifeTimeControlPanel.RebuildLanes();


            //        BackgroundPanel.Append(actionBlockPicker);
            //    }

            //    BackgroundPanel.Append(topMenuToggleButton);
            //    Recalculate();

            //};
            ////topMenuToggleButton.Width.Set(0, 0.05f);
            ////topMenuToggleButton.Height.Set(0, 0.05f);
            ////topMenuToggleButton.Left.Set(0, 0.95f);
            ////topMenuToggleButton.Top.Set(0, 0.05f);

            //topMenu.Height.Set(0, 0.35f);
            //topMenu.Width.Set(0, 1f);

            //previewer = new PlayerPreviewerState();


            ////motionPanel = UIManager.CreateNewWidget<ProjectileMotionPanel>(0, 0, 0.3f, 1f);
            ////tempPanel = UIManager.CreateNewWidget<TempControlPanel>(1f, 0, 0.68f, 1f);
            //BackgroundPanel = UIManager.CreateNewWidget<UIPanel>(0.5f, 0.5f, 1f, 1f);


            ////topMenu.Append(tempPanel);
            ////topMenu.Append(motionPanel);
            //topMenu.Append(topMenuToggleButton);

            //BackgroundPanel.Append(previewer);
            //BackgroundPanel.Append(topMenu);


            //Append(BackgroundPanel);
        }

        public override void Update(GameTime gameTime)
        {
            base.Update(gameTime);

            // --- Commented-out / temporary code ---

            //if (menuVisible)
            //{
            //    topMenu.Top.Set(0, 0.05f);
            //}
            //else
            //{
            //    topMenu.Top.Set(-topMenu.Height.Pixels, 0.05f);
            //}
        }

        private void RefreshControlPanel()
        {
            if (_currentControlPanel != null)
            {
                _currentControlPanel.Activate();
                _currentControlPanel.Width.Set(0, 1);
                _currentControlPanel.Height.Set(200, 0);
            }

            Refresh();
        }

        private void Refresh()
        {
            _layout.Clear();
            _layout.InsertChild(_controlPanelSelector);

            if (_currentControlPanel != null)
            {
                _layout.InsertChild(_currentControlPanel);
            }
            _playerPreviewer.Activate();
            _layout.InsertFillingChild(_playerPreviewer);
        }

        private void ChangeLayoutForTimeLinePanel()
        {
        }

        private void ChangeLayoutToDefault()
        {
        }

        // --- Commented-out / temporary code ---

        //public UIPanel BackgroundPanel;
        //public UIText ScreenHeader;
        //private PlayerPreviewerState previewer;
        ////private ProjectileMotionPanel motionPanel;
        ////private TempControlPanel tempPanel;
        //private ControlPanelManager topMenu;
        ////private UIImageButton topMenuToggleButton;
        //private LifeTimeControlPanel lifeTimeControlPanel;
        //public ActionBlockPicker actionBlockPicker;

        //private bool menuVisible = true;

        //private bool weaponClassSelection;
    }
}
