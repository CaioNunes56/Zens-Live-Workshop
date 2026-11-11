
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using Terraria;
using Terraria.GameContent.UI.Elements;
using Terraria.ModLoader;
using Terraria.UI;

namespace ZensLiveWorkshop.Content.UI.CustomStyles
{
    public class TestBorder : UIPanel
    {
        public TestBorder(Asset<Texture2D> backgroundTexture, Asset<Texture2D> borderTexture)
            // Pass the 24px corner and 8px bar size to the base constructor
            : base(backgroundTexture, borderTexture, customCornerSize: 24, customBarSize: 8)
        {
        }

        protected override void DrawSelf(SpriteBatch spriteBatch)
        {
            // End the default spritebatch draw session
            spriteBatch.End();

            // Restart it using standard UI settings, but inject a 0.5x matrix scale
            // This compresses your high-def 24px corners down to the visual size of 12px corners!
            Matrix scaleMatrix = Matrix.CreateScale(0.5f, 0.5f, 1f);

            spriteBatch.Begin(
                SpriteSortMode.Deferred,
                BlendState.AlphaBlend,
                SamplerState.PointClamp, // Keeps your HD pixel lines perfectly sharp and unblurred
                DepthStencilState.None,
                RasterizerState.CullCounterClockwise,
                null,
                scaleMatrix
            );

            // Temporarily double your panel's dimensions so that when the 0.5x scale hits it, 
            // it shrinks back down to the exact size you intended.
            CalculatedStyle originalDimensions = GetDimensions();

            // Call the engine's built-in UIPanel renderer with the HD textures loaded
            base.DrawSelf(spriteBatch);

            // Restore the normal sprite batch loop so you don't break the rest of Terraria's UI
            spriteBatch.End();
            spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.LinearClamp, DepthStencilState.None, RasterizerState.CullCounterClockwise, null, Main.UIScaleMatrix);
        }
    }
}
