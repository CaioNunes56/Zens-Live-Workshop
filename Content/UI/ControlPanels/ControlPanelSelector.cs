using System;
using System.Collections.Generic;
using Terraria.UI;
using ZensLiveWorkshop.Content.CodeGeneration;
using ZensLiveWorkshop.Content.Saving;
using ZensLiveWorkshop.Content.UI.Components;
using ZensLiveWorkshop.Content.UI.Components.Layout;

namespace ZensLiveWorkshop.Content.UI.ControlPanels
{
    /// <summary>
    /// The workshop window's top bar: one labelled tab per control panel (Motion | Stats | Behaviour), the open one
    /// highlighted, and at the right end the Export button, always there whatever panel is open (it writes the generated
    /// weapon into the chosen output folder, WeaponCompiler.ExportWeapon), with the export folder just before it
    /// (<see cref="OutputFolderButton"/>; clicking it raises <see cref="OutputFolderRequested"/>), and between them the
    /// <see cref="ProjectButton"/> (save state square; clicking it raises <see cref="ProjectMenuRequested"/>,
    /// Plans/ProjectSaveLoad.md). Export writes the project first when it changed.
    /// </summary>
    internal class ControlPanelSelector : UIElement
    {
        private const float TabWidth = 110f;
        private const float TabHeight = 30f;
        private const float TabGap = 10f;
        private const float TabTextScale = 0.9f;
        private const float ExportWidth = 130f;
        /// <summary>Space under the tabs, with the separator line in it.</summary>
        private const float SeparatorSpace = 14f;
        private const string ExportText = "Export weapon";
        /// <summary>The export folder button (between the tabs and Export) is at most this wide; narrower when the row is.</summary>
        private const float FolderMaxWidth = 260f;
        private const float FolderTextScale = 0.8f;

        private static readonly (ControlPanelType Type, string Label)[] Tabs =
        {
            (ControlPanelType.ProjectileMotion, "Motion"),
            (ControlPanelType.ItemStats, "Stats"),
            (ControlPanelType.LifeTime, "Behaviour"),
        };

        private readonly Dictionary<ControlPanelType, LabeledButton> _tabs = new Dictionary<ControlPanelType, LabeledButton>();
        private StackPanel _layout;

        /// <summary>The open panel (highlighted tab). WorkshopWindow opens the Motion panel first.</summary>
        public ControlPanelType CurrentMenu { get; private set; } = ControlPanelType.ProjectileMotion;

        public event Action<ControlPanelType> MenuSelected;

        /// <summary>The user clicked the export folder: the owner lets them choose another one. Nothing has changed yet.</summary>
        public event Action OutputFolderRequested;

        /// <summary>The user clicked "Project": the owner opens the Project menu under it (the button's rectangle, UI coordinates).</summary>
        public event Action<Microsoft.Xna.Framework.Rectangle> ProjectMenuRequested;

        public override void OnInitialize()
        {
            _layout = new StackPanel().WithSize(Dim.Fill(), Dim.Fill());
            _layout.InsertChild(CreateTabRow());
            _layout.InsertSpace(SeparatorSpace, true);
            Append(_layout);
            UpdateHighlight();
        }

        private Row CreateTabRow()
        {
            Row row = new Row(TabGap);
            foreach ((ControlPanelType type, string label) in Tabs)
            {
                LabeledButton tab = new LabeledButton(label, TabWidth, TabHeight, TabTextScale);
                tab.OnLeftClick += (evt, element) => Select(type);
                _tabs[type] = tab;
                row.InsertChild(tab);
            }

            // The rest of the row, which pushes the Export button to the right end, holds the export folder right next
            // to it: as wide as the space left, up to FolderMaxWidth.
            UIElement folderArea = UIFactory.Create<UIElement>(Dim.Px(0f), Dim.Px(TabHeight));
            OutputFolderButton folder = new OutputFolderButton(TabHeight, FolderTextScale).WithWidth(Dim.Fill()).WithHAlign(1f);
            folder.MaxWidth.Set(FolderMaxWidth, 0f);
            folder.OnLeftClick += (evt, element) => OutputFolderRequested?.Invoke();
            folderArea.Append(folder);
            row.InsertFillingChild(folderArea);

            // The project menu (Plans/ProjectSaveLoad.md): save now / a copy, open another, start a new one.
            ProjectButton project = new ProjectButton(TabHeight, TabTextScale);
            project.OnLeftClick += (evt, element) => ProjectMenuRequested?.Invoke(project.GetDimensions().ToRectangle());
            row.InsertChild(project);

            LabeledButton export = new LabeledButton(ExportText, ExportWidth, TabHeight, TabTextScale);
            export.OnLeftClick += (evt, element) =>
            {
                // The project is written first when it changed (Plans/ProjectSaveLoad.md, decision 1).
                ProjectSession.SaveIfChanged();
                WeaponCompiler.ExportWeapon();
            };
            row.InsertChild(export);
            return row;
        }

        private void Select(ControlPanelType type)
        {
            CurrentMenu = type;
            UpdateHighlight();
            MenuSelected?.Invoke(type);
        }

        private void UpdateHighlight()
        {
            foreach (KeyValuePair<ControlPanelType, LabeledButton> tab in _tabs)
            {
                tab.Value.Selected = tab.Key == CurrentMenu;
            }
        }
    }
}
