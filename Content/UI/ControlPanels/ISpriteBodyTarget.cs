using Microsoft.Xna.Framework;
using ZensLiveWorkshop.Content.Workshop;

namespace ZensLiveWorkshop.Content.UI.ControlPanels
{
    /// <summary>
    /// The sprite a <see cref="SpriteBodyView"/> / <see cref="SpriteBodyEditor"/> shows and edits: its image and cut
    /// (read-only here: chosen in the sprite list and cutter), and the three things the editor changes, the facing,
    /// the center of mass and the custom hitbox. Two targets: the projectile's own sprite (<see cref="WorkshopSpriteBody"/>,
    /// WorkshopValues) and a Transform Block's sprite (ActionBlocks/Blocks/TransformBlock, its ProjectileSprite).
    /// </summary>
    internal interface ISpriteBodyTarget
    {
        /// <summary>The image file; null or missing = nothing to show.</summary>
        string TexturePath { get; }

        /// <summary>How the image is cut into frames; null = one frame covering the whole image.</summary>
        SpriteSheetCut Cut { get; }

        /// <summary>Direction the art points in the frame (radians, 0 = right, Y down).</summary>
        float Facing { get; set; }

        /// <summary>Center of mass as a fraction of the frame size (0..1, Y down); the hitbox is centred on it.</summary>
        Vector2 CenterOfMass { get; set; }

        /// <summary>The user's collision box in frame pixels; null = the automatic box (ProjectileHitbox.ForFrame).</summary>
        ProjectileHitbox? CustomHitbox { get; set; }
    }

    /// <summary>The projectile's own sprite: straight reads and writes of <see cref="WorkshopValues"/>.</summary>
    internal sealed class WorkshopSpriteBody : ISpriteBodyTarget
    {
        public static readonly WorkshopSpriteBody Instance = new WorkshopSpriteBody();

        private WorkshopSpriteBody()
        {
        }

        public string TexturePath => WorkshopValues.RuntimeProjectileTexturePath;

        public SpriteSheetCut Cut => WorkshopValues.ProjectileSpriteCut;

        public float Facing
        {
            get => WorkshopValues.SpriteFacing;
            set => WorkshopValues.SpriteFacing = value;
        }

        public Vector2 CenterOfMass
        {
            get => WorkshopValues.CenterOfMass;
            set => WorkshopValues.CenterOfMass = value;
        }

        public ProjectileHitbox? CustomHitbox
        {
            get => WorkshopValues.CustomHitbox;
            set => WorkshopValues.CustomHitbox = value;
        }
    }
}
