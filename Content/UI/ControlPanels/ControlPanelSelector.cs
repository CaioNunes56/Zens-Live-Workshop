using System;
using System.Collections.Generic;
using Terraria.UI;
using ZensLiveWorkshop.Content.CodeGeneration;
using ZensLiveWorkshop.Content.UI.Components;
using ZensLiveWorkshop.Content.UI.Components.Layout;

namespace ZensLiveWorkshop.Content.UI.ControlPanels
{
    /// <summary>
    /// The workshop window's top bar: one labelled tab per control panel (Motion | Stats | Behaviour), the open one
    /// highlighted, and at the right end the Export button, always there whatever panel is open (it writes the generated
    /// weapon into the chosen output folder, WeaponCompiler.ExportWeapon).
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

            // Pushes the Export button to the right end.
            row.InsertFillingChild(UIFactory.Create<UIElement>(Dim.Px(0f), Dim.Px(TabHeight)));

            LabeledButton export = new LabeledButton(ExportText, ExportWidth, TabHeight, TabTextScale);
            export.OnLeftClick += (evt, element) => WeaponCompiler.ExportWeapon();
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
