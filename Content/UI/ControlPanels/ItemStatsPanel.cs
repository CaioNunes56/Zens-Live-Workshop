using System.Collections.Generic;
using System.Globalization;
using Microsoft.Xna.Framework;
using Terraria.GameContent.UI.Elements;
using Terraria.UI;
using ZensLiveWorkshop.Content.Behavior;
using ZensLiveWorkshop.Content.CodeGeneration;
using ZensLiveWorkshop.Content.Parameters;
using ZensLiveWorkshop.Content.UI.Components;
using ZensLiveWorkshop.Content.UI.Components.Layout;
using ZensLiveWorkshop.Content.Workshop;
using ZensLiveWorkshop.Content.Workshop.ControlPanelSettings;

namespace ZensLiveWorkshop.Content.UI.ControlPanels
{
    /// <summary>
    /// The Stats tab: everything about the weapon that isn't motion, in <see cref="GroupBox"/>es built from parameters
    /// (<see cref="ParameterEditor"/>): Combat, Use and Item and Shop from <see cref="WeaponStateSettings"/>'s groups, Projectile
    /// from <see cref="ProjectileStatsSettings"/>. Edits apply to the in-world weapon on its next use (rarity and price at once,
    /// RuntimeItem.UpdateInventory), to the menu previewer's swing at once, and to the generated item on export.
    /// Two arrangements of the same groups:
    /// <list type="bullet">
    /// <item>Wide (the menu, a fixed 200 px panel): all groups side by side in one row, each as tall as the panel.</item>
    /// <item>Tall (the arena, the left part of the screen): two groups per row, each row as tall as its taller group.</item>
    /// </list>
    /// </summary>
    internal class ItemStatsPanel : UIElement, IPopupHostUser
    {
        /// <summary>Inner padding of the panel in the wide layout: thinner than a UIPanel's own, so the groups get the 200 px.</summary>
        private const float WidePanelPadding = 6f;
        private const float StackPadding = 10f;
        private const float GroupGap = 10f;
        private const float HeaderGap = 4f;
        private const float HeaderTextScale = 0.8f;
        private const string HeaderText = "Item Stats";
        private const int GroupsPerRowTall = 2;

        private const string CombatTitle = "Combat";
        private const string UseTitle = "Use";
        private const string ItemTitle = "Item";
        private const string ShopTitle = "Shop";
        private const string ProjectileTitle = "Projectile";
        private const string SplashTitle = "Splash";
        private const string ClassNameNotePrefix = "Class name: ";
        /// <summary>Height of the Item group's class-name line.</summary>
        private const float NoteLineHeight = 20f;

        private readonly bool _wide;
        private readonly PopupHostRelay _popupRelay;
        private GroupBox _useGroup;
        private GroupBox _itemGroup;
        private GroupBox _projectileGroup;
        private GroupBox _splashGroup;
        private UIText _classNameNote;

        /// <summary>Set by the window hosting the panel (after it was built): the dropdowns open their lists through it.</summary>
        public IPopupHost PopupHost { get; set; }

        /// <param name="wide">True = the menu's one-row layout, false = the arena's two groups per row.</param>
        public ItemStatsPanel(bool wide)
        {
            _wide = wide;
            _popupRelay = new PopupHostRelay(this);
        }

        public override void OnInitialize()
        {
            UIPanel background = UIFactory.Create<UIPanel>(Dim.Fill(), Dim.Fill());

            List<GroupBox> groups = new List<GroupBox>
            {
                CreateGroup(CombatTitle, WorkshopValues.CurrentWeapon.Settings, WeaponStateSettings.CombatParameters, out _),
                CreateGroup(UseTitle, WorkshopValues.CurrentWeapon.Settings, WeaponStateSettings.UseParameters, out _useGroup),
                CreateItemGroup(out _itemGroup),
                CreateGroup(ShopTitle, WorkshopValues.CurrentWeapon.Settings, WeaponStateSettings.ShopParameters, out _),
                CreateGroup(ProjectileTitle, WorkshopValues.ProjectileSettings.Settings, ProjectileStatsSettings.ProjectileParameters, out _projectileGroup, OnProjectileStatChanged),
                // Its own group (radius, style, percent): in the menu's 200 px panel the percent was below the Projectile
                // group's visible part (seven settings, about 286 px in a 150 px body) and only showed by scrolling.
                CreateGroup(SplashTitle, WorkshopValues.ProjectileSettings.Settings, ProjectileStatsSettings.SplashParameters, out _splashGroup, OnProjectileStatChanged),
            };
            UpdateTitles();

            if (_wide)
            {
                background.WithPadding(WidePanelPadding);
                background.Append(BuildWide(groups));
            }
            else
            {
                background.Append(BuildTall(groups));
            }
            Append(background);
        }

        public override void Update(GameTime gameTime)
        {
            base.Update(gameTime);
            UpdateTitles();
        }

        private GroupBox CreateGroup(string title, ParameterSet values, IReadOnlyList<Parameter> only, out GroupBox group,
            System.Action<Parameter> userChanged = null)
        {
            group = new GroupBox(title);
            // The menu's groups have the panel's fixed height: settings that appear (the splash ones) scroll there (ui-text-fit).
            if (_wide)
                group.Body.EnableScrolling();
            ParameterEditor editor = new ParameterEditor(group.Body, values, ParameterEditor.ControlGap, only, _popupRelay, fillWidth: true);
            if (userChanged != null)
                editor.UserChanged += userChanged;
            return group;
        }

