using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Terraria.UI;


namespace ZensLiveWorkshop.Content.Widgets.ControlPanels
{

    /// <summary>
    /// CLass that creates an instance of a given control panel. Used to cycle through the menus with the menu buttons
    /// </summary>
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
