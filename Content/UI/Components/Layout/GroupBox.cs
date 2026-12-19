using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria.GameContent;
using Terraria.GameContent.UI.Elements;
using Terraria.UI;

namespace ZensLiveWorkshop.Content.UI.Components.Layout
{
    /// <summary>
    /// A titled section: a coloured header bar with the title, then a <see cref="StackPanel"/> body on a darker background.
    /// Add the controls with <see cref="InsertChild"/> / <see cref="InsertSpace"/> (or hand <see cref="Body"/> to a
    /// ParameterEditor); a horizontal body is a <see cref="Row"/> inserted into it. The size is the caller's: give it any
    /// size, or call <see cref="FitHeight"/> after filling it to make it exactly as tall as its content (children with pixel
    /// heights, StackPanel.ContentHeight). See the ui-group-box pattern (DRAFT).
    /// </summary>
    public class GroupBox : UIElement
    {
        public const float HeaderHeight = 26f;
        public const float DefaultPadding = 6f;

        private const float TitleTextScale = 0.85f;

        private static readonly Color DefaultHeaderColor = new Color(147, 237, 237);
        private static readonly Color BodyColor = new Color(33, 43, 79) * 0.8f;

        private readonly float _padding;
        private readonly UIText _title;

        /// <summary>The section's content, under the header (inner padding on every side).</summary>
        public StackPanel Body { get; }

        public Color HeaderColor { get; set; } = DefaultHeaderColor;

        /// <summary>The height that shows the header and every child of the body whole.</summary>
        public float FittedHeight => HeaderHeight + (2f * _padding) + Body.ContentHeight;

        public GroupBox(string title, float padding = DefaultPadding)
        {
            _padding = padding;

            // Centred on the header bar in Recalculate, once the text's height is known.
            _title = new UIText(title, TitleTextScale).WithLeft(Dim.Px(padding));
            _title.IgnoresMouseInteraction = true;

            Body = new StackPanel()
                .WithSize(Dim.Fill(-2f * padding), Dim.Fill(-(HeaderHeight + (2f * padding))))
                .WithPosition(Dim.Px(padding), Dim.Px(HeaderHeight + padding));

            base.Append(_title);
            base.Append(Body);
        }

        public void SetTitle(string title) => _title.SetText(title);

        public void InsertChild(UIElement element) => Body.InsertChild(element);

        public void InsertSpace(float height, bool withSeparator = false) => Body.InsertSpace(height, withSeparator);

        /// <summary>Makes the box exactly as tall as <see cref="FittedHeight"/>; call it after filling the body.</summary>
        public void FitHeight() => Height.Set(FittedHeight, 0f);

        public override void Recalculate()
        {
            base.Recalculate();

            // The title's pixel height is only known now: centre it on the header bar.
            float titleTop = (HeaderHeight - _title.GetOuterDimensions().Height) / 2f;
            if (Math.Abs(_title.Top.Pixels - titleTop) > float.Epsilon)
            {
                _title.Top.Set(titleTop, 0f);
                _title.Recalculate();
            }
        }

        protected override void DrawSelf(SpriteBatch spriteBatch)
        {
            Rectangle area = GetDimensions().ToRectangle();
            Rectangle header = new Rectangle(area.X, area.Y, area.Width, (int)HeaderHeight);
            Rectangle body = new Rectangle(area.X, area.Y + (int)HeaderHeight, area.Width, Math.Max(0, area.Height - (int)HeaderHeight));

            spriteBatch.Draw(TextureAssets.MagicPixel.Value, body, BodyColor);
            spriteBatch.Draw(TextureAssets.MagicPixel.Value, header, HeaderColor);
        }

        [Obsolete("Use InsertChild instead of Append on GroupBox.", true)]
        public new void Append(UIElement element)
        {
            throw new InvalidOperationException("Do not use Append() on a GroupBox. Use InsertChild() instead.");
        }

        [Obsolete("Use Body.Clear() instead of RemoveAllChildren on GroupBox.", true)]
        public new void RemoveAllChildren()
        {
            throw new InvalidOperationException("Do not use RemoveAllChildren() on a GroupBox. Use Body.Clear() instead.");
        }
    }
}
