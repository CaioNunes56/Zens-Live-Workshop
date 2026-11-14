using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.GameContent;

namespace ZensLiveWorkshop.Content.Utilities
{
    /// <summary>
    /// Draws a projectile's splash area (IBehaviorProjectile.SplashRadius) as a translucent disc with an outline: the "Show
    /// damage area" view, separate from <see cref="HitboxOverlay"/>'s "Show hitboxes", in the menu previewer
    /// (PlayerPreviewer) and in a world (InterpreterProjectile.PreDraw). The disc is one white circle texture made once on
    /// first use (FNA <c>new Texture2D(GraphicsDevice, w, h)</c> + <c>SetData</c>, on the draw thread), scaled to the
    /// radius and tinted; the outline is a polygon of MagicPixel strips (rotated, stretched), so it stays
    /// <see cref="OutlineThickness"/> thick at any size. See the projectile-hitbox pattern.
    /// </summary>
    internal static class DamageAreaOverlay
    {
        public static readonly Color OutlineColor = new Color(255, 170, 40);
        public static readonly Color FillColor = OutlineColor * 0.18f;
        /// <summary>Outline thickness in screen pixels.</summary>
        public const float OutlineThickness = 2f;
        /// <summary>The outline is a regular polygon with this many sides (smooth up to the 400 px radius).</summary>
        private const int OutlineSegments = 64;
        /// <summary>The disc texture's radius in pixels (scaled to the area when drawn).</summary>
        private const int DiscTextureRadius = 128;

        private static Texture2D _disc;

        /// <summary>A flash's colour at full strength (a splash just struck): brighter than <see cref="FillColor"/>.</summary>
        public static readonly Color FlashColor = new Color(255, 210, 120) * 0.55f;

        /// <summary>
        /// A splash flash (DamageAreaFlashes): the disc in <see cref="FlashColor"/> times <paramref name="strength"/> (1 = just
        /// struck, fading to 0), no outline.
        /// </summary>
        public static void DrawFlash(SpriteBatch spriteBatch, Vector2 screenCenter, float screenRadius, float strength)
        {
            if (screenRadius <= 0f || strength <= 0f)
                return;

            spriteBatch.Draw(Disc(), screenCenter, null, FlashColor * strength, 0f, new Vector2(DiscTextureRadius, DiscTextureRadius),
                screenRadius / DiscTextureRadius, SpriteEffects.None, 0f);
        }

        /// <summary>The area around <paramref name="screenCenter"/>, <paramref name="screenRadius"/> screen pixels wide, in an already begun batch.</summary>
        public static void Draw(SpriteBatch spriteBatch, Vector2 screenCenter, float screenRadius)
        {
            if (screenRadius <= 0f)
                return;

            Texture2D disc = Disc();
            float scale = screenRadius / DiscTextureRadius;
            spriteBatch.Draw(disc, screenCenter, null, FillColor, 0f, new Vector2(DiscTextureRadius, DiscTextureRadius), scale, SpriteEffects.None, 0f);
            DrawOutline(spriteBatch, screenCenter, screenRadius);
        }

        /// <summary>
        /// A Wave Block ring's band that can hit this tick (Behavior.Children.WaveRing.Band): its outer and inner outlines,
        /// in screen pixels. No fill: the ring's own drawing is the fill.
        /// </summary>
        public static void DrawBand(SpriteBatch spriteBatch, Vector2 screenCenter, float innerScreenRadius, float outerScreenRadius)
        {
            if (outerScreenRadius <= 0f)
                return;

            DrawOutline(spriteBatch, screenCenter, outerScreenRadius);
            if (innerScreenRadius > 0f)
                DrawOutline(spriteBatch, screenCenter, innerScreenRadius);
        }

        /// <summary>The circle's outline: a polygon of MagicPixel strips, <see cref="OutlineThickness"/> thick at any size.</summary>
        private static void DrawOutline(SpriteBatch spriteBatch, Vector2 screenCenter, float screenRadius)
        {
            Texture2D pixel = TextureAssets.MagicPixel.Value;
            Vector2 previous = screenCenter + new Vector2(screenRadius, 0f);
            for (int i = 1; i <= OutlineSegments; i++)
            {
                float angle = MathHelper.TwoPi * i / OutlineSegments;
                Vector2 next = screenCenter + new Vector2(MathF.Cos(angle), MathF.Sin(angle)) * screenRadius;
                Vector2 edge = next - previous;
                // A 1 x 1 source of MagicPixel stretched along the edge, centred on its line.
                spriteBatch.Draw(pixel, previous, new Rectangle(0, 0, 1, 1), OutlineColor, MathF.Atan2(edge.Y, edge.X),
                    new Vector2(0f, 0.5f), new Vector2(edge.Length() + 1f, OutlineThickness), SpriteEffects.None, 0f);
                previous = next;
            }
        }

        /// <summary>A white disc (alpha-smoothed edge), made once; null-safe on a server is not needed: callers only draw.</summary>
        private static Texture2D Disc()
        {
            if (_disc != null && !_disc.IsDisposed)
                return _disc;

            int size = DiscTextureRadius * 2;
            Color[] pixels = new Color[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float distance = MathF.Sqrt((x + 0.5f - DiscTextureRadius) * (x + 0.5f - DiscTextureRadius) + (y + 0.5f - DiscTextureRadius) * (y + 0.5f - DiscTextureRadius));
                    float alpha = Math.Clamp(DiscTextureRadius - distance, 0f, 1f);
                    pixels[y * size + x] = Color.White * alpha;
                }
            }
            _disc = new Texture2D(Main.instance.GraphicsDevice, size, size);
            _disc.SetData(pixels);
            return _disc;
        }
    }
}
