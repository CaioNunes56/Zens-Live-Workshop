using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.GameContent.UI.Elements;
using ZensLiveWorkshop.Content.UI.Components;

namespace ZensLiveWorkshop.Content.UI.Timeline
{
    /// <summary>
    /// A lane's side box (the block lanes' "active: N" box and remove button, the automation lanes' name box and remove
    /// button): a panel that shows a tooltip while hovered and, as a button, the shared button tones.
    /// </summary>
    internal sealed class LaneHoverPanel : UIPanel
    {
        private readonly string _hoverText;
        private readonly bool _highlightOnHover;

        public LaneHoverPanel(string hoverText, bool highlightOnHover)
        {
            _hoverText = hoverText;
            _highlightOnHover = highlightOnHover;
        }

        protected override void DrawSelf(SpriteBatch spriteBatch)
        {
            if (_highlightOnHover)
                BackgroundColor = IsMouseHovering ? LabeledButton.HoverBackground : LabeledButton.IdleBackground;

            base.DrawSelf(spriteBatch);

            if (IsMouseHovering)
                Main.instance.MouseText(_hoverText);
        }
    }
}
