using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Terraria.UI;


namespace ZensLiveWorkshop.Content.UI.ControlPanels
{

    /// <summary>
    /// CLass that creates an instance of a given control panel. Used to cycle through the menus with the menu buttons
    /// </summary>
    public class ControlPanelFactory
    {
        public UIElement CreateMenu(ControlPanelType type)
        {
            return type switch
            {
                ControlPanelType.Temp => new LifetimeControlPanel(),
                ControlPanelType.ProjectileMotion => new ProjectileMotionPanel(),
                ControlPanelType.LifeTime => new TimelineControlPanel(),
                ControlPanelType.None => null,
                _ => throw new ArgumentException()
            };
        }
    }
}
