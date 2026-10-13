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
    /// <summary>
    /// The types for the control panels, used by the manager to instantiate the correct one
    /// </summary>
    public enum ControlPanelType
    {
        None,
        ProjectileMotion,
        Temp,
        LifeTime,
    }

    /// <summary>
    /// Holds all the buttons to switch between the menus. Essentially a menu slector
    /// </summary>
    internal class ControlPanelSelector : UIElement
    {
        private StackPanel _layout;
        private Row _controlPanelSelector;

        public ControlPanelType CurrentMenu { get; private set; } = ControlPanelType.ProjectileMotion;

        public event Action<ControlPanelType> MenuSelected;

        public override void OnInitialize()
        {
            _layout = new();
            _layout.Width.Set(0, 1f);
            _layout.Height.Set(0, 1f);

            _controlPanelSelector = SetupControlPanelSelector();

            _layout.InsertChild(_controlPanelSelector);
            _layout.InsertSpace(20, true);
            Append(_layout);

            // --- Commented-out / temporary code ---

            //background = UIManager.CreateNewWidget<UIPanel>(0f, 0f, 1f, 1f);

            //stack = new();
            //stack.Width.Set(0, 1f);
            //stack.Height.Set(0, 1f);




            //SwitchMenu(MenuSelected.ProjectileMotion);

            //background.Append(stack);
            //Append(background);



            //BuildMenu();
        }

        private Row SetupControlPanelSelector()
        {
            Row selectors = new(10);

            UIImageButton projectileMotionMenuButton = new UIImageButton(TextureFetcher.CreateWeaponButton);
            projectileMotionMenuButton.OnLeftClick += (evt, element) =>
            {
                MenuSelected?.Invoke(ControlPanelType.ProjectileMotion);
            };
            UIImageButton tempMenuButton = new UIImageButton(TextureFetcher.RemoveLaneButton);
            tempMenuButton.OnLeftClick += (evt, element) =>
            {
                MenuSelected?.Invoke(ControlPanelType.Temp);
            };
            UIImageButton hideMenuButton = new UIImageButton(TextureFetcher.ConfirmChoiceButton);
            hideMenuButton.OnLeftClick += (evt, element) =>
            {
                MenuSelected?.Invoke(ControlPanelType.None);
            };
            UIImageButton timeLineButton = new UIImageButton(TextureFetcher.TopMenuToggleButtonTexture);
            timeLineButton.OnLeftClick += (evt, element) =>
            {
                MenuSelected?.Invoke(ControlPanelType.LifeTime);
            };

            selectors.InsertChild(projectileMotionMenuButton);
            selectors.InsertChild(tempMenuButton);
            selectors.InsertChild(hideMenuButton);
            selectors.InsertChild(timeLineButton);

            return selectors;
        }

        private void SwitchMenu(ControlPanelType menu)
        {
            // --- Commented-out / temporary code ---
            //switch (menu)
            //{
            //    case MenuSelected.ProjectileMotion:
            //        currentControlPanel = motionPanel;
            //        break;
            //    case MenuSelected.LifeTime:
            //        currentControlPanel = tempPanel;
            //        break;

            //}
            //currentControlPanel.Activate();
            //BuildMenu();
        }

        // --- Commented-out / temporary code ---

        //private UIPanel background;
        //private StackPanel stack;
        //private Row controlPanelSelector;
        //private UIElement currentControlPanel;



        //private MenuSelected currentMenu;


        //private ProjectileMotionPanel motionPanel;
        //private TempControlPanel tempPanel;

        //public ControlPanelManager()
        //{
        //    motionPanel = new();
        //    motionPanel.Width.Set(0, 1f);
        //    motionPanel.Height.Set(0, 1f);

        //    tempPanel = new();
        //    tempPanel.Width.Set(0, 1f);
        //    tempPanel.Height.Set(0, 1f);
        //}

        //private void BuildMenu()
        //{
        //    stack.Clear();
        //    stack.InsertChild(controlPanelSelector);
        //    stack.insertSpace(20, true);
        //    stack.InsertFillingChild(currentControlPanel);


        //}
    }
}
