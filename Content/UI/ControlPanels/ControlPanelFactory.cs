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
        /// <summary>Whether the window hands an IPreviewerHost panel the previewer box (the main menu) or not (the arena).</summary>
        private readonly bool _hostsPreviewer;

        public ControlPanelFactory(bool hostsPreviewer)
        {
            _hostsPreviewer = hostsPreviewer;
        }

        public UIElement CreateMenu(ControlPanelType type)
        {
            return type switch
            {
                ControlPanelType.ProjectileMotion => new ProjectileMotionPanel(),
                ControlPanelType.LifeTime => new TimelineControlPanel(_hostsPreviewer),
                // The menu's panel is a wide 200 px strip above the previewer box; the arena's fills the left part of the screen.
                ControlPanelType.ItemStats => new ItemStatsPanel(wide: _hostsPreviewer),
                _ => throw new ArgumentException()
            };
        }
    }
}
