using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Terraria.GameContent.UI.Elements;
using Terraria.UI;
using Microsoft.Xna.Framework;

namespace ZensLiveWorkshop.Content.Menu
{
    internal class WorkshopWindow : UIState
    {
        public UIPanel BackgroundPanel;
        public UIText ScreenHeader;

        public override void OnInitialize()
        {
            
            BackgroundPanel = new UIPanel();

      
            BackgroundPanel.Width.Set(0, 0.8f);
            BackgroundPanel.Height.Set(0f, 0.6f);
            BackgroundPanel.HAlign = 0.5f; 
            BackgroundPanel.VAlign = 0.5f;

            ScreenHeader = new UIText("WORKSHOP MANAGER", 1.2f, large: false);
            ScreenHeader.HAlign = 0.5f; 
            ScreenHeader.Top.Set(20f, 0f); 
            ScreenHeader.TextColor = Color.Gold; 

           
            BackgroundPanel.Append(ScreenHeader);
            Append(BackgroundPanel);
        }
    }
}
