using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using ZensLiveWorkshop.Content.Behavior.Children;
using ZensLiveWorkshop.Content.Previewer;
using ZensLiveWorkshop.Content.Utilities;
using ZensLiveWorkshop.Content.Workshop;

namespace ZensLiveWorkshop.Content.Projectiles
{
    /// <summary>
    /// A real child projectile as its <see cref="ChildBehavior"/> sees it (<see cref="IChildBody"/>), and the world it draws
    /// on (<see cref="IChildCanvas"/>: world pixels minus Main.screenPosition, Main.EntitySpriteDraw). Owned by its
    /// <see cref="ChildProjectile"/>, one per projectile.
    /// </summary>
    internal sealed class RealChildBody : IChildBody, IChildCanvas
    {
        private readonly Projectile _projectile;
        private readonly int _lifetimeTicks;

        public RealChildBody(Projectile projectile, int lifetimeTicks)
        {
            _projectile = projectile;
            _lifetimeTicks = lifetimeTicks;
        }

        // ---------------------------------------------------------------- IChildBody

        public Vector2 Center => _projectile.Center;

        /// <summary>The generated <c>Duration - Projectile.timeLeft</c> (timeLeft was set to the lifetime on the first AI tick).</summary>
        public int AgeTicks => _lifetimeTicks - _projectile.timeLeft;

        public float Ai(int index) => _projectile.ai[index];

        // ---------------------------------------------------------------- IChildCanvas

        public Texture2D RingSegment => ChildTextures.RingSegment;

        /// <summary>The user's image (none on a dedicated server: no graphics device).</summary>
        public Texture2D TextureOf(ProjectileSprite sprite) => Main.dedServ ? null : PreviewTextureCache.Get(sprite.TexturePath);

        /// <summary>The world draws everything (vanilla culls what is off screen).</summary>
        public bool IsVisible(Vector2 position, float margin) => true;

        public void Draw(Texture2D texture, Vector2 position, Rectangle source, Color color, float rotation, Vector2 origin, Vector2 scale) =>
            Main.EntitySpriteDraw(texture, position - Main.screenPosition, source, color, rotation, origin, scale, SpriteEffects.None, 0);

        public void DrawCentered(Texture2D texture, Vector2 center, Rectangle source, Color color, float scale) =>
            Main.EntitySpriteDraw(texture, center - Main.screenPosition, source, color, 0f, new Vector2(source.Width / 2f, source.Height / 2f), scale, SpriteEffects.None, 0);
    }
}
