using System;
using System.Collections.Generic;
using System.Linq;
using Terraria.GameContent.UI.Elements;
using Terraria.UI;
using ZensLiveWorkshop.Content.UI.Components;
using ZensLiveWorkshop.Content.UI.Components.Layout;
using ZensLiveWorkshop.Content.UI.Projects;
using ZensLiveWorkshop.Content.UI.SelectionCards;
using ZensLiveWorkshop.Content.UI.SpritePicker;
using ZensLiveWorkshop.Content.Workshop;
using ZensLiveWorkshop.Content.Workshop.Categories;

namespace ZensLiveWorkshop.Content.UI.Windows
{
    /// <summary>
    /// The first step in both hosts (Plans/SelectionCards.md): what to create, as levels of selection cards from
    /// <see cref="CreationCatalog.Root"/>. A header row (Back + breadcrumb: "Create", "Create > Weapons",
    /// "Create > Weapons > Melee: Select a sprite") over the content: a <see cref="SelectionCardGrid"/> of the current
    /// level, or, after a leaf, that weapon class's <see cref="SpritePickerWindow"/>. A non-leaf card goes one level
    /// down; a leaf sets <see cref="WorkshopValues.SelectedWeaponClass"/> and shows the sprite list; confirming a cut
    /// stores it in <see cref="WorkshopValues.ProjectileSpriteCut"/> and raises <see cref="SpriteSelected"/>
    /// (<see cref="WorkshopUIState"/> continues with the output folder). Back first cancels an open popup (the sprite
    /// cutter) like Escape does, else goes one level up; hidden at the root. The host sizes this element.
    /// The "My projects" leaf (<see cref="CreationCategory.OpensProjects"/>) shows the saved projects list instead
    /// (<see cref="ProjectPickerWindow"/>, Plans/ProjectSaveLoad.md), opening through <see cref="ProjectOpener"/>.
    /// </summary>
    internal class CreationSelectionWindow : UIElement
    {
        private const float HeaderHeight = 36f;
        private const float HeaderGap = 10f;
        private const float BackButtonWidth = 44f;
        private const float BackButtonTextScale = 1f;
        private const string BackButtonText = "<";
        private const float TitleTextScale = 0.6f;
        private const string BreadcrumbSeparator = " > ";
        /// <summary>Appended to the breadcrumb while the sprite list is shown (wording decided in Plans/SpriteSelectionMenu.md).</summary>
        private const string SpriteStepSuffix = ": Select a sprite";
        private const float ContentGap = 10f;

        /// <summary>The levels below the root the user went into, deepest last; a leaf on top = the sprite list.</summary>
        private readonly Stack<CreationCategory> _path = new();
        private UIPanel _backgroundPanel;
        private StackPanel _layout;

        /// <summary>A sprite and its cut were chosen: the sprite's file path.</summary>
        public event Action<string> SpriteSelected;

        /// <summary>How the host opens a saved project (folder, from its backup): null when it opened, else why not.</summary>
        public Func<string, bool, string> ProjectOpener { get; set; }

        public override void OnInitialize()
        {
            base.OnInitialize();

            _backgroundPanel = UIFactory.Create<UIPanel>(Dim.Fill(), Dim.Fill()).WithAlign(0.5f, 0.5f);
            _layout = new StackPanel().WithSize(Dim.Fill(), Dim.Fill());
            _backgroundPanel.Append(_layout);
            Append(_backgroundPanel);

            Rebuild();
        }

        private CreationCategory Current => _path.Count > 0 ? _path.Peek() : CreationCatalog.Root;

        private bool ShowingSpriteList => _path.Count > 0 && _path.Peek().IsLeaf && !_path.Peek().OpensProjects;

        private bool ShowingProjects => _path.Count > 0 && _path.Peek().OpensProjects;

        /// <summary>Rebuilds the header and the content for the current level (the StackPanel can't swap one child).</summary>
        private void Rebuild()
        {
            _layout.Clear();
            _layout.InsertChild(BuildHeader());
            _layout.InsertSpace(ContentGap);

            UIElement content = ShowingProjects ? new ProjectPickerWindow(OpenProject, showCancelButton: false)
                : ShowingSpriteList ? BuildSpritePicker(Current)
                : BuildCardGrid(Current);
            content.WithWidth(Dim.Fill());
            _layout.InsertFillingChild(content);

            _layout.Activate();
            _layout.Recalculate();
        }

        private Row BuildHeader()
        {
            Row header = new Row(HeaderGap) { AutoHeight = false };
            header.Height.Set(HeaderHeight, 0f);

            if (_path.Count > 0)
            {
                LabeledButton back = new LabeledButton(BackButtonText, BackButtonWidth, HeaderHeight, BackButtonTextScale);
                back.OnLeftClick += (evt, element) => GoBack();
                header.InsertChild(back);
            }
            else
            {
                // Nothing to undo at the root: the title stays where it is on the other levels.
                header.InsertSpace(BackButtonWidth);
            }

            UIText title = new UIText(Breadcrumb(), TitleTextScale, large: true).WithVAlign(0.5f);
            header.InsertFillingChild(title);
            return header;
        }

        private string Breadcrumb()
        {
            string crumbs = string.Join(BreadcrumbSeparator, new[] { CreationCatalog.RootLabel }.Concat(_path.Reverse().Select(category => category.Label)));
            return ShowingSpriteList ? crumbs + SpriteStepSuffix : crumbs;
        }

        private SelectionCardGrid BuildCardGrid(CreationCategory level)
        {
            SelectionCardGrid grid = new SelectionCardGrid(level);
            grid.Selected += Enter;
            return grid;
        }

        /// <summary>
        /// Lists the class's sprites (SpritePickerWindow: choosing one opens the sprite cutter). Confirming the cut
        /// stores it in WorkshopValues.ProjectileSpriteCut and continues with the selected sprite (SpriteSelected).
        /// </summary>
        private SpritePickerWindow BuildSpritePicker(CreationCategory leaf)
        {
            SpritePickerWindow picker = new SpritePickerWindow(leaf.WeaponClass.Value, currentPath: WorkshopValues.RuntimeProjectileTexturePath);
            picker.SpriteChosen += (spritePath, cut) =>
            {
                WorkshopValues.ProjectileSpriteCut = cut;
                SpriteSelected?.Invoke(spritePath);
            };
            return picker;
        }

        /// <summary>A card was picked: one level down, or the leaf's sprite list.</summary>
        private void Enter(CreationCategory category)
        {
            if (category.Upcoming)
                return;

            if (category.IsLeaf && !category.OpensProjects)
            {
                if (category.WeaponClass == null)
                    return;   // a leaf kind this window doesn't handle yet
                // Remembered so later sprite choices (Transform Block) list the same input folder.
                WorkshopValues.SelectedWeaponClass = category.WeaponClass.Value;
            }

            _path.Push(category);
            Rebuild();
        }

        private string OpenProject(string folder, bool fromBackup) => ProjectOpener?.Invoke(folder, fromBackup) ?? NoOpenerText;

        private const string NoOpenerText = "Projects can't be opened from here.";

        /// <summary>Back: what Escape does first (cancel the topmost popup, e.g. the sprite cutter), else one level up.</summary>
        private void GoBack()
        {
            if (ModalPopup.FindTopmost(this)?.TryCancel() == true)
                return;

            if (_path.Count == 0)
                return;

            _path.Pop();
            Rebuild();
        }
    }
}
