using Microsoft.Xna.Framework;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using Terraria.GameContent.UI.Elements;
using Terraria.UI;
using ZensLiveWorkshop.Content.Previewer;
using ZensLiveWorkshop.Content.Saving;
using ZensLiveWorkshop.Content.UI.BlockConfig;
using ZensLiveWorkshop.Content.UI.Components;
using ZensLiveWorkshop.Content.UI.Components.Layout;
using ZensLiveWorkshop.Content.UI.ControlPanels;
using ZensLiveWorkshop.Content.UI.Projects;
using ZensLiveWorkshop.Content.Workshop;

namespace ZensLiveWorkshop.Content.UI.Windows
{
    /// <summary>
    /// The main workshop screen: the control panel selector on top, then either
    /// - a regular control panel (fixed height) with the previewer filling the rest, or
    /// - a panel that implements <see cref="IPreviewerHost"/> (the timeline), which fills everything below the
    ///   selector and shows the previewer inside itself.
    /// There is exactly one <see cref="PlayerPreviewerBox"/>; it is moved between layouts, never recreated.
    /// Without the previewer box (the arena, where the world itself is the previewer) every panel fills the space below
    /// the selector: a regular panel takes the area the box used to fill, an <see cref="IPreviewerHost"/> panel gets no
    /// previewer attached and reserves nothing for it.
    /// </summary>
    internal class WorkshopWindow : UIElement, IPopupHost
    {
        private const float SelectorHeight = 50f;
        private const float ControlPanelHeight = 200f;
        /// <summary>The "<" button's tooltip in the export folder popup.</summary>
        private const string KeepFolderHoverText = "Cancel: keep the current export folder";

        /// <summary>Whether the simulated previewer box is shown (the main menu) or left out (the arena).</summary>
        private readonly bool _showPreviewerBox;

        private UIPanel _backgroundPanel;
        private StackPanel _layout;
        private ControlPanelSelector _controlPanelSelector;
        private ControlPanelFactory _controlPanelManager;
        private PlayerPreviewerBox _playerPreviewer;
        private UIElement _currentControlPanel;
        /// <summary>The panel currently holding the previewer, or null when the previewer is in the stack.</summary>
        private IPreviewerHost _previewerHost;
        /// <summary>The current panel if it can request the block config menu, else null.</summary>
        private IBlockConfigRequester _configRequester;
        /// <summary>The open block config popup, or null. At most one at a time.</summary>
        private ModalPopup _activeModal;
        /// <summary>Popups opened through <see cref="IPopupHost"/> (e.g. by a block's options), by their content.</summary>
        private readonly Dictionary<UIElement, ModalPopup> _hostedPopups = new();
        /// <summary>The open Project menu, or null (at most one).</summary>
        private ProjectMenu _projectMenu;

        /// <summary>
        /// How this window's host opens a saved project (folder, from its backup): null when it opened (the host then
        /// replaces this window), else why it couldn't. Set by WorkshopUIState before the window is activated.
        /// </summary>
        public Func<string, bool, string> ProjectOpener { get; set; }

        /// <summary>The Project menu's "New project...": the host goes back to the creation menu.</summary>
        public event Action NewProjectRequested;

        /// <param name="showPreviewerBox">True to simulate the preview in a <see cref="PlayerPreviewerBox"/> (the main
        /// menu); false when the world is the previewer (the arena): no box is created.</param>
        public WorkshopWindow(bool showPreviewerBox)
        {
            _showPreviewerBox = showPreviewerBox;
        }

