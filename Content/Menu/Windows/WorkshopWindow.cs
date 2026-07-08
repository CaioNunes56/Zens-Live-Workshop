using Microsoft.Xna.Framework;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Terraria;
using Terraria.GameContent.UI.Elements;
using Terraria.UI;
using ZensLiveWorkshop.Content.DataControl;
using ZensLiveWorkshop.Content.UIComponents.ActionBlocks;
using ZensLiveWorkshop.Content.UIComponents.TimeLineAssets;
using ZensLiveWorkshop.Content.Widgets;
using ZensLiveWorkshop.Content.Widgets.ControlPanels;
using ZensLiveWorkshop.Content.Widgets.PlayerPreview;
using ZensLiveWorkshop.Content.LogicElements.ActionBlock;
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
            lifeTimeControlPanel = new();
            actionBlockPicker = new();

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
                    //lifeTimeControlPanel._timeLineBlockLanes.Add(new TimeLineBlockLane());
                    //lifeTimeControlPanel._timeLineBlockLanes.Add(new TimeLineBlockLane());
                    //lifeTimeControlPanel._timeLineBlockLanes.Add(new TimeLineBlockLane());
                    lifeTimeControlPanel.Width.Set(0, 0.9f);
                    lifeTimeControlPanel.Height.Set(0, 0.8f);
                    lifeTimeControlPanel.HAlign = 0.5f;
                    
                    BackgroundPanel.Append(lifeTimeControlPanel);

                    lifeTimeControlPanel.RebuildLanes();

                    actionBlockPicker.Width.Set(0, 0.9f);
                    actionBlockPicker.Height.Set(0,0.1f);  
                    actionBlockPicker.VAlign = 1f;

                    actionBlockPicker.OnBlockPicked += (ActionBlock obj) =>
                    {
                        lifeTimeControlPanel.AddActionBlock(obj);
                    }
                    ;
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


            motionPanel = new();
            tempPanel = new();
            
            motionPanel.Width.Set(0, 0.3f);
            motionPanel.Height.Set(0, 1f);

            tempPanel.Width.Set(0, 0.68f);
            tempPanel.Height.Set(0, 1f);



            BackgroundPanel = new UIPanel();

      
            BackgroundPanel.Width.Set(0, 0.9f);
            BackgroundPanel.Height.Set(0f, 0.8f);
            BackgroundPanel.HAlign = 0.5f;
            BackgroundPanel.VAlign = 0.5f;

            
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
