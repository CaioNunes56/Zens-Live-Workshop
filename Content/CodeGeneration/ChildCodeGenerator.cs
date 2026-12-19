using System.Globalization;
using System.IO;
using System.Text;
using Microsoft.Xna.Framework;
using Terraria.ModLoader;
using ZensLiveWorkshop.Content.ActionBlocks.Blocks;
using ZensLiveWorkshop.Content.Behavior.Children;
using ZensLiveWorkshop.Content.Utilities;
using ZensLiveWorkshop.Content.Workshop;

namespace ZensLiveWorkshop.Content.CodeGeneration
{
    /// <summary>
    /// Writes the export's child projectile classes (Plans/EffectBlocks.md): one ModProjectile per Wave Block
    /// (<see cref="ExportChild"/>), the generated twin of Behavior.Children.RingWave and WaveRing, written with the same float
    /// operations: the radius over its life, the fade, the swept edge band in Colliding, the knockback side, the built-in
    /// ring's segments or the own sprite. Its per-spawn values come from NewProjectile's ai0..ai2 (WaveBlock's spawn
    /// statement), so every client has them; its fixed settings are constants. Saved next to the projectile with its
    /// texture: the user's sprite (a vertical strip when animated) or the built-in ring's segment.
    /// </summary>
    internal static class ChildCodeGenerator
    {
        private static readonly string[] Usings =
        {
            "System", "Microsoft.Xna.Framework", "Microsoft.Xna.Framework.Graphics", "Terraria", "Terraria.DataStructures",
            "Terraria.GameContent", "Terraria.ModLoader",
        };

        /// <summary>Writes every child class of <paramref name="plan"/> and its texture into <paramref name="targetFolder"/>.</summary>
        public static void SaveAll(ProjectileExportPlan plan, string generatedNamespace, string targetFolder)
        {
            foreach (ExportChild child in plan.Children)
            {
                File.WriteAllText(Path.Combine(targetFolder, child.ClassName + ".cs"), GenerateWave(child, generatedNamespace));
                SaveTexture(child, Path.Combine(targetFolder, child.ClassName + ProjectileExportPlan.TextureExtension));
            }
        }

        private static void SaveTexture(ExportChild child, string destination)
        {
            if (child.Sprite != null)
            {
                if (child.Sprite.AnimatedCut != null)
                    SpriteSheetExporter.WriteVerticalStrip(child.Sprite.Sprite.TexturePath, destination, child.Sprite.AnimatedCut);
                else
                    File.Copy(child.Sprite.Sprite.TexturePath, destination, true);
                return;
            }

            Mod mod = ModContent.GetInstance<ZensLiveWorkshop>();
            if (!ModAssetExporter.WriteTextureAsPng(mod, ChildTextures.RingSegmentPath, destination))
                mod.Logger.Warn($"Couldn't export the built-in ring for {child.ClassName}: {ChildTextures.RingSegmentPath} isn't in the mod file.");
        }

