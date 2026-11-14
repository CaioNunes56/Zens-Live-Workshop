using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.GameContent;
using ZensLiveWorkshop.Content.Saving;
using ZensLiveWorkshop.Content.UI.Components;
using ZensLiveWorkshop.Content.UI.Projects;

namespace ZensLiveWorkshop.Content.UI.ControlPanels
{
    /// <summary>
    /// The selector row's "Project" button (Plans/ProjectSaveLoad.md): opens the Project menu (the owner does, on click).
    /// A small square in its top right corner shows the save state: none = saved (or nothing to save), gold = changes not
    /// written yet, red = the last save failed. The hover says the status and the project's folder.
    /// </summary>
    internal sealed class ProjectButton : LabeledButton
    {
        public const string ProjectText = "Project";
        /// <summary>The state square's side and its distance from the button's top right corner, in pixels.</summary>
        private const int DotSize = 8;
        private const int DotInset = 4;
        private static readonly Color UnsavedColor = SelectedBackground;
        private static readonly Color FailedColor = Color.Red;

        /// <summary>Wide enough for its label and the state square beside it.</summary>
        public static float WidthAt(float textScale) => WidthFor(ProjectText, textScale) + DotSize + DotInset;

        public ProjectButton(float height, float textScale)
            : base(ProjectText, WidthAt(textScale), height, textScale)
        {
        }

        protected override void DrawSelf(SpriteBatch spriteBatch)
        {
            base.DrawSelf(spriteBatch);
            Color? dot = ProjectSession.State switch
            {
                ProjectSaveState.Unsaved => UnsavedColor,
                ProjectSaveState.Failed => FailedColor,
                _ => null,
            };
            if (dot.HasValue)
            {
                Rectangle area = GetDimensions().ToRectangle();
                Rectangle square = new Rectangle(area.Right - DotInset - DotSize, area.Top + DotInset, DotSize, DotSize);
                spriteBatch.Draw(TextureAssets.MagicPixel.Value, square, dot.Value);
            }
            if (IsMouseHovering)
                Main.instance.MouseText(ProjectStatusText.Hover());
        }
    }
}
