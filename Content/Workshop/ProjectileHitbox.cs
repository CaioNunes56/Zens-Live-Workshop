using Microsoft.Xna.Framework.Graphics;
using System;
using System.IO;

namespace ZensLiveWorkshop.Content.Workshop
{
    /// <summary>
    /// Size of the projectile hitbox, shared by the previewer (SimulatorProjectile collision) and the generated
    /// Projectile.width/height, so impacts happen at the same distance from a wall in both.
    /// <para>
    /// Terraria hitboxes are axis-aligned and never rotate, while the sprite does. A box the size of the frame would
    /// only fit one orientation, and a long sprite flying "the other way" would hit walls far from its art. So the
    /// hitbox is a square whose side is the frame's smaller dimension: it never reaches past the art whichever way
    /// the sprite points, like the small square hitboxes of vanilla arrows and javelins.
    /// </para>
    /// </summary>
    public static class ProjectileHitbox
    {
        /// <summary>Used when there is no readable user sprite (the size the generated code always used before).</summary>
        public const int DefaultSize = 16;

        /// <summary>Hitbox side for a drawn frame of this size.</summary>
        public static int SizeForFrame(int frameWidth, int frameHeight) => Math.Max(1, Math.Min(frameWidth, frameHeight));

        /// <summary>
        /// Size of one drawn frame of <paramref name="sprite"/> as it will be exported: the cut's frame size for an
        /// animated sprite (exported as a vertical strip of such frames), else the whole image (exported unchanged).
        /// Same frame the previewer draws (SimulatorProjectile.SourceRectangle). False when the image can't be read.
        /// </summary>
        public static bool TryGetFrameSize(ProjectileSprite sprite, out int frameWidth, out int frameHeight)
        {
            frameWidth = 0;
            frameHeight = 0;
            if (sprite == null || !sprite.FileExists)
                return false;

            try
            {
                // Raw RGBA without creating a GPU texture (texture-file-io pattern, DRAFT); only the size is used.
                int width, height;
                using (FileStream source = File.OpenRead(sprite.TexturePath))
                {
                    Texture2D.TextureDataFromStreamEXT(source, out width, out height, out _);
                }

                SpriteSheetCut animatedCut = sprite.AnimatedCutFor(width, height);
                frameWidth = animatedCut != null ? animatedCut.FrameWidth : width;
                frameHeight = animatedCut != null ? animatedCut.FrameHeight : height;
                return frameWidth > 0 && frameHeight > 0;
            }
            catch (Exception)
            {
                return false;
            }
        }
    }
}
