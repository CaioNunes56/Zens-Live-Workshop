using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Terraria.GameContent.UI.Elements;
using Terraria.GameContent.UI.ResourceSets;
using Terraria.UI;
using ZensLiveWorkshop.Content.DataControl;
using ZensLiveWorkshop.Content.Menu.Windows;
using ZensLiveWorkshop.Content.UIComponents.ActionBlocks;
using ZensLiveWorkshop.Content.Widgets.ControlPanels;
using ZensLiveWorkshop.Content.Widgets.PlayerPreview;

namespace ZensLiveWorkshop.Content.Menu
{
    internal class WorkshopUIState : UIState
    {
        private UIPanel _backgroundContainer;
        private ClassSelectionMenu _classMenu;
        private WorkshopWindow _workshopWindow;

        public override void OnInitialize()
        {

            //_backgroundContainer = UIManager.CreateNewWidget<UIPanel>(0.5f, 0.5f, 0.9f, 0.8f);
            //Append(_backgroundContainer);

            _classMenu = UIManager.CreateNewWidget<ClassSelectionMenu>(0.5f, 0.5f, 0.9f, 0.8f);
            _classMenu.CardSelected += (path) => LoadWeaponWorkshop(path);
            Append(_classMenu);
        }

        private void LoadWeaponWorkshop(string path)
        {
            WorkshopValues.RUNTIME_PROJECTILE_TEXTURE = path;
            RemoveAllChildren();

            _workshopWindow = UIManager.CreateNewWidget<WorkshopWindow>(0.5f, 0.5f, 0.9f, 0.8f);
            Append(_workshopWindow);

            _workshopWindow.Activate();

        }


    }
}
