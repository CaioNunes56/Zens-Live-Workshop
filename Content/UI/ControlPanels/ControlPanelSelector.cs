using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Terraria.GameContent.UI.Elements;
using Terraria.GameContent.UI.States;
using Terraria.ModLoader;
using Terraria.UI;
using ZensLiveWorkshop.Content.UI.Components.Layout;

namespace ZensLiveWorkshop.Content.UI.ControlPanels
{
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
            _layout = new StackPanel().WithSize(Dim.Fill(), Dim.Fill());

            _controlPanelSelector = SetupControlPanelSelector();

            _layout.InsertChild(_controlPanelSelector);
            _layout.InsertSpace(20, true);
            Append(_layout);

            // --- Commented-out / temporary code ---

            //background = UIFactory.CreateNewWidget<UIPanel>(0f, 0f, 1f, 1f);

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
            Row selectors = new(10, RowArrangement.SpreadEvenly);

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
            // Was "hide the panel" (ControlPanelType.None, the full previewer): the Stats panel takes its slot for now
            // (item stats panel step 1); the selector gets text tabs in a later step.
            UIImageButton itemStatsButton = new UIImageButton(TextureFetcher.ConfirmChoiceButton);
            itemStatsButton.OnLeftClick += (evt, element) =>
            {
                MenuSelected?.Invoke(ControlPanelType.ItemStats);
            };
            UIImageButton timeLineButton = new UIImageButton(TextureFetcher.TopMenuToggleButtonTexture);
            timeLineButton.OnLeftClick += (evt, element) =>
            {
                MenuSelected?.Invoke(ControlPanelType.LifeTime);
            };

            selectors.InsertChild(projectileMotionMenuButton);
            selectors.InsertChild(tempMenuButton);
            selectors.InsertChild(itemStatsButton);
            selectors.InsertChild(timeLineButton);

            return selectors;
        }

    
    }
}
