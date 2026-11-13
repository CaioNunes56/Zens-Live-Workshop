using Microsoft.Xna.Framework;
using System.IO;

namespace ZensLiveWorkshop.Content.Workshop
{
    /// <summary>
    /// One look of the projectile: an image file, how it is cut into animation frames, the direction the art points,
    /// its center of mass and its optional custom hitbox. The projectile's own sprite comes from WorkshopValues (<see cref="FromWorkshop"/>);
    /// each Transform Block holds one of these for the sprite it switches to.
    /// Immutable, so blocks can share instances between clones and previewer projectiles.
    /// </summary>
    public sealed class ProjectileSprite
    {
        /// <summary>Center of mass used for transform sprites: the middle of the frame.</summary>
        public static readonly Vector2 FrameCenter = new Vector2(0.5f, 0.5f);

        /// <summary>Image file on disk (a PNG in the workshop input folder).</summary>
        public string TexturePath { get; }

        /// <summary>How the image is cut into frames; null = one frame covering the whole image.</summary>
        public SpriteSheetCut Cut { get; }

        /// <summary>Direction the art points in the frame (radians, 0 = right, Y down), like WorkshopValues.SpriteFacing.</summary>
        public float Facing { get; }

        /// <summary>Center of mass as a fraction of the frame size (0..1, Y down), like WorkshopValues.CenterOfMass.</summary>
        public Vector2 CenterOfMass { get; }

        /// <summary>
        /// The user's collision box in frame pixels, centred on <see cref="CenterOfMass"/>; null = the automatic box
        /// (<see cref="ProjectileHitbox.Automatic"/>). Resolve it with <see cref="HitboxForFrame"/>, never read it raw.
        /// </summary>
        public ProjectileHitbox? Hitbox { get; }

        public ProjectileSprite(string texturePath, SpriteSheetCut cut, float facing, Vector2 centerOfMass, ProjectileHitbox? hitbox = null)
        {
            TexturePath = texturePath;
            Cut = cut;
            Facing = facing;
            CenterOfMass = centerOfMass;
            Hitbox = hitbox;
        }

        /// <summary>The projectile's own sprite, as currently set in the workshop.</summary>
        public static ProjectileSprite FromWorkshop() => new ProjectileSprite(
            WorkshopValues.RuntimeProjectileTexturePath,
            WorkshopValues.ProjectileSpriteCut,
            WorkshopValues.SpriteFacing,
            WorkshopValues.CenterOfMass,
            WorkshopValues.CustomHitbox);

        public ProjectileSprite WithFacing(float facing) => new ProjectileSprite(TexturePath, Cut, facing, CenterOfMass, Hitbox);

        public ProjectileSprite WithCenterOfMass(Vector2 centerOfMass) => new ProjectileSprite(TexturePath, Cut, Facing, centerOfMass, Hitbox);

        public ProjectileSprite WithHitbox(ProjectileHitbox? hitbox) => new ProjectileSprite(TexturePath, Cut, Facing, CenterOfMass, hitbox);

        /// <summary>
        /// The collision box for a drawn frame of this size (<see cref="ProjectileHitbox.ForFrame"/>): the custom box
        /// clamped to the frame, else the automatic square. The previewer, the interpreter and the generator all use this.
        /// </summary>
        public ProjectileHitbox HitboxForFrame(int frameWidth, int frameHeight) => ProjectileHitbox.ForFrame(Hitbox, frameWidth, frameHeight);

        public bool FileExists => !string.IsNullOrEmpty(TexturePath) && File.Exists(TexturePath);

        public string FileName => string.IsNullOrEmpty(TexturePath) ? string.Empty : Path.GetFileNameWithoutExtension(TexturePath);

        /// <summary>The cut when it animates this image (more than one frame, made for this image size), else null.</summary>
        public SpriteSheetCut AnimatedCutFor(int sheetWidth, int sheetHeight) =>
            Cut != null && Cut.IsAnimated && Cut.SheetWidth == sheetWidth && Cut.SheetHeight == sheetHeight ? Cut : null;
    }
}
