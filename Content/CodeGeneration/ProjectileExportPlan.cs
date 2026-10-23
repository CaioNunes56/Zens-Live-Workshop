using Microsoft.Xna.Framework;
using System.Collections.Generic;
using System.IO;
using ZensLiveWorkshop.Content.ActionBlocks.Blocks;
using ZensLiveWorkshop.Content.Workshop;
using ZensLiveWorkshop.Content.Behavior;

namespace ZensLiveWorkshop.Content.CodeGeneration
{
    /// <summary>One sprite of the exported projectile, with everything the generated code needs about it.</summary>
    internal sealed class ExportSprite
    {
        public ProjectileSprite Sprite { get; }

        /// <summary>Added to the projectile's texture path (and file name) for this sprite: "" for the projectile's own.</summary>
        public string TextureSuffix { get; }

        /// <summary>False when the image can't be read: the sizes below are then defaults and nothing is exported.</summary>
        public bool IsReadable { get; }

        public int FrameWidth { get; }

        public int FrameHeight { get; }

        /// <summary>The cut when it animates the image (exported as a vertical strip of its frames), else null.</summary>
        public SpriteSheetCut AnimatedCut { get; }

        public int FrameCount => AnimatedCut?.FrameCount ?? 1;

        /// <summary>Hitbox side (ProjectileHitbox), as the previewer computes it from the drawn frame.</summary>
        public int HitboxSize { get; }

        /// <summary>Shape for the rigid-body physics; null = Simple physics for this sprite (as in the previewer).</summary>
        public SpriteSilhouette Silhouette { get; }

        /// <summary>Center of mass in drawn-frame pixels: the draw origin (SimulatorProjectile.DrawOrigin).</summary>
        public Vector2 DrawOrigin => Sprite.CenterOfMass * new Vector2(FrameWidth, FrameHeight);

        public ExportSprite(ProjectileSprite sprite, string textureSuffix)
        {
            Sprite = sprite;
            TextureSuffix = textureSuffix;
            IsReadable = ProjectileHitbox.TryGetFrameSize(sprite, out int frameWidth, out int frameHeight);
            FrameWidth = frameWidth;
            FrameHeight = frameHeight;
            HitboxSize = IsReadable ? ProjectileHitbox.SizeForFrame(frameWidth, frameHeight) : ProjectileHitbox.DefaultSize;
            Silhouette = IsReadable ? SpriteSilhouette.Get(sprite.TexturePath, sprite.Cut) : null;

            if (IsReadable)
            {
                // Same rule as ProjectileHitbox.TryGetFrameSize: a frame smaller than the image means an animated cut.
                SpriteSheetCut cut = sprite.Cut;
                bool animated = cut != null && cut.IsAnimated && cut.FrameWidth == frameWidth && cut.FrameHeight == frameHeight;
                AnimatedCut = animated ? cut : null;
            }
        }
    }

    /// <summary>
    /// The sprites of the exported projectile: index 0 is its own sprite (WorkshopValues), then one per Transform
    /// Block with a readable sprite, in timeline order. Built the same way for the generated code
    /// (WeaponCompiler.GenerateProjectileCode) and the texture files (WeaponCompiler.SaveGeneratedWeaponCode), so
    /// indices and file names always agree. Building it also sets each TransformBlock.ExportSpriteIndex.
    /// </summary>
    internal sealed class ProjectileExportPlan
    {
        /// <summary>Texture suffix of Transform Block sprites: "{ClassName}_Transform{index}.png", next to the projectile's own texture.</summary>
        public const string TransformTextureSuffix = "_Transform";
        public const string TextureExtension = ".png";

        public IReadOnlyList<ExportSprite> Sprites { get; }

        /// <summary>The projectile's own sprite can be read: drawing and transforms are only generated then.</summary>
        public bool HasReadableOwnSprite => Sprites[0].IsReadable;

        private ProjectileExportPlan(IReadOnlyList<ExportSprite> sprites)
        {
            Sprites = sprites;
        }

        public static ProjectileExportPlan Build()
        {
            List<ExportSprite> sprites = new List<ExportSprite> { new ExportSprite(ProjectileSprite.FromWorkshop(), string.Empty) };
            bool ownSpriteReadable = sprites[0].IsReadable;

            foreach (var block in WorkshopValues.Behavior.Actions(GraphEventType.Spawn))
            {
                if (block is not TransformBlock transform)
                    continue;

                transform.ExportSpriteIndex = TransformBlock.NoExportSprite;
                if (!ownSpriteReadable || transform.Sprite == null)
                    continue;

                int index = sprites.Count;
                ExportSprite exportSprite = new ExportSprite(transform.Sprite, TransformTextureSuffix + index);
                if (!exportSprite.IsReadable)
                    continue;

                sprites.Add(exportSprite);
                transform.ExportSpriteIndex = index;
            }

            return new ProjectileExportPlan(sprites);
        }

        /// <summary>Writes the texture files of the Transform Block sprites next to the projectile's own texture.</summary>
        public void SaveTransformTextures(string targetFolder, string projectileName)
        {
            for (int i = 1; i < Sprites.Count; i++)
            {
                ExportSprite sprite = Sprites[i];
                string destination = Path.Combine(targetFolder, projectileName + sprite.TextureSuffix + TextureExtension);

                if (sprite.AnimatedCut != null)
                {
                    SpriteSheetExporter.WriteVerticalStrip(sprite.Sprite.TexturePath, destination, sprite.AnimatedCut);
                }
                else
                {
                    File.Copy(sprite.Sprite.TexturePath, destination, true);
                }
            }
        }
    }
}