        public override void OnInitialize()
        {
            _controlPanelSelector = UIFactory.Create<ControlPanelSelector>(Dim.Fill(), Dim.Px(SelectorHeight));
            _backgroundPanel = UIFactory.Create<UIPanel>(Dim.Fill(), Dim.Fill()).WithAlign(0.5f, 0.5f);

            _layout = new StackPanel().WithSize(Dim.Fill(), Dim.Fill());
            _controlPanelManager = new(_showPreviewerBox);
            _playerPreviewer = _showPreviewerBox ? UIFactory.Create<PlayerPreviewerBox>(Dim.Fill(), Dim.Fill()) : null;

            _currentControlPanel = _controlPanelManager.CreateMenu(ControlPanelType.ProjectileMotion)
                .WithSize(Dim.Fill(), Dim.Px(ControlPanelHeight));

            // The previewer is only ever parented by the stack (via Refresh) or by an IPreviewerHost panel.
            _backgroundPanel.Append(_layout);

            _controlPanelSelector.MenuSelected += (type) =>
            {
                _currentControlPanel = _controlPanelManager.CreateMenu(type);
                RefreshControlPanel();
            };
            _controlPanelSelector.OutputFolderRequested += OpenOutputFolderPicker;
            _controlPanelSelector.ProjectMenuRequested += OpenProjectMenu;

            Append(_backgroundPanel);

            Refresh();

            // --- Commented-out / temporary code ---

            //controlPanelSelector = UIFactory.CreateNewWidget<ControlPanelSelector>(0, 0, 1, 1);

            //topMenu = new();

            //lifeTimeControlPanel = UIFactory.CreateNewWidget<TimelineControlPanel>(0.5f, 0, 0.9f, 0.8f);
            //actionBlockPicker = UIFactory.CreateNewWidget<ActionBlockPicker>(0.5f, 1f, 0.9f, 0.1f);
            //actionBlockPicker.PopulateButtons();

            //actionBlockPicker.OnBlockPicked += (ActionBlock obj) =>
            //{
            //    lifeTimeControlPanel.AddActionBlock(obj);
            //};


            //topMenuToggleButton.OnLeftClick += (evt, element) =>
            //{

            //    menuVisible = !menuVisible;

            //    BackgroundPanel.RemoveAllChildren();

            //    if (menuVisible)
            //    {

            //        BackgroundPanel.Append(previewer);
            //        BackgroundPanel.Append(topMenu);
            //    }
            //    else
            //    {

            //        BackgroundPanel.Append(lifeTimeControlPanel);

            //        lifeTimeControlPanel.RebuildLanes();


            //        BackgroundPanel.Append(actionBlockPicker);
            //    }

            //    BackgroundPanel.Append(topMenuToggleButton);
            //    Recalculate();

            //};
            ////topMenuToggleButton.Width.Set(0, 0.05f);
            ////topMenuToggleButton.Height.Set(0, 0.05f);
            ////topMenuToggleButton.Left.Set(0, 0.95f);
            ////topMenuToggleButton.Top.Set(0, 0.05f);

            //topMenu.Height.Set(0, 0.35f);
            //topMenu.Width.Set(0, 1f);

            //previewer = new PlayerPreviewerState();


            ////motionPanel = UIFactory.CreateNewWidget<ProjectileMotionPanel>(0, 0, 0.3f, 1f);
            ////tempPanel = UIFactory.CreateNewWidget<TempControlPanel>(1f, 0, 0.68f, 1f);
            //BackgroundPanel = UIFactory.CreateNewWidget<UIPanel>(0.5f, 0.5f, 1f, 1f);


            ////topMenu.Append(tempPanel);
            ////topMenu.Append(motionPanel);
            //topMenu.Append(topMenuToggleButton);

            //BackgroundPanel.Append(previewer);
            //BackgroundPanel.Append(topMenu);


            //Append(BackgroundPanel);
        }

        public override void Update(GameTime gameTime)
        {
            base.Update(gameTime);

            // --- Commented-out / temporary code ---

            //if (menuVisible)
            //{
            //    topMenu.Top.Set(0, 0.05f);
            //}
            //else
            //{
            //    topMenu.Top.Set(-topMenu.Height.Pixels, 0.05f);
            //}
        }

        private void RefreshControlPanel()
        {
            if (_currentControlPanel != null)
            {
                _currentControlPanel.Activate();
                _currentControlPanel.WithSize(Dim.Fill(), Dim.Px(ControlPanelHeight));
            }

            Refresh();
        }

        private void Refresh()
        {
            // Take the single previewer instance out of wherever it is now (the old host panel or the stack).
            // Its simulation state and slide position live on the instance, so it is moved, not recreated.
            // (_previewerHost is only ever set when there is a previewer box.)
            _previewerHost?.DetachPreviewer(_playerPreviewer);
            _previewerHost = null;
            _layout.Clear();

            _layout.InsertChild(_controlPanelSelector);
            _playerPreviewer?.Activate();

            if (_currentControlPanel is IPreviewerHost host)
            {
                _layout.InsertFillingChild(_currentControlPanel);
                if (_playerPreviewer != null)
                {
                    host.AttachPreviewer(_playerPreviewer);
                    _previewerHost = host;
                }
            }
            else if (_playerPreviewer != null)
            {
                if (_currentControlPanel != null)
                {
                    _layout.InsertChild(_currentControlPanel);
                }

                _playerPreviewer.WithWidth(Dim.Fill());
                _layout.InsertFillingChild(_playerPreviewer);
            }
            else if (_currentControlPanel != null)
            {
                // No box: the panel takes the space it used to fill.
                _layout.InsertFillingChild(_currentControlPanel);
            }

            // Only the current panel may open the block config menu.
            if (_configRequester != null)
            {
                _configRequester.BlockConfigRequested -= OpenBlockConfigMenu;
            }
            _configRequester = _currentControlPanel as IBlockConfigRequester;
            if (_currentControlPanel is IPopupHostUser popupHostUser)
            {
                popupHostUser.PopupHost = this;
            }
            if (_configRequester != null)
            {
                _configRequester.BlockConfigRequested += OpenBlockConfigMenu;
            }

            // StackPanel sizes its filling child in Recalculate (no-op before the first layout pass).
            _layout.Recalculate();
        }

