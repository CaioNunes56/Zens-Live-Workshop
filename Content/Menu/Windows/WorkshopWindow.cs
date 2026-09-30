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

        private UIPanel backgroundPanel;
        private StackPanel layout;
        private ControlPanelSelector controlPanelSelector;
        private ControlPanelManager controlPanelManager;
        private PlayerPreviewerBox playerPreviewer;
        private UIElement currentControlPanel;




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
        private void RefreshControlPanel()
        {
            if (currentControlPanel != null)
            {
                currentControlPanel.Activate();
                currentControlPanel.Width.Set(0, 1);
                currentControlPanel.Height.Set(200, 0);
                
            }

            Refresh();
        }
        private void Refresh()
        {
            layout.Clear();
            layout.InsertChild(controlPanelSelector);

            if (currentControlPanel != null)
            {
                layout.InsertChild(currentControlPanel);
            }
     
            layout.InsertFillingChild(playerPreviewer);

        }
        public override void OnInitialize()
        {

            controlPanelSelector = new();
            backgroundPanel = UIManager.CreateNewWidget<UIPanel>(0.5f, 0.5f, 1f, 1f);
            //controlPanelSelector = UIManager.CreateNewWidget<ControlPanelSelector>(0, 0, 1, 1);


            layout = new();
            layout.Width.Set(0, 1);
            layout.Height.Set(0, 1);
            controlPanelManager = new();
            playerPreviewer = new();

            currentControlPanel = controlPanelManager.CreateMenu(ControlPanelType.ProjectileMotion);
            

            controlPanelSelector.Width.Set(0, 1);
            controlPanelSelector.Height.Set(50, 0);

            currentControlPanel.Width.Set(0, 1);
            currentControlPanel.Height.Set(200, 0);

            playerPreviewer.Width.Set(0, 1);
            playerPreviewer.Height.Set(0, 0);

  

            backgroundPanel.Append(layout);

            controlPanelSelector.OnMenuSelected += (type) =>
            {
                currentControlPanel = controlPanelManager.CreateMenu(type);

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

            Append(backgroundPanel);

            Refresh();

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

        private void ChangeLayoutForTimeLinePanel()
        {
            playerPreviewer.isResizable = true;
        }

        private  void ChangeLayoutToDefault()
        {
            playerPreviewer.isResizable = false;
        }


        public override void Update(GameTime gameTime)
        {
            base.Update(gameTime);

            //if (menuVisible)
            //{
            //    topMenu.Top.Set(0, 0.05f);
            //}
            //else
            //{
            //    topMenu.Top.Set(-topMenu.Height.Pixels, 0.05f);
            //}

        }



    }
}
