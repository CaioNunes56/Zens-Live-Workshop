using Microsoft.Xna.Framework;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using ZensLiveWorkshop.Content.ActionBlocks.Blocks;
using ZensLiveWorkshop.Content.Utilities;
using ZensLiveWorkshop.Content.Workshop;
using ZensLiveWorkshop.Content.Behavior;
using ZensLiveWorkshop.Content.Behavior.Children;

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

        /// <summary>The collision box (ProjectileHitbox.ForFrame: custom clamped to the frame, else automatic), as the previewer computes it from the drawn frame.</summary>
        public ProjectileHitbox Hitbox { get; }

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
            Hitbox = IsReadable ? sprite.HitboxForFrame(frameWidth, frameHeight) : ProjectileHitbox.Default;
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

    /// <summary>One sound file the exported projectile plays (Sound Block, file source).</summary>
    internal sealed class ExportSound
    {
        /// <summary>The user's file (input folder).</summary>
        public string SourcePath { get; }

        /// <summary>Added to the projectile's Texture path (and file name), e.g. "_Sound0".</summary>
        public string Suffix { get; }

        /// <summary>The source's extension in lower case; tModLoader picks the reader by it.</summary>
        public string Extension => Path.GetExtension(SourcePath).ToLowerInvariant();

        public ExportSound(string sourcePath, string suffix)
        {
            SourcePath = sourcePath;
            Suffix = suffix;
        }
    }

    /// <summary>
    /// One child projectile class of the export (Plans/EffectBlocks.md): a Wave Block's ring, generated as its own
    /// ModProjectile ("MySwordWave1.cs" + ".png" next to the projectile; CodeGeneration.ChildCodeGenerator).
    /// </summary>
    internal sealed class ExportChild
    {
        public WaveBlock Block { get; }

        /// <summary>The generated class's name, also its .cs and .png files' names.</summary>
        public string ClassName { get; }

        /// <summary>The block's own sprite when its file can be read, else null: the built-in ring's segment is exported.</summary>
        public ExportSprite Sprite { get; }

        public ExportChild(WaveBlock block, string className, ExportSprite sprite)
        {
            Block = block;
            ClassName = className;
            Sprite = sprite;
        }
    }

    /// <summary>
    /// The sprites and sounds of the exported projectile. Sprites: index 0 is its own sprite (WorkshopValues), then one
    /// per Transform Block with a readable sprite, in timeline order. Sounds: one per distinct readable file chosen by a
    /// Sound Block that runs (wired to an event). Built the same way for the generated code
    /// (WeaponCompiler.GenerateProjectileCode) and the asset files (WeaponCompiler.SaveGeneratedWeaponCode), so
    /// indices and file names always agree. Building it also sets each TransformBlock.ExportSpriteIndex and each
    /// SoundBlock.ExportSoundSuffix, and each connected WaveBlock.ExportClassName (<see cref="Children"/>).
    /// </summary>
    internal sealed class ProjectileExportPlan
    {
        /// <summary>Texture suffix of Transform Block sprites: "{ClassName}_Transform{index}.png", next to the projectile's own texture.</summary>
        public const string TransformTextureSuffix = "_Transform";
        public const string TextureExtension = ".png";
        /// <summary>Suffix of Sound Block files: "{ClassName}_Sound{index}.{ext}", next to the projectile's own texture.</summary>
        public const string SoundSuffix = "_Sound";
        /// <summary>A Wave Block's child class: "{ProjectileClassName}Wave{n}", n from 1 in ChildSpawners.InRunOrder.</summary>
        public const string WaveClassInfix = "Wave";

        public IReadOnlyList<ExportSprite> Sprites { get; }

        public IReadOnlyList<ExportSound> Sounds { get; }

        /// <summary>The child projectile classes (connected Wave Blocks, chained ones included), in ChildSpawners.InRunOrder.</summary>
        public IReadOnlyList<ExportChild> Children { get; }

        /// <summary>The projectile's own sprite can be read: drawing and transforms are only generated then.</summary>
        public bool HasReadableOwnSprite => Sprites[0].IsReadable;

        private ProjectileExportPlan(IReadOnlyList<ExportSprite> sprites, IReadOnlyList<ExportSound> sounds, IReadOnlyList<ExportChild> children)
        {
            Sprites = sprites;
            Sounds = sounds;
            Children = children;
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

            return new ProjectileExportPlan(sprites, BuildSounds(WorkshopValues.Behavior), BuildChildren(WorkshopValues.Behavior));
        }

        /// <summary>
        /// One child class per connected Wave Block, numbered in ChildSpawners.InRunOrder (the order other machines find a
        /// child's spawner in); drafts get no class (their statement is never written). Sets each WaveBlock.ExportClassName.
        /// </summary>
        private static List<ExportChild> BuildChildren(BehaviorGraph graph)
        {
            foreach (ActionNode node in graph.Nodes.OfType<ActionNode>())
            {
                if (node.Action is WaveBlock wave)
                    wave.ExportClassName = null;
            }

            List<ExportChild> children = new List<ExportChild>();
            string projectileClass = WeaponCompiler.ProjectileClassName();
            foreach (IChildSpawner spawner in ChildSpawners.InRunOrder(graph))
            {
                if (spawner is not WaveBlock wave)
                    continue;

                string className = projectileClass + WaveClassInfix + (children.Count + 1).ToString(CultureInfo.InvariantCulture);
                ProjectileSprite sprite = wave.ReadableSprite;
                ExportSprite exportSprite = sprite != null ? new ExportSprite(sprite, string.Empty) : null;
                children.Add(new ExportChild(wave, className, exportSprite != null && exportSprite.IsReadable ? exportSprite : null));
                wave.ExportClassName = className;
            }
            return children;
        }

        /// <summary>
        /// Every Sound Block in the graph, chained ones included (not only those linked straight from an event); drafts
        /// never run, so they export nothing. Blocks playing the same file share one exported file.
        /// </summary>
        private static List<ExportSound> BuildSounds(BehaviorGraph graph)
        {
            List<ExportSound> sounds = new List<ExportSound>();

            foreach (ActionNode node in graph.Nodes.OfType<ActionNode>())
            {
                if (node.Action is not SoundBlock soundBlock)
                    continue;

                soundBlock.ExportSoundSuffix = null;
                string file = soundBlock.FileToExport;
                if (graph.RootEvent(node) == null || AudioFileLoader.Load(file) == null)
                    continue;

                ExportSound sound = sounds.FirstOrDefault(candidate => string.Equals(candidate.SourcePath, file, StringComparison.OrdinalIgnoreCase));
                if (sound == null)
                {
                    sound = new ExportSound(file, SoundSuffix + sounds.Count.ToString(CultureInfo.InvariantCulture));
                    sounds.Add(sound);
                }
                soundBlock.ExportSoundSuffix = sound.Suffix;
            }

            return sounds;
        }

        /// <summary>
        /// Copies the sound files next to the projectile's own texture. A file with the same name but another supported
        /// extension (left by an earlier export) is deleted first: tModLoader could no longer tell which one the
        /// extension-less asset path means.
        /// </summary>
        public void SaveSounds(string targetFolder, string projectileName)
        {
            foreach (ExportSound sound in Sounds)
            {
                string baseName = Path.Combine(targetFolder, projectileName + sound.Suffix);
                foreach (string extension in AudioFileLoader.SupportedExtensions)
                {
                    if (extension != sound.Extension)
                        File.Delete(baseName + extension);
                }

                File.Copy(sound.SourcePath, baseName + sound.Extension, true);
            }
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
