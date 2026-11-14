using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using System.IO;
using Terraria;
using Terraria.UI;
using ZensLiveWorkshop.Content.CodeGeneration;
using ZensLiveWorkshop.Content.UI.Components;
using ZensLiveWorkshop.Content.Workshop;

namespace ZensLiveWorkshop.Content.UI.ControlPanels
{
    /// <summary>
    /// Shows where Export writes the weapon (<see cref="WorkshopValues.OutputPath"/>): the folder's path inside ModSources,
    /// starting with the mod's name ("MyMod/Content/Items"), or the folder's own name in orange when it isn't inside a
    /// mod there. Hover = the full path; click = choose another folder (the owner opens the file explorer: subscribe to
    /// OnLeftClick). As wide as its parent up to <see cref="MaxWidth"/> (set by the caller), right-aligned; the text is
    /// cut with "..." to fit and refreshed whenever the path or the width changes.
    /// </summary>
    internal class OutputFolderButton : LabeledButton
    {
        private const string HoverFormat = "Export folder: {0}\nThis weapon goes into: {1}\nClick to choose another folder";
        private const string NoFolderText = "No export folder";
        /// <summary>Space kept free on both sides of the text.</summary>
        private const float TextMargin = 8f;
        private static readonly Color OutsideModSourcesColor = Color.Orange;

        private readonly float _textScale;
        private string _shownPath;
        private float _shownWidth = -1f;

        public OutputFolderButton(float height, float textScale) : base(string.Empty, 0f, height, textScale)
        {
            _textScale = textScale;
        }

        public override void Update(GameTime gameTime)
        {
            base.Update(gameTime);

            string path = WorkshopValues.OutputPath;
            float width = GetDimensions().Width;
            if (path == _shownPath && width == _shownWidth)
                return;

            _shownPath = path;
            _shownWidth = width;

            string insideModSources = GeneratedIdentifiers.PathInsideModSources(path);
            string text = string.IsNullOrEmpty(path) ? NoFolderText : insideModSources ?? Path.GetFileName(Path.TrimEndingDirectorySeparator(path));
            TextColor = insideModSources == null && !string.IsNullOrEmpty(path) ? OutsideModSourcesColor : Color.White;
            SetText(TextShortener.Shorten(text, width - (2f * TextMargin), _textScale));
        }

        protected override void DrawSelf(SpriteBatch spriteBatch)
        {
            base.DrawSelf(spriteBatch);
            if (!IsMouseHovering)
                return;

            Main.instance.MouseText(string.IsNullOrEmpty(_shownPath)
                ? NoFolderText
                : string.Format(HoverFormat, _shownPath, WeaponCompiler.ExportFolder()));
        }
    }
}
