using Microsoft.Xna.Framework;
using System.IO;

namespace ZensLiveWorkshop.Content.Workshop
{
    /// <summary>
    /// One look of the projectile: an image file, how it is cut into animation frames, the direction the art points
    /// and its center of mass. The projectile's own sprite comes from WorkshopValues (<see cref="FromWorkshop"/>);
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

        public ProjectileSprite(string texturePath, SpriteSheetCut cut, float facing, Vector2 centerOfMass)
        {
            TexturePath = texturePath;
            Cut = cut;
            Facing = facing;
            CenterOfMass = centerOfMass;
        }

        /// <summary>The projectile's own sprite, as currently set in the workshop.</summary>
        public static ProjectileSprite FromWorkshop() => new ProjectileSprite(
            WorkshopValues.RuntimeProjectileTexturePath,
            WorkshopValues.ProjectileSpriteCut,
            WorkshopValues.SpriteFacing,
            WorkshopValues.CenterOfMass);

        public ProjectileSprite WithFacing(float facing) => new ProjectileSprite(TexturePath, Cut, facing, CenterOfMass);

        public bool FileExists => !string.IsNullOrEmpty(TexturePath) && File.Exists(TexturePath);

        public string FileName => string.IsNullOrEmpty(TexturePath) ? string.Empty : Path.GetFileNameWithoutExtension(TexturePath);

        /// <summary>The cut when it animates this image (more than one frame, made for this image size), else null.</summary>
        public SpriteSheetCut AnimatedCutFor(int sheetWidth, int sheetHeight) =>
            Cut != null && Cut.IsAnimated && Cut.SheetWidth == sheetWidth && Cut.SheetHeight == sheetHeight ? Cut : null;
    }
}
