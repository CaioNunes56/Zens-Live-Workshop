using Microsoft.Xna.Framework.Graphics;
using Terraria.ModLoader.UI.Elements;

namespace ZensLiveWorkshop.Content.UI.Components
{
    /// <summary>
    /// UIGrid (tModLoader) moves its inner list to the scrollbar position in DrawSelf and sets item positions at the
    /// end of RecalculateChildren, but never re-lays itself out afterwards, so both only show up on the next
    /// Recalculate. Recalculating after base.DrawSelf applies them in the same frame (see the ui-scroll-grid pattern).
    /// UNVERIFIED: assumed to be equivalent to what vanilla UIList does in its own DrawSelf.
    /// </summary>
    internal class ScrollRefreshingGrid : UIGrid
    {
        protected override void DrawSelf(SpriteBatch spriteBatch)
        {
            base.DrawSelf(spriteBatch);
            Recalculate();
        }
    }
}
