using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using System;
using System.Globalization;
using Terraria;
using Terraria.GameContent.UI.Elements;
using Terraria.UI;
using ZensLiveWorkshop.Content.Previewer;
using ZensLiveWorkshop.Content.Saving;
using ZensLiveWorkshop.Content.UI.Components;
using ZensLiveWorkshop.Content.UI.Components.Layout;
using ZensLiveWorkshop.Content.UI.SpritePicker;

namespace ZensLiveWorkshop.Content.UI.Projects
{
    /// <summary>
    /// One saved project in the list (Plans/ProjectSaveLoad.md), SpriteFileRow's shape: a coloured box with the weapon's
    /// name and "Melee, saved 2026-11-14 18:05", a divider, the sprite (SheetPreviewStrip) and, at the right end, Copy and
    /// Delete. A click anywhere but the buttons opens it (<see cref="Opened"/>), also an unreadable one (opening then says
    /// why and offers its backup). Rows sort by their place in the list (<see cref="ListOrder"/>: most recent first).
    /// </summary>
    internal sealed class ProjectFileRow : UIPanel
    {
        public const float RowHeight = SpriteFileRow.RowHeight;
        private const float NameColumnWidth = 200f;
        private const float NameInset = 8f;
        private const float DividerWidth = 10f;
        private const float ButtonGap = 8f;
        private const float ButtonHeight = 30f;
        private const float NameTextScale = 0.85f;
        private const float DetailTextScale = 0.6f;
        private const float ButtonTextScale = 0.8f;
        private const float NameLineVAlign = 0.3f;
        private const float DetailLineVAlign = 0.72f;
        private const string SavedFormat = "{0}, saved {1}";
        private const string DateFormat = "yyyy-MM-dd HH:mm";
        private const string UnreadableText = "can't be read";
        public const string CopyText = "Copy";
        public const string DeleteText = "Delete";

        private static readonly Color NameBackground = new Color(24, 70, 92) * 0.9f;
        private static readonly Color UnreadableNameBackground = new Color(30, 30, 30) * 0.9f;
        private static readonly Color DetailTextColor = Color.LightGray;
        private static readonly Color UnreadableTextColor = Color.Gray;

        private readonly LabeledButton _copy;
        private readonly LabeledButton _delete;

        public ProjectSummary Project { get; }

        public int ListOrder { get; }

        public event Action<ProjectSummary> Opened;

        public event Action<ProjectSummary> CopyClicked;

        public event Action<ProjectSummary> DeleteClicked;

        /// <summary>The width the two buttons and their gaps take at the row's right end.</summary>
        public static float ButtonsWidth =>
            LabeledButton.WidthFor(CopyText, ButtonTextScale) + LabeledButton.WidthFor(DeleteText, ButtonTextScale) + (3f * ButtonGap);

        public ProjectFileRow(ProjectSummary project, int listOrder)
        {
            Project = project;
            ListOrder = listOrder;
            bool readable = project.Error == null;
            this.WithSize(Dim.Fill(), Dim.Px(RowHeight)).WithPadding(0f);

            Row row = new Row(0f) { AutoHeight = false };
            row.Height.Set(0f, 1f);

            UIPanel nameColumn = UIFactory.Create<UIPanel>(Dim.Px(NameColumnWidth), Dim.Fill()).WithPadding(0f);
            nameColumn.BackgroundColor = readable ? NameBackground : UnreadableNameBackground;
            nameColumn.BorderColor = Color.Transparent;
            nameColumn.IgnoresMouseInteraction = true;
            float textWidth = NameColumnWidth - (2f * NameInset);
            UIText name = new UIText(TextShortener.Shorten(project.Name, textWidth, NameTextScale), NameTextScale)
                .WithLeft(Dim.Px(NameInset)).WithVAlign(NameLineVAlign);
            name.IgnoresMouseInteraction = true;
            UIText detail = new UIText(TextShortener.Shorten(DetailText(project), textWidth, DetailTextScale), DetailTextScale)
                .WithLeft(Dim.Px(NameInset)).WithVAlign(DetailLineVAlign);
            detail.IgnoresMouseInteraction = true;
            detail.TextColor = readable ? DetailTextColor : UnreadableTextColor;
            if (!readable)
                name.TextColor = UnreadableTextColor;
            nameColumn.Append(name);
            nameColumn.Append(detail);
            row.InsertChild(nameColumn);
            row.InsertSpace(DividerWidth, withSeparator: true);

            Texture2D texture = project.SpritePath != null ? PreviewTextureCache.Get(project.SpritePath) : null;
            SheetPreviewStrip strip = new SheetPreviewStrip(texture).WithHeight(Dim.Fill());
            strip.IgnoresMouseInteraction = true;
            row.InsertFillingChild(strip);

            row.InsertSpace(ButtonGap);
            _copy = new LabeledButton(CopyText, LabeledButton.WidthFor(CopyText, ButtonTextScale), ButtonHeight, ButtonTextScale).WithVAlign(0.5f);
            _copy.OnLeftClick += (evt, element) => CopyClicked?.Invoke(Project);
            row.InsertChild(_copy);
            row.InsertSpace(ButtonGap);
            _delete = new LabeledButton(DeleteText, LabeledButton.WidthFor(DeleteText, ButtonTextScale), ButtonHeight, ButtonTextScale).WithVAlign(0.5f);
            _delete.OnLeftClick += (evt, element) => DeleteClicked?.Invoke(Project);
            row.InsertChild(_delete);
            row.InsertSpace(ButtonGap);
            Append(row);
        }

        private static string DetailText(ProjectSummary project)
        {
            if (project.Error != null)
                return UnreadableText;
            string saved = project.SavedAtUtc?.ToLocalTime().ToString(DateFormat, CultureInfo.InvariantCulture) ?? string.Empty;
            return string.Format(CultureInfo.InvariantCulture, SavedFormat, project.WeaponClass, saved);
        }

        /// <summary>Clicks on Copy / Delete bubble up here too (UI events go to every parent): only the rest of the row opens.</summary>
        public override void LeftClick(UIMouseEvent evt)
        {
            base.LeftClick(evt);
            if (evt.Target != _copy && evt.Target != _delete)
                Opened?.Invoke(Project);
        }

        public override int CompareTo(object obj) => obj is ProjectFileRow other ? ListOrder.CompareTo(other.ListOrder) : base.CompareTo(obj);

        protected override void DrawSelf(SpriteBatch spriteBatch)
        {
            bool hovered = IsMouseHovering && !_copy.IsMouseHovering && !_delete.IsMouseHovering;
            BackgroundColor = hovered ? LabeledButton.HoverBackground : LabeledButton.IdleBackground;
            base.DrawSelf(spriteBatch);
            if (hovered)
                Main.instance.MouseText(Project.Error == null ? Project.Name : $"{Project.Name}: {Project.Error}");
        }
    }
}
