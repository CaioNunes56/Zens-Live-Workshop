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

    /// <summary>
    /// The main parent state of the entire UI tree used by the mod. Every UIelement is appended to this state.
    /// </summary>
    internal class WorkshopUIState : UIState
    {
        private UIPanel _backgroundContainer;
        private ClassSelectionMenu _classMenu;
        private WorkshopWindow _workshopWindow;
        private CustomFileExplorer _outputPathFileExplorer;


        public override void OnInitialize()
        {
            Width.Set(0, 1f);
            Height.Set(0, 1f);
            _backgroundContainer = UIManager.CreateNewWidget<UIPanel>(0.5f, 0.5f, 1f, 1f);

            _classMenu = UIManager.CreateNewWidget<ClassSelectionMenu>(0.5f, 0.5f, 0.9f, 0.8f);



            _classMenu.CardSelected += (path) => GetOutputDestination(path);
            _backgroundContainer.Append(_classMenu);
            Append(_backgroundContainer);
        }

        private void LoadWeaponWorkshop(string path)
        {
            
           
            WorkshopValues.RUNTIME_PROJECTILE_TEXTURE_PATH = path;
            
            _backgroundContainer.RemoveAllChildren();

            _workshopWindow = UIManager.CreateNewWidget<WorkshopWindow>(0.5f, 0.5f, 0.9f, 0.8f);
            _backgroundContainer.Append(_workshopWindow);

            _workshopWindow.Activate();

        }

        private void GetOutputDestination(string inputPath)
        {
            _backgroundContainer.RemoveAllChildren();
            _outputPathFileExplorer = new();
            _outputPathFileExplorer.Activate();
            _outputPathFileExplorer.FileSelected += (path) =>
            {
                WorkshopValues.OUTPUT_PATH = path;
                LoadWeaponWorkshop(inputPath);
            };
            _outputPathFileExplorer.Activate();
            _backgroundContainer.Append(_outputPathFileExplorer);

        }

        


    }
}
