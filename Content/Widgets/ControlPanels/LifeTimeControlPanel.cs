using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Terraria.GameContent.UI.Elements;
using Terraria.UI;

namespace ZensLiveWorkshop.Content.Widgets.ControlPanels
{
    internal class LifeTimeControlPanel : UIElement
    {

        public UIPanel BackgroundPanel;

        public override void OnInitialize()
        {
            BackgroundPanel = new UIPanel();
            BackgroundPanel.Width.Set(0, 1f);
            BackgroundPanel.Height.Set(0, 1f);
            Append(BackgroundPanel);
        }
    }
}