        /// <summary>
        /// A shorter lifetime than the timeline blocks reach shrinks them all in proportion (TimelineFit, the slider's hint
        /// says so). In the arena's tall layout the group is as tall as its content, which changes when the splash settings
        /// appear or hide: it is fitted again (its row grows with it on the Recalculate).
        /// </summary>
        private void OnProjectileStatChanged(Parameter parameter)
        {
            if (parameter == ProjectileStatsSettings.LifetimeParameter)
                TimelineFit.FitTimeline(WorkshopValues.Behavior, WorkshopValues.Lifetime);

            if (!_wide && _projectileGroup != null)
            {
                // The editor rebuilds its controls through DeferredUIActions (queued after this handler), so the refit is
                // queued from a queued action: it runs on the next frame, after the rebuild.
                DeferredUIActions.Enqueue(() => DeferredUIActions.Enqueue(() =>
                {
                    _projectileGroup.FitHeight();
                    _splashGroup?.FitHeight();
                    Recalculate();
                }));
            }
        }

        /// <summary>
        /// The Item group: its parameters, then a line showing the generated class name when it differs from the typed
        /// name. The parameters get their own StackPanel (a ParameterEditor owns its whole panel), sized to its content.
        /// </summary>
        private GroupBox CreateItemGroup(out GroupBox group)
        {
            group = new GroupBox(ItemTitle);

            StackPanel stats = new StackPanel();
            new ParameterEditor(stats, WorkshopValues.CurrentWeapon.Settings, ParameterEditor.ControlGap, WeaponStateSettings.ItemParameters, _popupRelay, fillWidth: true);
            stats.WithSize(Dim.Fill(), Dim.Px(stats.ContentHeight));
            group.InsertChild(stats);

            // A fixed-height line (UIText sets only its minimum height, which StackPanel.ContentHeight doesn't count).
            UIElement noteLine = UIFactory.Create<UIElement>(Dim.Fill(), Dim.Px(NoteLineHeight));
            _classNameNote = new UIText(string.Empty, ParameterEditor.NoteTextScale).WithVAlign(0.5f);
            noteLine.Append(_classNameNote);
            group.InsertChild(noteLine);
            return group;
        }

        /// <summary>The menu: one row, the groups sharing the width equally, as tall as the panel.</summary>
        private Row BuildWide(List<GroupBox> groups)
        {
            Row row = new Row(GroupGap) { AutoHeight = false }.WithHeight(Dim.Fill());
            float share = 1f / groups.Count;
            float gapShare = GroupGap * (groups.Count - 1) / groups.Count;
            foreach (GroupBox group in groups)
            {
                row.InsertChild(group.WithSize(Dim.Of(-gapShare, share), Dim.Fill()));
            }
            return row;
        }

        /// <summary>The arena: the header, then rows of two groups, each group as tall as its content.</summary>
        private StackPanel BuildTall(List<GroupBox> groups)
        {
            StackPanel layout = new StackPanel(StackPadding).WithSize(Dim.Fill(), Dim.Fill());

            UIText header = new UIText(HeaderText, HeaderTextScale, large: false).WithHAlign(0.5f);
            header.TextColor = Color.Gold;
            layout.InsertChild(header);
            layout.InsertSpace(HeaderGap);

            float share = 1f / GroupsPerRowTall;
            float gapShare = GroupGap * (GroupsPerRowTall - 1) / GroupsPerRowTall;
            Row row = null;
            for (int i = 0; i < groups.Count; i++)
            {
                if (i % GroupsPerRowTall == 0)
                {
                    row = new Row(GroupGap);
                    layout.InsertChild(row);
                }

                GroupBox group = groups[i].WithWidth(Dim.Of(-gapShare, share));
                group.FitHeight();
                // Row.AutoHeight grows the row to the tallest group inserted so far.
                row.InsertChild(group);
            }
            return layout;
        }

        /// <summary>Titles that show derived values: swings per second for the use time, the class for the item.</summary>
        private void UpdateTitles()
        {
            WeaponStateSettings weapon = WorkshopValues.CurrentWeapon;
            float swingsPerSecond = (float)TickRule.TicksPerSecond / weapon.UseTime;
            _useGroup?.SetTitle($"{UseTitle}  ({swingsPerSecond.ToString("0.0", CultureInfo.InvariantCulture)} swings/s)");
            _itemGroup?.SetTitle($"{ItemTitle}  ({weapon.Class})");

            // The generated class (and file) name, when cleaning the typed name into a C# identifier changed it.
            string className = WeaponCompiler.ItemClassName(weapon);
            _classNameNote?.SetText(className != weapon.Name ? $"{ClassNameNotePrefix}{className}" : string.Empty);
        }

        /// <summary>
        /// The panel's controls are built before the window hands it its <see cref="PopupHost"/> (OnInitialize runs on
        /// Activate, the host is set right after): the dropdowns get this relay, which asks for the host when they open.
        /// </summary>
        private sealed class PopupHostRelay : IPopupHost
        {
            private readonly ItemStatsPanel _panel;

            public PopupHostRelay(ItemStatsPanel panel)
            {
                _panel = panel;
            }

            public void ShowPopup(UIElement content) => _panel.PopupHost?.ShowPopup(content);

            public void ShowPopupAt(UIElement content, Rectangle anchor) => _panel.PopupHost?.ShowPopupAt(content, anchor);

            public void ClosePopup(UIElement content) => _panel.PopupHost?.ClosePopup(content);
        }
    }
}
