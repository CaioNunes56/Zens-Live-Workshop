using Microsoft.Xna.Framework;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Terraria.GameContent.UI.Elements;
using Terraria.GameContent.UI.ResourceSets;
using Terraria.UI;
using ZensLiveWorkshop.Content.Previewer;
using ZensLiveWorkshop.Content.UI.Components.Layout;
using ZensLiveWorkshop.Content.UI.Windows;
using ZensLiveWorkshop.Content.Workshop;
using ZensLiveWorkshop.Content.World;
using Color = Microsoft.Xna.Framework.Color;

namespace ZensLiveWorkshop.Content.UI
{
    /// <summary>
    /// The main parent state of the entire UI tree used by the mod. Every UIelement is appended to this state.
    /// The same three steps in both layouts (<see cref="WorkshopUILayout"/>): creation selection (cards, then the sprite
    /// list: <see cref="CreationSelectionWindow"/>), output folder, workshop.
    /// <see cref="WorkshopUILayout.FullScreen"/> (main menu) puts them centred in a full-screen background panel;
    /// <see cref="WorkshopUILayout.ArenaLeftPart"/> (the arena) in a plain container over the left part of the screen,
    /// so the rest of the screen shows the world and is not under the mouse for the UI (the state itself is never
    /// "under the mouse": UserInterface.IsElementUnderMouse ignores the UIState, pattern in-game-ui.md). Once the
    /// workshop window is up, the arena also shows the previewer's controls as a strip over the top of the uncovered part.
    /// </summary>
    internal class WorkshopUIState : UIState
    {
        /// <summary>Full-screen layout: the windows' share of the screen (centred).</summary>
        private const float FullScreenWindowWidthShare = 0.9f;
        private const float FullScreenWindowHeightShare = 0.8f;
        /// <summary>Arena layout: space left around the windows inside the left part, in pixels.</summary>
        private const float ArenaWindowMargin = 10f;
        /// <summary>Arena layout: space between the stage controls strip and the screen's top edge / the uncovered part's sides.</summary>
        private const float StageControlsMargin = 20f;

        private readonly WorkshopUILayout _layout;
        private UIElement _backgroundContainer;
        private CreationSelectionWindow _creationMenu;
        private WorkshopWindow _workshopWindow;
        private FileExplorerWindow _outputPathFileExplorer;
        private PreviewerControlPanel _stageControls;
        private ResizeableSlidePanel _slidePanel;
        private ResizeKnob _knob;

        public WorkshopUIState(WorkshopUILayout layout)
        {
            _layout = layout;
        }

        public override void OnInitialize()
        {
            Width.Set(0, 1f);
            Height.Set(0, 1f);
            _backgroundContainer = CreateContainer();

            _creationMenu = SizeWindow(new CreationSelectionWindow());

            _creationMenu.SpriteSelected += (path) => GetOutputDestination(path);
            _backgroundContainer.Append(_creationMenu);
            Append(_backgroundContainer);
        }

        /// <summary>
        /// The element every window goes into. Full screen: a background panel over the whole screen. Arena: a plain
        /// element (nothing drawn) over the left part only, so the world shows beside it and clicks there reach the game.
        /// </summary>
        private UIElement CreateContainer()
        {
            return _layout switch
            {
                WorkshopUILayout.FullScreen => UIFactory.Create<UIPanel>(Dim.Fill(), Dim.Fill()).WithAlign(0.5f, 0.5f),
                WorkshopUILayout.ArenaLeftPart => UIFactory.Create<UIElement>(Dim.Pct(ArenaLayout.UIScreenWidthFraction), Dim.Fill()),
                _ => throw new ArgumentOutOfRangeException(nameof(_layout), _layout, null),
            };
        }

