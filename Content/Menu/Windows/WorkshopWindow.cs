using Microsoft.Xna.Framework;
using System;
using Terraria.GameContent.UI.Elements;
using Terraria.UI;
using ZensLiveWorkshop.Content.DataControl;
using ZensLiveWorkshop.Content.LogicElements.ActionBlock;
using ZensLiveWorkshop.Content.UIComponents.ActionBlocks;
using ZensLiveWorkshop.Content.Widgets.ControlPanels;
using ZensLiveWorkshop.Content.Widgets.PlayerPreview;
namespace ZensLiveWorkshop.Content.Menu.Windows
{
    internal class WorkshopWindow : UIState
    {
        public UIPanel BackgroundPanel;
        public UIText ScreenHeader;
        private PlayerPreviewerState previewer;
        private ProjectileMotionPanel motionPanel;
        private TempControlPanel tempPanel;
        private UIElement topMenu;
        private UIImageButton topMenuToggleButton;
        private LifeTimeControlPanel lifeTimeControlPanel;
        public ActionBlockPicker actionBlockPicker;

        private bool menuVisible = true;


        public override void OnInitialize()
        {
            topMenu = new();
            lifeTimeControlPanel = UIManager.CreateNewWidget<LifeTimeControlPanel>(0.5f, 0, 0.9f, 0.8f);
            actionBlockPicker = UIManager.CreateNewWidget<ActionBlockPicker>(0.5f, 1f, 0.9f, 0.1f);
            actionBlockPicker.OnBlockPicked += (ActionBlock obj) =>
            {
                lifeTimeControlPanel.AddActionBlock(obj);
            };
            topMenuToggleButton = new UIImageButton(TextureFetcher.TopMenuToggleButtonTexture);

            topMenuToggleButton.OnLeftClick += (evt, element) =>
            {

                menuVisible = !menuVisible;

                BackgroundPanel.RemoveAllChildren();

                if (menuVisible)
                {

                    BackgroundPanel.Append(previewer);
                    BackgroundPanel.Append(topMenu);
                }
                else
                {

                    BackgroundPanel.Append(lifeTimeControlPanel);

                    lifeTimeControlPanel.RebuildLanes();


                    BackgroundPanel.Append(actionBlockPicker);
                }

                BackgroundPanel.Append(topMenuToggleButton);
                Recalculate();

            };
            topMenuToggleButton.Width.Set(0, 0.05f);
            topMenuToggleButton.Height.Set(0, 0.05f);
            topMenuToggleButton.Left.Set(0, 0.95f);
            topMenuToggleButton.Top.Set(0, 0.05f);

            topMenu.Height.Set(0, 0.35f);
            topMenu.Width.Set(0, 1f);

            previewer = new PlayerPreviewerState();


            motionPanel = UIManager.CreateNewWidget<ProjectileMotionPanel>(0, 0, 0.3f, 1f);
            tempPanel = UIManager.CreateNewWidget<TempControlPanel>(1f, 0, 0.68f, 1f);
            BackgroundPanel = UIManager.CreateNewWidget<UIPanel>(0.5f, 0.5f, 0.9f, 0.8f);


            topMenu.Append(tempPanel);
            topMenu.Append(motionPanel);
            topMenu.Append(topMenuToggleButton);

            BackgroundPanel.Append(previewer);
            BackgroundPanel.Append(topMenu);


            Append(BackgroundPanel);
        }

        private void ActionBlockPicker_OnBlockPicked1(ActionBlockButton obj)
        {
            throw new NotImplementedException();
        }

        private void ActionBlockPicker_OnBlockPicked(ActionBlockButton obj)
        {
            throw new NotImplementedException();
        }

        public override void Update(GameTime gameTime)
        {
            base.Update(gameTime);

            if (menuVisible)
            {
                topMenu.Top.Set(0, 0.05f);
            }
            else
            {
                topMenu.Top.Set(-topMenu.Height.Pixels, 0.05f);
            }

        }



    }
}
