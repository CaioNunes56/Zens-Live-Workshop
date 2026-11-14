using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ZensLiveWorkshop.Content.Workshop;

namespace ZensLiveWorkshop.Content.Behavior.Children
{
    /// <summary>
    /// Where a child draws itself, in the body's space (<see cref="IChildBody.Center"/>'s): the menu previewer
    /// (zoom, spawn-relative, its box) or a world (minus Main.screenPosition, Main.EntitySpriteDraw). The host also gives the
    /// textures, so the behaviour never touches the previewer's cache or the mod's assets itself.
    /// </summary>
    public interface IChildCanvas
    {
        /// <summary>The built-in ring's segment texture (Content/Projectiles/WaveRingSegment.png), or null.</summary>
        Texture2D RingSegment { get; }

        /// <summary>The image of a user's sprite, or null when it can't be read.</summary>
        Texture2D TextureOf(ProjectileSprite sprite);

        /// <summary>Whether something drawn at <paramref name="position"/> within <paramref name="margin"/> px can be seen (the menu culls to its box).</summary>
        bool IsVisible(Vector2 position, float margin);

        /// <summary>One sprite, rotated and stretched (the ring's segments).</summary>
        void Draw(Texture2D texture, Vector2 position, Rectangle source, Color color, float rotation, Vector2 origin, Vector2 scale);

        /// <summary>One unrotated frame centred on <paramref name="center"/> (an own-sprite wave); the menu crops it to its box.</summary>
        void DrawCentered(Texture2D texture, Vector2 center, Rectangle source, Color color, float scale);
    }
}
