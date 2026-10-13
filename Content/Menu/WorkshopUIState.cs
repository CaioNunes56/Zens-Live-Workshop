using Microsoft.Xna.Framework;
using System.Collections.Generic;
using System.Drawing;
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
using ZensLiveWorkshop.Content.UIComponents.OrganizationalComponents;
using ZensLiveWorkshop.Content.UIComponents.OrganizationalComponents.ResizeKnobs;
using ZensLiveWorkshop.Content.Widgets.ControlPanels;
using ZensLiveWorkshop.Content.Widgets.PlayerPreview;
using Color = Microsoft.Xna.Framework.Color;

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
        private ResizeableSlidePanel _slidePanel;
        private ResizeKnob _knob;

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

        private void GetOutputDestination(string inputPath)
        {
            _backgroundContainer.RemoveAllChildren();
            _outputPathFileExplorer = new();
            _outputPathFileExplorer.Activate();
            _outputPathFileExplorer.FileSelected += (path) =>
            {
                WorkshopValues.OutputPath = path;
                LoadWeaponWorkshop(inputPath);
            };
            _outputPathFileExplorer.Activate();
            _backgroundContainer.Append(_outputPathFileExplorer);
        }

        private void LoadWeaponWorkshop(string path)
        {
            WorkshopValues.RuntimeProjectileTexturePath = path;

            _backgroundContainer.RemoveAllChildren();

            _workshopWindow = UIManager.CreateNewWidget<WorkshopWindow>(0.5f, 0.5f, 0.9f, 0.8f);
            _backgroundContainer.Append(_workshopWindow);

            _workshopWindow.Activate();
        }

        // --- Commented-out / temporary code ---

        // TEST HARNESS for ResizeableSlidePanel + ResizeKnob
        //public override void OnInitialize()
        //{
        //    base.OnInitialize();

        //    Width.Set(0, 1f);
        //    Height.Set(0, 1f);
        //    _slidePanel = UIManager.CreateNewWidget<ResizeableSlidePanel>(0.5f, 0.5f, 0.8f, 0.8f);

        //    _knob = ResizeKnob.TopEdge();
        //    _knob.IdleColor = Color.Aqua;
        //    _slidePanel.AttachKnob(_knob);

        //    // Markers to see the "car window" behaviour: both should keep their size and slide down,
        //    // and the bottom one should disappear under the frame's bottom edge.
        //    UIText topMarker = new UIText("Top of panel");
        //    topMarker.HAlign = 0.5f;
        //    topMarker.Top.Set(ResizeKnob.KnobThickness, 0f);
        //    _slidePanel.InsertChild(topMarker);

        //    UIText bottomMarker = new UIText("Bottom of panel (clipped first)");
        //    bottomMarker.HAlign = 0.5f;
        //    bottomMarker.VAlign = 1f;
        //    _slidePanel.InsertChild(bottomMarker);

        //    Append(_slidePanel);
        //}
    }
}
