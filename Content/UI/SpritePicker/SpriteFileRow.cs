using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Graphics;
using System;
using System.IO;
using Terraria;
using Terraria.GameContent;
using Terraria.GameContent.UI.Elements;
using Terraria.UI;
using ZensLiveWorkshop.Content.UI.Components;
using ZensLiveWorkshop.Content.UI.Components.Layout;

namespace ZensLiveWorkshop.Content.UI.SpritePicker
{
    /// <summary>
    /// One sprite file in the <see cref="SpritePickerWindow"/>'s list: the file name on a coloured box (shortened to its column,
    /// the full name on hover) with the sheet's size under it, a divider, then the sheet itself (<see cref="SheetPreviewStrip"/>:
    /// 1:1 from the top-left, cropped to the row). The panel is the one click and hover target: hover brightens it,
    /// the file in use is gold (<see cref="LabeledButton"/>'s tones), an unreadable file is greyed and never raises
    /// <see cref="Selected"/>. Rows sort by file name whatever the list does (<see cref="CompareTo"/>).
    /// </summary>
    internal class SpriteFileRow : UIPanel
    {
        public const float RowHeight = 80f;
        public const float NameColumnWidth = 120f;
        /// <summary>Space between the row's left edge and the name, and between the name and the divider.</summary>
        private const float NameInset = 8f;
        /// <summary>The gap holding the vertical divider (Row.InsertSpace).</summary>
        private const float DividerWidth = 10f;
        /// <summary>The config menus' text size (the QA finding: the old 0.45 names were unreadable).</summary>
        private const float NameTextScale = 0.85f;
        private const float SizeTextScale = 0.6f;
        /// <summary>Where the two text lines sit in the row's height.</summary>
        private const float NameLineVAlign = 0.3f;
        private const float SizeLineVAlign = 0.72f;
        private const string Ellipsis = "...";
        private const string SizeFormat = "{0} x {1} px";
        private const string UnreadableSizeText = "unreadable";

        private static readonly Color SizeTextColor = Color.LightGray;
        private static readonly Color UnreadableTextColor = Color.Gray;
        /// <summary>The name box: a darker shade of the row's blue, so the name stands out in every row state.</summary>
        private static readonly Color NameBackground = new Color(30, 40, 90) * 0.9f;
        private static readonly Color UnreadableNameBackground = new Color(30, 30, 30) * 0.9f;
        private static readonly Color NameBorder = Color.Transparent;

        private readonly string _path;
        private readonly string _fileName;
        private readonly bool _current;

        /// <summary>False when the file couldn't be loaded: the row shows why and can't be picked.</summary>
        public bool Readable { get; }

        /// <summary>The row was clicked (readable rows only): the file's path.</summary>
        public event Action<string> Selected;

        /// <param name="texture">The sheet from PreviewTextureCache (shared, not disposed by the row); null = unreadable.</param>
        /// <param name="current">The file already in use: drawn gold.</param>
        public SpriteFileRow(string path, Texture2D texture, bool current)
        {
            _path = path;
            _fileName = Path.GetFileName(path);
            _current = current;
            Readable = texture != null;

            this.WithSize(Dim.Fill(), Dim.Px(RowHeight)).WithPadding(0f);

            Row row = new Row(0f) { AutoHeight = false };
            row.Height.Set(0f, 1f);
            // The panel is the click and hover target: nothing inside takes the mouse (as LabeledButton).
            row.IgnoresMouseInteraction = true;

            // A coloured box behind the name, like the selection cards' label bar.
            UIPanel nameColumn = UIFactory.Create<UIPanel>(Dim.Px(NameColumnWidth), Dim.Fill()).WithPadding(0f);
            nameColumn.BackgroundColor = Readable ? NameBackground : UnreadableNameBackground;
            nameColumn.BorderColor = NameBorder;
            nameColumn.IgnoresMouseInteraction = true;
            float nameWidth = NameColumnWidth - (2f * NameInset);
            UIText name = new UIText(Shorten(Path.GetFileNameWithoutExtension(path), nameWidth, NameTextScale), NameTextScale)
                .WithLeft(Dim.Px(NameInset)).WithVAlign(NameLineVAlign);
            string sizeText = Readable ? string.Format(SizeFormat, texture.Width, texture.Height) : UnreadableSizeText;
            UIText size = new UIText(sizeText, SizeTextScale).WithLeft(Dim.Px(NameInset)).WithVAlign(SizeLineVAlign);
            size.TextColor = Readable ? SizeTextColor : UnreadableTextColor;
            if (!Readable)
                name.TextColor = UnreadableTextColor;
            nameColumn.Append(name);
            nameColumn.Append(size);

            row.InsertChild(nameColumn);
            row.InsertSpace(DividerWidth, withSeparator: true);
            // A Row only sets its filling child's width: the strip needs the full height or it has nothing to draw into.
            row.InsertFillingChild(new SheetPreviewStrip(texture).WithHeight(Dim.Fill()));
            Append(row);
        }

        /// <summary>Cuts the name with "..." until it fits <paramref name="width"/> at <paramref name="scale"/> (a UIText would grow past its column instead).</summary>
        private static string Shorten(string name, float width, float scale)
        {
            DynamicSpriteFont font = FontAssets.MouseText.Value;
            if (font.MeasureString(name).X * scale <= width)
                return name;

            string shortened = name;
            while (shortened.Length > 1 && font.MeasureString(shortened + Ellipsis).X * scale > width)
            {
                shortened = shortened.Substring(0, shortened.Length - 1);
            }
            return shortened.TrimEnd() + Ellipsis;
        }

        public override void LeftClick(UIMouseEvent evt)
        {
            base.LeftClick(evt);
            if (Readable)
                Selected?.Invoke(_path);
        }

        /// <summary>By file name, so the list's own sort (UIList.UpdateOrder) keeps the folder order.</summary>
        public override int CompareTo(object obj)
        {
            return obj is SpriteFileRow other ? string.Compare(_fileName, other._fileName, StringComparison.OrdinalIgnoreCase) : base.CompareTo(obj);
        }

        protected override void DrawSelf(SpriteBatch spriteBatch)
        {
            bool hovered = IsMouseHovering;
            BackgroundColor = _current ? LabeledButton.SelectedBackground
                : hovered && Readable ? LabeledButton.HoverBackground
                : LabeledButton.IdleBackground;
            base.DrawSelf(spriteBatch);

            if (hovered)
                Main.instance.MouseText(_fileName);
        }
    }
}
