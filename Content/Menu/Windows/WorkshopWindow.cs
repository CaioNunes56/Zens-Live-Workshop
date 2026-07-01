using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Terraria.GameContent.UI.Elements;
using Terraria.UI;
using Microsoft.Xna.Framework;
using Terraria;
using ZensLiveWorkshop.Content.Widgets;
using ZensLiveWorkshop.Content.Widgets.PlayerPreview;
using ZensLiveWorkshop.Content.Widgets.ControlPanels;
using ZensLiveWorkshop.Content.UIComponents.ActionBlocks;
namespace ZensLiveWorkshop.Content.Menu.Windows
{
    internal class WorkshopWindow : UIState
    {
        public UIPanel BackgroundPanel;
        public UIText ScreenHeader;
        private PlayerPreviewerState previewer;
        private ProjectileMotionPanel motionPanel;
        private ProjectileLifetimePanel lifetimePanel;
        

        public override void OnInitialize()
        {
            
            previewer = new PlayerPreviewerState();
            motionPanel = new();
            lifetimePanel = new();
            


            BackgroundPanel = new UIPanel();

      
            BackgroundPanel.Width.Set(0, 0.9f);
            BackgroundPanel.Height.Set(0f, 0.8f);
            BackgroundPanel.HAlign = 0.5f;
            BackgroundPanel.VAlign = 0.5f;

            
            BackgroundPanel.Append(previewer);
            
            BackgroundPanel.Append(lifetimePanel);

            BackgroundPanel.Append(motionPanel);






            Append(BackgroundPanel);
        }

        
    }
}