        /// <summary>The Wave Block's ring class.</summary>
        public static string GenerateWave(ExportChild child, string generatedNamespace)
        {
            WaveBlock wave = child.Block;
            bool ownSprite = child.Sprite != null;
            bool animated = ownSprite && child.Sprite.AnimatedCut != null;
            string label = string.IsNullOrEmpty(wave.Label) ? wave.BlockName : $"{wave.BlockName} \"{wave.Label}\"";

            StringBuilder b = new StringBuilder();
            foreach (string used in Usings)
                b.AppendLine($"using {used};");
            b.AppendLine();
            b.AppendLine($"namespace {generatedNamespace}");
            b.AppendLine("{");
            b.AppendLine($"\t// {label} of {WeaponCompiler.ProjectileClassName()}: a ring that grows where it was spawned and fades, hitting each enemy once.");
            b.AppendLine("\t// Spawned with Projectile.NewProjectile(..., ai0: start radius, ai1: end radius, ai2: duration in ticks).");
            b.AppendLine($"\tpublic class {child.ClassName} : ModProjectile");
            b.AppendLine("\t{");
            b.AppendLine($"\t\tprivate const float EdgeWidth = {F(wave.EdgeWidth)}; // px: the band that hits enemies" + (ownSprite ? "" : ", and the ring's line"));
            if (wave.FadeStartPercent < WaveRing.NoFadePercent)
                b.AppendLine($"\t\tprivate const float FadeStart = {F(wave.FadeStartPercent / WaveRing.PercentScale)}; // starts fading at {I(wave.FadeStartPercent)} % of its life");
            b.AppendLine($"\t\tprivate static readonly Color RingColor = {ColorLiteral(WaveRing.ColorOf(wave.Colour))};");
            if (!ownSprite)
            {
                b.AppendLine("\t\t// The built-in ring is drawn as segments around the circle: one per SegmentSpacing px, each its chord + SegmentOverlap long.");
                b.AppendLine($"\t\tprivate const float SegmentSpacing = {F(WaveRing.SegmentSpacing)};");
                b.AppendLine($"\t\tprivate const int MinSegments = {I(WaveRing.MinSegments)};");
                b.AppendLine($"\t\tprivate const int MaxSegments = {I(WaveRing.MaxSegments)};");
                b.AppendLine($"\t\tprivate const float SegmentOverlap = {F(WaveRing.SegmentOverlap)};");
            }
            if (animated)
                b.AppendLine($"\t\tprivate const int FrameTicks = {I(WorkshopValues.ProjectileFrameTicks)};");
            b.AppendLine();
            b.AppendLine("\t\t// From the spawning projectile (NewProjectile's ai0..ai2), so every client gets them:");
            b.AppendLine($"\t\tprivate float StartRadius => Projectile.ai[{I(RingWave.StartRadiusAi)}];");
            b.AppendLine($"\t\tprivate float EndRadius => Projectile.ai[{I(RingWave.EndRadiusAi)}];");
            b.AppendLine($"\t\tprivate int Duration => Math.Max(1, (int)Projectile.ai[{I(RingWave.DurationAi)}]); // ticks");
            b.AppendLine("\t\tprivate int Age => Duration - Projectile.timeLeft;");
            b.AppendLine("\t\tprivate bool started;");
            b.AppendLine();

            if (animated)
            {
                b.AppendLine("\t\tpublic override void SetStaticDefaults()");
                b.AppendLine("\t\t{");
                b.AppendLine($"\t\t\tMain.projFrames[Type] = {I(child.Sprite.FrameCount)};");
                b.AppendLine("\t\t}");
                b.AppendLine();
            }

            b.AppendLine("\t\tpublic override void SetDefaults()");
            b.AppendLine("\t\t{");
            b.AppendLine("\t\t\tProjectile.width = 2; // never used for hits: Colliding decides");
            b.AppendLine("\t\t\tProjectile.height = 2;");
            b.AppendLine("\t\t\tProjectile.aiStyle = -1;");
            b.AppendLine("\t\t\tProjectile.friendly = true;");
            b.AppendLine("\t\t\tProjectile.hostile = false;");
            b.AppendLine("\t\t\tProjectile.penetrate = -1; // never used up");
            b.AppendLine($"\t\t\t{GeneratedCodeConstants.ProjectileUsesLocalNPCImmunity} = true; // each enemy once per wave");
            b.AppendLine($"\t\t\t{GeneratedCodeConstants.ProjectileLocalNPCHitCooldown} = {I(ProjectileStatsSettings.HitEachNPCOnce)};");
            b.AppendLine($"\t\t\t{GeneratedCodeConstants.ProjectileTileCollide} = false; // stays where it was spawned");
            b.AppendLine("\t\t\tProjectile.timeLeft = 2; // set from Duration on the first tick");
            b.AppendLine("\t\t}");
            b.AppendLine();

            b.AppendLine("\t\t// The wave hits with the spawning projectile's damage class.");
            b.AppendLine("\t\tpublic override void OnSpawn(IEntitySource source)");
            b.AppendLine("\t\t{");
            b.AppendLine("\t\t\tif (source is EntitySource_Parent { Entity: Projectile parent })");
            b.AppendLine($"\t\t\t\t{GeneratedCodeConstants.ProjectileDamageType} = parent.DamageType;");
            b.AppendLine("\t\t}");
            b.AppendLine();

            b.AppendLine("\t\tpublic override void AI()");
            b.AppendLine("\t\t{");
            b.AppendLine("\t\t\tif (!started)");
            b.AppendLine("\t\t\t{");
            b.AppendLine("\t\t\t\tstarted = true;");
            b.AppendLine("\t\t\t\tProjectile.timeLeft = Duration;");
            b.AppendLine("\t\t\t}");
            b.AppendLine("\t\t\tProjectile.velocity = Vector2.Zero;");
            if (animated)
            {
                b.AppendLine("\t\t\tif (++Projectile.frameCounter >= FrameTicks)");
                b.AppendLine("\t\t\t{");
                b.AppendLine("\t\t\t\tProjectile.frameCounter = 0;");
                b.AppendLine("\t\t\t\tProjectile.frame = (Projectile.frame + 1) % Main.projFrames[Type];");
                b.AppendLine("\t\t\t}");
            }
            b.AppendLine("\t\t}");
            b.AppendLine();

            b.AppendLine("\t\t// The radius on a tick of its life: from StartRadius on the first tick to EndRadius on the last.");
            b.AppendLine("\t\tprivate float RadiusAt(int age)");
            b.AppendLine("\t\t{");
            b.AppendLine("\t\t\tfloat t = Math.Min(1f, age / (float)Math.Max(1, Duration - 1));");
            if (wave.Growth == WaveGrowth.FastThenSlow)
                b.AppendLine("\t\t\tt = 1f - (1f - t) * (1f - t); // fast, then slow");
            b.AppendLine("\t\t\treturn StartRadius + (EndRadius - StartRadius) * t;");
            b.AppendLine("\t\t}");
            b.AppendLine();

            if (wave.FadeStartPercent < WaveRing.NoFadePercent)
            {
                b.AppendLine("\t\t// Fully visible until FadeStart of its life, then fading out to the end.");
                b.AppendLine("\t\tprivate float Opacity(int age)");
                b.AppendLine("\t\t{");
                b.AppendLine("\t\t\tfloat life = age / (float)Math.Max(1, Duration);");
                b.AppendLine("\t\t\tif (life <= FadeStart)");
                b.AppendLine("\t\t\t\treturn 1f;");
                b.AppendLine("\t\t\treturn Math.Clamp(1f - (life - FadeStart) / (1f - FadeStart), 0f, 1f);");
                b.AppendLine("\t\t}");
            }
            else
            {
                b.AppendLine("\t\tprivate float Opacity(int age) => 1f; // never fades");
            }
            b.AppendLine();

            b.AppendLine("\t\t// Hit when the enemy's hitbox reaches into the band the edge swept since the last tick (EdgeWidth wide):");
            b.AppendLine("\t\t// its nearest point inside the outer circle, its farthest corner outside the inner one.");
            b.AppendLine("\t\tpublic override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox)");
            b.AppendLine("\t\t{");
            b.AppendLine("\t\t\tfloat now = RadiusAt(Age);");
            b.AppendLine("\t\t\tfloat before = RadiusAt(Math.Max(0, Age - 1));");
            b.AppendLine("\t\t\tfloat inner = Math.Max(0f, Math.Min(now, before) - EdgeWidth / 2f);");
            b.AppendLine("\t\t\tfloat outer = Math.Max(now, before) + EdgeWidth / 2f;");
            b.AppendLine("\t\t\tVector2 center = Projectile.Center;");
            b.AppendLine("\t\t\tVector2 nearest = Vector2.Clamp(center, new Vector2(targetHitbox.Left, targetHitbox.Top), new Vector2(targetHitbox.Right, targetHitbox.Bottom));");
            b.AppendLine("\t\t\tif (Vector2.DistanceSquared(nearest, center) > outer * outer)");
            b.AppendLine("\t\t\t\treturn false;");
            b.AppendLine("\t\t\tfloat farX = Math.Max(Math.Abs(targetHitbox.Left - center.X), Math.Abs(targetHitbox.Right - center.X));");
            b.AppendLine("\t\t\tfloat farY = Math.Max(Math.Abs(targetHitbox.Top - center.Y), Math.Abs(targetHitbox.Bottom - center.Y));");
            b.AppendLine("\t\t\treturn farX * farX + farY * farY >= inner * inner;");
            b.AppendLine("\t\t}");
            b.AppendLine();

            b.AppendLine("\t\t// Pushed away from the wave's centre.");
            b.AppendLine("\t\tpublic override void ModifyHitNPC(NPC target, ref NPC.HitModifiers modifiers)");
            b.AppendLine("\t\t{");
            b.AppendLine("\t\t\tmodifiers.HitDirectionOverride = target.Hitbox.Center.X < Projectile.Center.X ? -1 : 1;");
            b.AppendLine("\t\t}");
            b.AppendLine();

            if (!wave.DealsDamage)
            {
                b.AppendLine("\t\t// \"Deals damage\" is off: a visual only.");
                b.AppendLine("\t\tpublic override bool? CanDamage() => false;");
                b.AppendLine();
            }

            b.AppendLine("\t\t// A wave doesn't break grass, vines or pots.");
            b.AppendLine("\t\tpublic override bool? CanCutTiles() => false;");
            b.AppendLine();

            AppendPreDraw(b, ownSprite);
            b.AppendLine("\t}");
            b.AppendLine("}");
            return b.ToString();
        }

