using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria.GameContent;

namespace ZensLiveWorkshop.Content.Utilities
{
    /// <summary>
    /// Draws a projectile collision box (<see cref="Workshop.ProjectileHitbox"/>) as a tinted, outlined rectangle. One look
    /// for the motion panel's hitbox editor (SpriteBodyView) and the "Show hitboxes" debug view on projectiles in flight
    /// (PlayerPreviewer in the menu, InterpreterProjectile in a world). See the projectile-hitbox pattern (DRAFT).
    /// </summary>
    internal static class HitboxOverlay
    {
        public static readonly Color OutlineColor = new Color(255, 90, 90);
        public static readonly Color FillColor = OutlineColor * 0.25f;
        /// <summary>Outline thickness in screen pixels, drawn inside the box.</summary>
        public const int OutlineThickness = 2;

        /// <summary>The screen rectangle of a box <paramref name="width"/> x <paramref name="height"/> centred on <paramref name="center"/>.</summary>
        public static Rectangle CenteredOn(Vector2 center, float width, float height) => new Rectangle(
            (int)MathF.Round(center.X - width / 2f), (int)MathF.Round(center.Y - height / 2f),
            (int)MathF.Round(width), (int)MathF.Round(height));

        /// <summary>The box filled with <see cref="FillColor"/> and outlined with <see cref="OutlineColor"/>, in an already begun batch.</summary>
        public static void Draw(SpriteBatch spriteBatch, Rectangle box)
        {
            Texture2D pixel = TextureAssets.MagicPixel.Value;
            spriteBatch.Draw(pixel, box, FillColor);
            spriteBatch.Draw(pixel, new Rectangle(box.X, box.Y, box.Width, OutlineThickness), OutlineColor);
            spriteBatch.Draw(pixel, new Rectangle(box.X, box.Bottom - OutlineThickness, box.Width, OutlineThickness), OutlineColor);
            spriteBatch.Draw(pixel, new Rectangle(box.X, box.Y, OutlineThickness, box.Height), OutlineColor);
            spriteBatch.Draw(pixel, new Rectangle(box.Right - OutlineThickness, box.Y, OutlineThickness, box.Height), OutlineColor);
        }
    }
}