        /// <summary>Sizes a window for the layout: a centred share of the screen, or the left part minus a margin.</summary>
        private T SizeWindow<T>(T window) where T : UIElement
        {
            return _layout switch
            {
                WorkshopUILayout.FullScreen => window.WithSize(Dim.Pct(FullScreenWindowWidthShare), Dim.Pct(FullScreenWindowHeightShare)).WithAlign(0.5f, 0.5f),
                WorkshopUILayout.ArenaLeftPart => window.WithSize(Dim.Fill(-2f * ArenaWindowMargin), Dim.Fill(-2f * ArenaWindowMargin)).WithAlign(0.5f, 0.5f),
                _ => throw new ArgumentOutOfRangeException(nameof(_layout), _layout, null),
            };
        }

        private void GetOutputDestination(string inputPath)
        {
            _backgroundContainer.RemoveAllChildren();
            _outputPathFileExplorer = new();
            _outputPathFileExplorer.FileSelected += (path) =>
            {
                WorkshopValues.OutputPath = path;
                LoadWeaponWorkshop(inputPath);
            };
            _outputPathFileExplorer.BackRequested += ShowCreationMenu;
            _outputPathFileExplorer.Activate();
            _backgroundContainer.Append(_outputPathFileExplorer);
        }

        /// <summary>
        /// Back from the output folder: the creation menu again, the same instance, so it is still on the sprite list
        /// the sprite was picked from. Runs from the Back button's click, which is in the explorer being removed, so it
        /// is deferred to after the UI update (DeferredUIActions, as the other tree rebuilds from a click).
        /// </summary>
        private void ShowCreationMenu()
        {
            DeferredUIActions.Enqueue(() =>
            {
                _backgroundContainer.RemoveAllChildren();
                _outputPathFileExplorer = null;
                _backgroundContainer.Append(_creationMenu);
                _creationMenu.Activate();
                _backgroundContainer.Recalculate();
            });
        }

        private void LoadWeaponWorkshop(string path)
        {
            // A custom hitbox is in the sprite's frame pixels: it belongs to the sprite it was drawn on. Re-entering
            // with the same sprite keeps it; another image starts from the automatic box again.
            if (path != WorkshopValues.RuntimeProjectileTexturePath)
            {
                WorkshopValues.CustomHitbox = null;
            }
            WorkshopValues.RuntimeProjectileTexturePath = path;

            _backgroundContainer.RemoveAllChildren();

            // Only the menu simulates the preview; in the arena the world is the previewer (decision 4).
            bool showPreviewerBox = _layout == WorkshopUILayout.FullScreen;
            _workshopWindow = SizeWindow(new WorkshopWindow(showPreviewerBox));
            _backgroundContainer.Append(_workshopWindow);

            _workshopWindow.Activate();

            if (_layout == WorkshopUILayout.ArenaLeftPart)
                ShowStageControls();
        }

        /// <summary>
        /// Arena only: the previewer's controls (the menu shows them inside the previewer box) as a strip over the top of
        /// the uncovered part of the screen, with a margin on the top and both sides. Once, with the workshop window.
        /// </summary>
        private void ShowStageControls()
        {
            if (_stageControls != null)
                return;

            float uncovered = 1f - ArenaLayout.UIScreenWidthFraction;
            _stageControls = new PreviewerControlPanel(asStrip: true)
                .WithSize(Dim.Of(-2f * StageControlsMargin, uncovered), Dim.Px(PreviewerControlPanel.StripHeight))
                .WithPosition(Dim.Of(StageControlsMargin, ArenaLayout.UIScreenWidthFraction), Dim.Px(StageControlsMargin));
            Append(_stageControls);
            _stageControls.Activate();
        }

        // --- Commented-out / temporary code ---

        // TEST HARNESS for ResizeableSlidePanel + ResizeKnob
        //public override void OnInitialize()
        //{
        //    base.OnInitialize();

        //    Width.Set(0, 1f);
        //    Height.Set(0, 1f);
        //    _slidePanel = UIFactory.CreateNewWidget<ResizeableSlidePanel>(0.5f, 0.5f, 0.8f, 0.8f);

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
