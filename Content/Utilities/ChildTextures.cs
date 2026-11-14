using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using Terraria;
using Terraria.ModLoader;

namespace ZensLiveWorkshop.Content.Utilities
{
    /// <summary>
    /// This mod's textures for child projectiles (Plans/EffectBlocks.md): the built-in ring's segment, drawn by the menu
    /// previewer, the in-world ChildProjectile (also its ModProjectile.Texture) and exported as a Wave child's PNG.
    /// </summary>
    internal static class ChildTextures
    {
        /// <summary>The built-in ring's segment: Content/Projectiles/WaveRingSegment.png (8 x 32, white, soft edges across Y).</summary>
        public const string RingSegmentPath = "ZensLiveWorkshop/Content/Projectiles/WaveRingSegment";

        private static Asset<Texture2D> _ringSegment;

        /// <summary>The segment texture (requested once, like ActionBlockLoader's icons); null on a dedicated server.</summary>
        public static Texture2D RingSegment
        {
            get
            {
                if (Main.dedServ)
                    return null;
                _ringSegment ??= ModContent.Request<Texture2D>(RingSegmentPath);
                return _ringSegment.Value;
            }
        }
    }
}
