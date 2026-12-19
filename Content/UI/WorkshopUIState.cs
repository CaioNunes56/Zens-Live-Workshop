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
using ZensLiveWorkshop.Content.Projectiles;
using ZensLiveWorkshop.Content.Saving;
using ZensLiveWorkshop.Content.UI.Components;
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

            _creationMenu = CreateCreationMenu();
            _backgroundContainer.Append(_creationMenu);
            Append(_backgroundContainer);
        }

        /// <summary>The creation menu at its root: a sprite pick continues with the output folder, a saved project opens straight away.</summary>
        private CreationSelectionWindow CreateCreationMenu()
        {
            CreationSelectionWindow menu = SizeWindow(new CreationSelectionWindow());
            menu.SpriteSelected += (path) => GetOutputDestination(path);
            menu.ProjectOpener = OpenFromList;
            return menu;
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

        /// <summary>
        /// The sprite and export folder are chosen: a new project with default settings (Plans/ProjectSaveLoad.md, decision
        /// 5b; the project before it is saved first when it changed), then its workshop window.
        /// </summary>
        private void LoadWeaponWorkshop(string path)
        {
            ProjectSession.StartNew(WorkshopValues.SelectedWeaponClass, path, WorkshopValues.ProjectileSpriteCut, WorkshopValues.OutputPath);
            WorkshopProjectiles.KillLocalPlayers();
            ShowWorkshopWindow();
        }

        /// <summary>
        /// Opens a saved project straight into the workshop window (no sprite or folder steps), for the project lists:
        /// null when it opened, else the reason its file can't be read (the open project is then untouched). The window is
        /// swapped after the click that asked for it is handled (the list doing the asking is inside the old tree), then
        /// what the open skipped is shown over it.
        /// </summary>
        private string OpenFromList(string folder, bool fromBackup)
        {
            if (!ProjectSession.TryOpen(folder, fromBackup, out string error))
                return error;

            DeferredUIActions.Enqueue(() =>
            {
                WorkshopProjectiles.KillLocalPlayers();
                ShowWorkshopWindow();
                ShowLoadReport();
            });
            return null;
        }

        private const string ReportTitleFormat = "Opened {0}, with {1} change(s):";
        private const string ReportOkText = "OK";
        /// <summary>The load report's share of the workshop window (it scrolls inside).</summary>
        private const float ReportWidthShare = 0.6f;
        private const float ReportHeightShare = 0.5f;

        /// <summary>What the last open skipped or changed, over the workshop window; nothing after a clean open.</summary>
        private void ShowLoadReport()
        {
            LoadReport report = ProjectSession.TakeReport();
            if (report == null || _workshopWindow == null)
                return;

            MessagePopup popup = null;
            WorkshopWindow window = _workshopWindow;
            popup = new MessagePopup(
                string.Format(System.Globalization.CultureInfo.InvariantCulture, ReportTitleFormat, WorkshopValues.CurrentWeapon.Name, report.Lines.Count),
                report.Lines,
                new StyleDimensionPair(Dim.Pct(ReportWidthShare), Dim.Pct(ReportHeightShare)),
                new (string, Action)[] { (ReportOkText, () => DeferredUIActions.Enqueue(() => window.ClosePopup(popup))) });
            window.ShowPopup(popup);
        }

        /// <summary>"New project...": the open one is saved when it changed, then the creation menu shows again from its root.</summary>
        public void StartNewProject()
        {
            ProjectSession.SaveIfChanged();
            DeferredUIActions.Enqueue(() =>
            {
                RemoveStageControls();
                _workshopWindow = null;
                _creationMenu = CreateCreationMenu();
                _backgroundContainer.RemoveAllChildren();
                _backgroundContainer.Append(_creationMenu);
                _creationMenu.Activate();
                _backgroundContainer.Recalculate();
            });
        }

        /// <summary>
        /// (Re)builds the workshop window on the open project: every panel reads WorkshopValues when it is made, so a new
        /// window is the whole refresh after opening another project (here or in the other host, <see cref="Update"/>).
        /// </summary>
        private void ShowWorkshopWindow()
        {
            _backgroundContainer.RemoveAllChildren();

            // Only the menu simulates the preview; in the arena the world is the previewer (decision 4).
            bool showPreviewerBox = _layout == WorkshopUILayout.FullScreen;
            _workshopWindow = SizeWindow(new WorkshopWindow(showPreviewerBox));
            _workshopWindow.ProjectOpener = OpenFromList;
            _workshopWindow.NewProjectRequested += StartNewProject;
            _backgroundContainer.Append(_workshopWindow);

            _workshopWindow.Activate();
            _builtForRevision = ProjectSession.Revision;
            ProjectSession.WorkshopOpened();

            if (_layout == WorkshopUILayout.ArenaLeftPart)
            {
                // The stage strip shows the stage setup, which is the project's (decision 6): rebuilt with the window.
                RemoveStageControls();
                ShowStageControls();
            }
            _backgroundContainer.Recalculate();
        }

        /// <summary>The project the workshop window was built for (<see cref="ProjectSession.Revision"/>).</summary>
        private int _builtForRevision;

        public override void Update(GameTime gameTime)
        {
            base.Update(gameTime);
            if (_workshopWindow == null || _workshopWindow.Parent == null)
                return;

            // Another project became the open one in the other host (menu / arena): this window shows the old one.
            if (_builtForRevision != ProjectSession.Revision)
            {
                _builtForRevision = ProjectSession.Revision;
                DeferredUIActions.Enqueue(ShowWorkshopWindow);
                return;
            }
            ProjectSession.Update();
        }

        private void RemoveStageControls()
        {
            if (_stageControls == null)
                return;
            RemoveChild(_stageControls);
            _stageControls = null;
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