        private static void AppendPreDraw(StringBuilder b, bool ownSprite)
        {
            b.AppendLine("\t\tpublic override bool PreDraw(ref Color lightColor)");
            b.AppendLine("\t\t{");
            b.AppendLine("\t\t\tfloat radius = RadiusAt(Age);");
            b.AppendLine("\t\t\tif (radius <= 0f)");
            b.AppendLine("\t\t\t\treturn false;");
            b.AppendLine();
            b.AppendLine("\t\t\tTexture2D texture = TextureAssets.Projectile[Type].Value;");
            b.AppendLine("\t\t\tColor color = RingColor * Opacity(Age);");
            if (ownSprite)
            {
                b.AppendLine("\t\t\t// The sprite's current frame, unrotated, as wide as the ring.");
                b.AppendLine("\t\t\tRectangle frame = texture.Frame(1, Main.projFrames[Type], 0, Projectile.frame);");
                b.AppendLine("\t\t\tMain.EntitySpriteDraw(texture, Projectile.Center - Main.screenPosition, frame, color, 0f,");
                b.AppendLine("\t\t\t\tnew Vector2(frame.Width / 2f, frame.Height / 2f), 2f * radius / frame.Width, SpriteEffects.None, 0);");
            }
            else
            {
                b.AppendLine("\t\t\t// Segments around the circle, each its chord long and EdgeWidth thick (the texture's X runs along the ring).");
                b.AppendLine("\t\t\tint segments = Math.Clamp((int)MathF.Ceiling(MathHelper.TwoPi * radius / SegmentSpacing), MinSegments, MaxSegments);");
                b.AppendLine("\t\t\tfloat length = 2f * radius * MathF.Sin(MathHelper.Pi / segments) + SegmentOverlap;");
                b.AppendLine("\t\t\tVector2 origin = new Vector2(texture.Width / 2f, texture.Height / 2f);");
                b.AppendLine("\t\t\tVector2 scale = new Vector2(length / texture.Width, EdgeWidth / texture.Height);");
                b.AppendLine("\t\t\tRectangle source = new Rectangle(0, 0, texture.Width, texture.Height);");
                b.AppendLine("\t\t\tfor (int i = 0; i < segments; i++)");
                b.AppendLine("\t\t\t{");
                b.AppendLine("\t\t\t\tfloat angle = MathHelper.TwoPi * i / segments;");
                b.AppendLine("\t\t\t\tVector2 position = Projectile.Center + new Vector2(MathF.Cos(angle), MathF.Sin(angle)) * radius;");
                b.AppendLine("\t\t\t\tMain.EntitySpriteDraw(texture, position - Main.screenPosition, source, color, angle + MathHelper.PiOver2, origin, scale, SpriteEffects.None, 0);");
                b.AppendLine("\t\t\t}");
            }
            b.AppendLine("\t\t\treturn false;");
            b.AppendLine("\t\t}");
        }

        private static string F(float value) => GeneratedCodeFormat.Float(value);

        private static string I(int value) => value.ToString(CultureInfo.InvariantCulture);

        private static string ColorLiteral(Color color) => $"new Color({I(color.R)}, {I(color.G)}, {I(color.B)})";
    }
}
