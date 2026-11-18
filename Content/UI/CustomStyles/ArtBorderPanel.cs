using Microsoft.Xna.Framework.Graphics;
using Terraria.GameContent.UI.Elements;

namespace ZensLiveWorkshop.Content.UI.CustomStyles
{
    /// <summary>
    /// A UIPanel drawn with a hand-drawn <see cref="ArtBorderStyle"/> instead of vanilla's rounded panel: its
    /// BackgroundColor fills the inside, the art border goes around it. Padding, children and everything else are
    /// UIPanel's; vanilla's 12 px default padding is wider than the border, so content never sits on it.
    /// </summary>
    public class ArtBorderPanel : UIPanel
    {
        private readonly ArtBorderStyle _style;

        public ArtBorderPanel() : this(ArtBorderStyle.Current)
        {
        }

        public ArtBorderPanel(ArtBorderStyle style)
        {
            _style = style;
            OverrideSamplerState = SamplerState.PointClamp;
        }

        protected override void DrawSelf(SpriteBatch spriteBatch)
        {
            _style.Draw(spriteBatch, GetDimensions().ToRectangle(), BackgroundColor);
        }
    }
}