        /// <summary>
        /// Shows the block config menu as a modal popup over the whole window. Only one menu at a time: further
        /// requests are ignored while one is open (the backdrop blocks the window anyway).
        /// </summary>
        private void OpenBlockConfigMenu(BlockConfigRequest request)
        {
            if (_activeModal != null)
                return;

            ActionBlockConfigMenu menu = new ActionBlockConfigMenu(request, this);
            menu.Confirmed += () =>
            {
                CloseModal();
                request.Confirm();
            };
            menu.Cancelled += CloseModal;

            // Appended last: drawn on top of the window and hit first by the mouse.
            _activeModal = new ModalPopup(menu);
            Append(_activeModal);
            _activeModal.Activate();
            _activeModal.Recalculate();
        }

        private void CloseModal()
        {
            _activeModal?.Close();
            _activeModal = null;

            // Popups opened from the menu's options belong to it.
            foreach (ModalPopup popup in _hostedPopups.Values)
            {
                popup.Close();
            }
            _hostedPopups.Clear();
        }

        /// <summary>Appended last, so it is drawn above the block config menu and takes the mouse (ui-modal-popup).</summary>
        public void ShowPopup(UIElement content)
        {
            if (_hostedPopups.ContainsKey(content))
                return;

            ModalPopup popup = new ModalPopup(content);
            _hostedPopups[content] = popup;
            Append(popup);
            popup.Activate();
            popup.Recalculate();
        }

        /// <summary>Like <see cref="ShowPopup"/>, but the content opens under <paramref name="anchor"/> (a dropdown's list).</summary>
        public void ShowPopupAt(UIElement content, Rectangle anchor)
        {
            if (_hostedPopups.ContainsKey(content))
                return;

            ModalPopup popup = new ModalPopup(content, anchor);
            _hostedPopups[content] = popup;
            Append(popup);
            popup.Activate();
            popup.Recalculate();
        }

        public void ClosePopup(UIElement content)
        {
            if (_hostedPopups.Remove(content, out ModalPopup popup))
            {
                popup.Close();
            }
        }

        /// <summary>
        /// The Project menu (Plans/ProjectSaveLoad.md) under the Project button. Its actions close it first (after the
        /// click is handled); Save a copy and opening another project make the host rebuild this window.
        /// </summary>
        private void OpenProjectMenu(Rectangle anchor)
        {
            if (_projectMenu != null)
                return;

            ProjectMenu menu = new ProjectMenu();
            _projectMenu = menu;
            void Close() => DeferredUIActions.Enqueue(() =>
            {
                ClosePopup(menu);
                if (_projectMenu == menu)
                    _projectMenu = null;
            });
            menu.Cancelled += Close;
            menu.SaveNowClicked += () =>
            {
                Close();
                ProjectSession.SaveNow();
            };
            menu.SaveCopyClicked += () =>
            {
                Close();
                ProjectSession.SaveACopy();
            };
            menu.OpenClicked += () =>
            {
                Close();
                DeferredUIActions.Enqueue(OpenProjectPicker);
            };
            menu.NewClicked += () =>
            {
                Close();
                NewProjectRequested?.Invoke();
            };
            ShowPopupAt(menu, anchor);
        }

        /// <summary>"Open another project...": the saved projects list as a popup; opening one replaces this window.</summary>
        private void OpenProjectPicker()
        {
            if (ProjectOpener == null)
                return;
            ProjectPickerPopup picker = null;
            picker = new ProjectPickerPopup(ProjectOpener, () => DeferredUIActions.Enqueue(() => ClosePopup(picker)));
            ShowPopup(picker);
        }

        /// <summary>
        /// The export folder button: the output-folder step's file explorer again, as a popup starting in the current
        /// folder. Picking a folder replaces <see cref="WorkshopValues.OutputPath"/> (the next Export writes there);
        /// "<" or Escape closes it and keeps the old one.
        /// </summary>
        private void OpenOutputFolderPicker()
        {
            FileExplorerWindow explorer = new FileExplorerWindow(WorkshopValues.OutputPath, KeepFolderHoverText);
            explorer.FileSelected += path =>
            {
                WorkshopValues.OutputPath = path;
                ClosePopup(explorer);
            };
            explorer.BackRequested += () => ClosePopup(explorer);
            ShowPopup(explorer);
        }


        // --- Commented-out / temporary code ---

        //public UIPanel BackgroundPanel;
        //public UIText ScreenHeader;
        //private PlayerPreviewerState previewer;
        ////private ProjectileMotionPanel motionPanel;
        ////private TempControlPanel tempPanel;
        //private ControlPanelFactory topMenu;
        ////private UIImageButton topMenuToggleButton;
        //private TimelineControlPanel lifeTimeControlPanel;
        //public ActionBlockPicker actionBlockPicker;

        //private bool menuVisible = true;

        //private bool weaponClassSelection;
    }
}
