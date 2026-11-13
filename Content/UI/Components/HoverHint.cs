using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.UI;

namespace ZensLiveWorkshop.Content.UI.Components
{
    /// <summary>
    /// Shows a text next to the mouse while it is over the element this is attached to (<see cref="AttachTo"/>), with
    /// vanilla's <c>Main.instance.MouseText</c>. That call draws at once, so it has to run while drawing (DrawSelf), as
    /// in ActionBlockButton and OutputFolderButton; this invisible child does it for any control without changing it.
    /// It fills its host and ignores the mouse, so the host keeps getting the clicks and drags.
    /// </summary>
    internal sealed class HoverHint : UIElement
    {
        private readonly UIElement _host;
        private readonly string _text;

        private HoverHint(UIElement host, string text)
        {
            _host = host;
            _text = text;
            this.WithSize(Dim.Fill(), Dim.Fill());
            IgnoresMouseInteraction = true;
        }

        /// <summary>Adds the hint to <paramref name="host"/> (as its last child, so it is drawn after the host's own parts).</summary>
        public static void AttachTo(UIElement host, string text) => host.Append(new HoverHint(host, text));

        protected override void DrawSelf(SpriteBatch spriteBatch)
        {
            if (_host.IsMouseHovering)
                Main.instance.MouseText(_text);
        }
    }
}
