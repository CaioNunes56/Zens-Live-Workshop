using Microsoft.Xna.Framework.Graphics;
using System;
using System.IO;

namespace ZensLiveWorkshop.Content.Workshop
{
    /// <summary>
    /// The collision box of a projectile sprite: its width and height in frame pixels. Shared by the previewer
    /// (SimulatorProjectile's collision with the box), the in-world interpreter (RealProjectileFacade: Projectile.Resize)
    /// and the generated Projectile.width/height, so impacts happen at the same distance from a wall in all three.
    /// <para>
    /// The box is always centred on the sprite's center of mass. Terraria hitboxes are axis-aligned and never rotate,
    /// while the sprite rotates around the point it is drawn from (the center of mass, placed on Projectile.Center, the
    /// hitbox center); that pivot is the only point of the sprite that stays put when it turns, so it is the only place
    /// the box can be fixed to without drifting around the art. Moving the box therefore means moving the center of mass.
    /// </para>
    /// <para>
    /// A sprite either has a custom box (<see cref="ProjectileSprite.Hitbox"/>, set with the hitbox editor of the motion
    /// panel) or the automatic one (<see cref="Automatic"/>): a square whose side is the frame's smaller dimension, like
    /// the small square hitboxes of vanilla arrows and javelins, which never reaches past the art whichever way the
    /// sprite points. A custom box is clamped to the frame when it is used (<see cref="ForFrame"/>), so a re-cut that
    /// makes the frame smaller can't leave a box bigger than the art. See the projectile-hitbox pattern (DRAFT).
    /// </para>
    /// </summary>
    public readonly struct ProjectileHitbox : IEquatable<ProjectileHitbox>
    {
        /// <summary>Side used when there is no readable user sprite (the size the generated code always used before).</summary>
        public const int DefaultSize = 16;

        /// <summary>A side can't be smaller than this (a 0 px hitbox never collides).</summary>
        public const int MinSide = 1;

        /// <summary>The box of a projectile without a readable sprite.</summary>
        public static readonly ProjectileHitbox Default = new ProjectileHitbox(DefaultSize, DefaultSize);

        /// <summary>Width in frame pixels (Projectile.width), at least <see cref="MinSide"/>.</summary>
        public int Width { get; }

        /// <summary>Height in frame pixels (Projectile.height), at least <see cref="MinSide"/>.</summary>
        public int Height { get; }

        public ProjectileHitbox(int width, int height)
        {
            Width = Math.Max(MinSide, width);
            Height = Math.Max(MinSide, height);
        }

        /// <summary>The automatic box for a drawn frame of this size: a square, side = the smaller dimension.</summary>
        public static ProjectileHitbox Automatic(int frameWidth, int frameHeight)
        {
            int side = Math.Min(frameWidth, frameHeight);
            return new ProjectileHitbox(side, side);
        }

        /// <summary>
        /// The box to use for a drawn frame of this size: <paramref name="custom"/> clamped to the frame, or the
        /// <see cref="Automatic"/> one when there is no custom box. The one rule all three consumers call.
        /// </summary>
        public static ProjectileHitbox ForFrame(ProjectileHitbox? custom, int frameWidth, int frameHeight) =>
            custom?.ClampTo(frameWidth, frameHeight) ?? Automatic(frameWidth, frameHeight);

        /// <summary>This box, no bigger than the frame on either axis.</summary>
        public ProjectileHitbox ClampTo(int frameWidth, int frameHeight) =>
            new ProjectileHitbox(Math.Min(Width, Math.Max(MinSide, frameWidth)), Math.Min(Height, Math.Max(MinSide, frameHeight)));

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

        public bool Equals(ProjectileHitbox other) => Width == other.Width && Height == other.Height;

        public override bool Equals(object obj) => obj is ProjectileHitbox other && Equals(other);

        public override int GetHashCode() => HashCode.Combine(Width, Height);

        public static bool operator ==(ProjectileHitbox left, ProjectileHitbox right) => left.Equals(right);

        public static bool operator !=(ProjectileHitbox left, ProjectileHitbox right) => !left.Equals(right);
    }
}
