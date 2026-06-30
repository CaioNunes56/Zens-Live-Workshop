using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Terraria.GameContent.UI.Elements;
using Terraria.UI;
using ZensLiveWorkshop.Content.UIComponents;
using Microsoft.Xna.Framework;

namespace ZensLiveWorkshop.Content.Widgets.ControlPanels
{
    internal class ProjectileLifetimePanel : UIState
    {
        public UIPanel BackgroundPanel;
        public UIText ScreenHeader;

   


        public override void OnInitialize()
        {


            BackgroundPanel = new UIPanel();
     

            BackgroundPanel.Width.Set(0, 0.68f);
            BackgroundPanel.Height.Set(0f, 0.35f);
            BackgroundPanel.HAlign = 1f;
            BackgroundPanel.VAlign = 0f;

            ScreenHeader = new UIText("LifeTime Panel", 0.8f, large: false);
            ScreenHeader.HAlign = 0.5f;
            ScreenHeader.Top.Set(20f, 0f);
            ScreenHeader.TextColor = Color.Gold;


            BackgroundPanel.Append(ScreenHeader);
         


            Append(BackgroundPanel);
        }
    }
}
