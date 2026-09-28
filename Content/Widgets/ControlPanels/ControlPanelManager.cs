using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Terraria.GameContent.UI.Elements;
using Terraria.GameContent.UI.States;
using Terraria.ModLoader;
using Terraria.UI;
using ZensLiveWorkshop.Content.DataControl;
using ZensLiveWorkshop.Content.UIComponents.OrganizationalComponents;

namespace ZensLiveWorkshop.Content.Widgets.ControlPanels
{

    
    internal class ControlPanelManager : UIElement
    {
        private enum MenuSelected
        {
            ProjectileMotion,
            LifeTime,
        }
        private UIPanel background;
        private StackPanel stack;
        private Row controlPanelSelector;
        private UIElement currentControlPanel;
        
       

        private MenuSelected currentMenu;


        private ProjectileMotionPanel motionPanel;
        private TempControlPanel tempPanel;

        public ControlPanelManager()
        {
            motionPanel = new();
            motionPanel.Width.Set(0, 1f);
            motionPanel.Height.Set(0, 1f);

            tempPanel = new();
            tempPanel.Width.Set(0, 1f);
            tempPanel.Height.Set(0, 1f);
        }
        public override void OnInitialize()
        {

            

         
            
            background = UIManager.CreateNewWidget<UIPanel>(0f, 0f, 1f, 1f);

            stack = new();
            stack.Width.Set(0, 1f);
            stack.Height.Set(0, 1f);

            controlPanelSelector = SetupControlPanelSelector();


            SwitchMenu(MenuSelected.ProjectileMotion);

            background.Append(stack);
            Append(background);

            

            BuildMenu();

        }

        private void BuildMenu()
        {
            stack.Clear();
            stack.InsertChild(controlPanelSelector);
            stack.insertSpace(20, true);      
            stack.InsertFillingChild(currentControlPanel);
         

        }

        private void SwitchMenu(MenuSelected menu)
        {
            switch (menu)
            {
                case MenuSelected.ProjectileMotion:
                    currentControlPanel = motionPanel;
                        break;
                case MenuSelected.LifeTime:
                    currentControlPanel = tempPanel;
                    break;

            }
            currentControlPanel.Activate();
            BuildMenu();
        }
        private Row SetupControlPanelSelector()
        {
            Row selectors = new(10);
            

            UIImageButton projectileMotionMenuButton = new UIImageButton(TextureFetcher.CreateWeaponButton);
            projectileMotionMenuButton.OnLeftClick += (evt, element) =>
            {
                SwitchMenu(MenuSelected.ProjectileMotion);
            };
            UIImageButton spritesMenuButton = new UIImageButton(TextureFetcher.RemoveLaneButton);
            spritesMenuButton.OnLeftClick += (evt, element) =>
            {
                SwitchMenu(MenuSelected.LifeTime);
            };

            selectors.InsertChild(projectileMotionMenuButton);
            selectors.InsertChild(spritesMenuButton);
            
            return selectors;




        }
    }
}
