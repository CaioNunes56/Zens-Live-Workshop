using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Terraria.UI;


namespace ZensLiveWorkshop.Content.Widgets.ControlPanels
{
    public class ControlPanelManager
    {
        public UIElement CreateMenu(ControlPanelType type)
        {
            return type switch
            {
                ControlPanelType.Temp => new TempControlPanel(),
                ControlPanelType.ProjectileMotion => new ProjectileMotionPanel(),
                ControlPanelType.LifeTime => new LifeTimeControlPanel(),
                ControlPanelType.None => null,
                _ => throw new ArgumentException()
            };
        }
    }
}
