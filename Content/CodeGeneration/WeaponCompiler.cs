using Microsoft.Build.Tasks;
using Newtonsoft.Json.Bson;
using Steamworks;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Terraria;
using Terraria.ModLoader;
using Terraria.ModLoader.Default;
using ZensLiveWorkshop.Content.ActionBlocks;
using ZensLiveWorkshop.Content.Items;
using ZensLiveWorkshop.Content.Workshop;
using ZensLiveWorkshop.Content.Workshop.Definitions;
using ZensLiveWorkshop.Content.Behavior;
using ZensLiveWorkshop.Content.Behavior.Targets;
using ZensLiveWorkshop.Content.Workshop.ControlPanelSettings;

namespace ZensLiveWorkshop.Content.CodeGeneration
{
    /// <summary>
    /// Class responsible for turning the workshop values into a readbable c# file for a given object
    /// </summary>
    internal static class WeaponCompiler
    {
        public const string ElapsedTimeVariable = "elapsedTicks";
        public const int TicksPerSecond = TickRule.TicksPerSecond;

        /// <summary>
        /// A lifetime in seconds as the generated Projectile.timeLeft: the number of AI ticks the projectile lives (the
        /// previewer kills its projectile after the same number of ticks).
        /// </summary>
        public static int LifetimeTicks(float lifetimeSeconds) => TickRule.RoundedTicks(lifetimeSeconds);

        public const string ProjectileVelocityVariable = "Projectile.velocity";

        /// <summary>Usings every generated projectile starts with.</summary>
        private static readonly string[] FixedUsings = { "System", "Microsoft.Xna.Framework", "Terraria", "Terraria.ModLoader" };

        /// <summary>Name of the generated ModItem class (and of its .cs and .png files): the weapon's Name as a C# class name.</summary>
        public static string ItemClassName(WeaponStateSettings weapon) => GeneratedIdentifiers.ToClassName(weapon.Name, WeaponStateSettings.DefaultName);

        /// <summary>The projectile's class name when the sprite's file name has no letter or digit at all.</summary>
        public const string DefaultProjectileClassName = "WorkshopProjectile";
        /// <summary>Added to the projectile's class name when it would be the same as the item's (both live in one namespace).</summary>
        public const string ProjectileNameClashSuffix = "Projectile";

        /// <summary>
        /// Name of the generated ModProjectile class, and of its .cs and main .png files: the sprite's file name made a
        /// valid C# class name (GeneratedIdentifiers.ToClassName: "my sword.png" -> "MySword", "2sword.png" -> a prefixed
        /// name), so the generated code always compiles. The texture is saved under this name too, because tModLoader's
        /// default ModProjectile.Texture is the namespace path + the class name. When it equals the item's class name
        /// (a sprite named like the weapon) it gets <see cref="ProjectileNameClashSuffix"/>, or the two classes would clash.
        /// </summary>
        public static string ProjectileClassName()
        {
            string name = GeneratedIdentifiers.ToClassName(WorkshopValues.RuntimeProjectileName, DefaultProjectileClassName);
            return name == ItemClassName(WorkshopValues.CurrentWeapon) ? name + ProjectileNameClashSuffix : name;
        }

        /// <summary>
        /// The folder Export writes this weapon into: a folder named after the item's class inside the chosen output folder
        /// ("MyMod/Content/Items/SwordOfDoom"), so a weapon's files (code, sprites, sounds, child projectiles) stay
        /// together. When the chosen folder already is that folder it isn't nested again. Temporary until the melee weapon
        /// and the projectile are created separately (the user, 2026-11-14).
        /// </summary>
        public static string ExportFolder()
        {
            string chosen = WorkshopValues.OutputPath;
            if (string.IsNullOrEmpty(chosen))
                return chosen;

            string weaponFolderName = ItemClassName(WorkshopValues.CurrentWeapon);
            string chosenName = Path.GetFileName(Path.TrimEndingDirectorySeparator(chosen));
            return chosenName == weaponFolderName ? chosen : Path.Combine(chosen, weaponFolderName);
        }

        /// <summary>
        /// The namespace every generated file uses: the export folder's path inside ModSources
        /// ("MyMod.Content.Items.SwordOfDoom", <see cref="ExportFolder"/>, GeneratedIdentifiers.NamespaceForFolder), so
        /// tModLoader's default Texture (namespace path + class name) finds the PNGs next to the .cs files.
        /// </summary>
        public static string GeneratedNamespace()
        {
            string generatedNamespace = GeneratedIdentifiers.NamespaceForFolder(ExportFolder(), out string warning);
            if (warning != null)
                ModContent.GetInstance<ZensLiveWorkshop>().Logger.Warn(warning);
            return generatedNamespace;
        }

        /// <summary>
        /// Exports the whole weapon into <see cref="ExportFolder"/>: the projectile (code and textures), its child
        /// projectiles (one class per Wave Block, ChildCodeGenerator) and the item that shoots it. All use
        /// <see cref="GeneratedNamespace"/>, so the ProjectileType references resolve.
        /// </summary>
        public static void ExportWeapon()
        {
            string generatedNamespace = GeneratedNamespace();
            SaveGeneratedWeaponCode(ProjectileClassName(), GenerateProjectileCode(generatedNamespace));
            ChildCodeGenerator.SaveAll(ProjectileExportPlan.Build(), generatedNamespace, ExportFolder());
            SaveGeneratedItemCode(WorkshopValues.CurrentWeapon, generatedNamespace);
        }

        /// <summary>
        /// Writes the generated ModItem as "&lt;class&gt;.cs" and its sprite as "&lt;class&gt;.png" next to it (tModLoader's
        /// default ModItem.Texture is the class's namespace path + name). For now the sprite is always the previewer's
        /// sword, RuntimeItem.png: creating the sword itself isn't part of the workshop yet.
        /// </summary>
        public static void SaveGeneratedItemCode(WeaponStateSettings weapon, string generatedNamespace)
        {
            string targetFolder = ExportFolder();
            Directory.CreateDirectory(targetFolder);

            string className = ItemClassName(weapon);
            File.WriteAllText(Path.Combine(targetFolder, className + ".cs"), GenerateWeaponCode(weapon, generatedNamespace));

            string texturePath = Path.Combine(targetFolder, className + ".png");
            RuntimeItem sword = ModContent.GetInstance<RuntimeItem>();
            if (!ModAssetExporter.WriteTextureAsPng(sword.Mod, sword.Texture, texturePath))
            {
                ModContent.GetInstance<ZensLiveWorkshop>().Logger.Warn($"Couldn't export the item sprite: {nameof(RuntimeItem)}'s texture isn't in the mod file.");
            }
        }

        public static string GenerateWeaponCode(WeaponStateSettings weapon, string computedNameSpace)
        {
            string className = ItemClassName(weapon);
            StringBuilder codeBuilder = new StringBuilder();
            codeBuilder.Append(GenerateLibraryReferences());

            codeBuilder.Append($"namespace {computedNameSpace}\n{{\n");

            // The in-world weapon shows the typed name (Item.SetNameOverride); a real mod's item takes its name from the
            // mod's localization file, which tModLoader fills on build with a default made from the class name.
            codeBuilder.Append($"\t// In-game name in the workshop: \"{weapon.Name}\". Set it as Items.{className}.DisplayName in your mod's Localization .hjson file.\n");
            codeBuilder.Append($"\tpublic class {className} : ModItem\n\t{{\n");
            codeBuilder.Append($"\t\tpublic override void SetDefaults()\n\t\t{{\n");
            // Every stat from the same source as the in-world weapon (WorkshopProject.Current.Weapon = RuntimeItem's
            // ApplyWorkshopStats), so the exported item behaves like the one tested in the arena.
            ItemDefinition stats = WorkshopProject.Current.Weapon;
            codeBuilder.Append($"\t\t\t{GeneratedCodeConstants.ModItemDamage} = {stats.Damage};\n");
            // The same use time as the previewer and the in-world weapon (the Stats panel's Use time), a whole number of ticks.
            int useTicks = stats.UseTicks;
            codeBuilder.Append($"\t\t\t{GeneratedCodeConstants.ModItemKnockback} = {GeneratedCodeFormat.Float(stats.Knockback)};\n");
            codeBuilder.Append($"\t\t\t{GeneratedCodeConstants.ModItemUseTime} = {useTicks};\n");
            codeBuilder.Append($"\t\t\t{GeneratedCodeConstants.ModItemCrit} = {stats.CritChance};\n");
            codeBuilder.Append($"\t\t\t{GeneratedCodeConstants.ModItemDamageType} = DamageClass.{weapon.Class};\n");
            codeBuilder.Append($"\t\t\t{GeneratedCodeConstants.ModItemUseStyle} = ItemUseStyleID.Swing;\n");
            codeBuilder.Append($"\t\t\t{GeneratedCodeConstants.ModItemUseAnimation} = {useTicks};\n");
            // Item.SetDefaults starts every item with autoReuse / noMelee false and scale 1: only differences are written.
            if (stats.AutoReuse)
                codeBuilder.Append($"\t\t\t{GeneratedCodeConstants.ModItemAutoReuse} = true;\n");
            if (stats.NoMelee)
                codeBuilder.Append($"\t\t\t{GeneratedCodeConstants.ModItemNoMelee} = true;\n");
            if (stats.Scale != WeaponStateSettings.DefaultScale)
                codeBuilder.Append($"\t\t\t{GeneratedCodeConstants.ModItemScale} = {GeneratedCodeFormat.Float(stats.Scale)};\n");
            codeBuilder.Append($"\t\t\t{GeneratedCodeConstants.ModItemWidth} = 40;\n");
            codeBuilder.Append($"\t\t\t{GeneratedCodeConstants.ModItemHeight} = 40;\n");
            CoinPrice price = stats.SellPrice;
            codeBuilder.Append($"\t\t\t{GeneratedCodeConstants.ModItemValue} = {GeneratedCodeConstants.ItemSellPriceMethod}({price.Platinum}, {price.Gold}, {price.Silver}, {price.Copper});\n");
            codeBuilder.Append($"\t\t\t{GeneratedCodeConstants.ModItemRarity} = {GeneratedCodeConstants.ItemRarityIdClass}.{weapon.Rarity};\n");
            codeBuilder.Append($"\t\t\t{GeneratedCodeConstants.ModItemUseSound} = SoundID.Item1;\n");
            codeBuilder.Append($"\t\t\t{GeneratedCodeConstants.ModItemUseShoot} = ModContent.ProjectileType<{ProjectileClassName()}>();\n");
            // Same launch speed as the previewer: PlayerPreviewer.DrawProjectile launches at PreviewerShootingAngle (a unit
            // vector, set from the angle slider by PreviewerControlPanel.Update) * SpeedMultiplier, in pixels per tick.
            // Only the speed is exported: the previewer's shooting angle is a preview-only aim; in-game Terraria aims the
            // shot. Melee items also scale it by the player's melee speed (Player.ItemCheck_Shoot).
            codeBuilder.Append($"\t\t\t{GeneratedCodeConstants.ModItemShootSpeed} = {GeneratedCodeFormat.Float(WorkshopValues.SpeedMultiplier)};\n");
            codeBuilder.Append($"\t\t}}\n"); // end SetDefaults
            codeBuilder.Append($"\t}}\n"); // end class
            codeBuilder.Append($"}}\n"); // end namespace

            return codeBuilder.ToString();
        }

        /// <summary>
        /// Generates the c# code for a projectile type item
        /// </summary>
        /// <returns></returns>
        /// <param name="generatedNamespace">The namespace of the generated files (<see cref="GeneratedNamespace"/>).</param>
        public static string GenerateProjectileCode(string generatedNamespace)
        {
            // Every parameter value of this file goes through GeneratedParameterValue, which asks this session for the
            // automation lanes' helpers (Plans/AutomationTracks.md); without lanes nothing extra is written.
            using (GeneratedAutomation.Begin())
            {
                return GenerateProjectileCodeInSession(generatedNamespace);
            }
        }

        private static string GenerateProjectileCodeInSession(string generatedNamespace)
        {
            StringBuilder codeBuilder = new StringBuilder();
            BehaviorCodeGenerator behavior = new BehaviorCodeGenerator(WorkshopValues.Behavior);

            // 1. Library References Assembly Header
            foreach (string fixedUsing in FixedUsings)
            {
                codeBuilder.AppendLine($"using {fixedUsing};");
            }
            foreach (string extraUsing in GeneratedUsings(behavior))
            {
                codeBuilder.AppendLine($"using {extraUsing};");
            }
            codeBuilder.AppendLine();

            // Sprites (own + Transform Blocks), physics, rotation, hitbox and drawing that mirror the previewer, read from
            // the workshop state once. Building the plan also gives each TransformBlock its sprite index for ToString.
            ProjectileExportPlan plan = ProjectileExportPlan.Build();
            ProjectileMotionCodeGenerator motion = new ProjectileMotionCodeGenerator(plan, behavior.GravityOnField);
            MotionPipelineCodeGenerator pipeline = new MotionPipelineCodeGenerator(WorkshopValues.Behavior, behavior, motion);

            // 2. Namespace Container Scope Entry
            codeBuilder.AppendLine($"namespace {generatedNamespace}");
            codeBuilder.AppendLine("{");

            // 3. ModProjectile Class Declaration Boundary
            codeBuilder.AppendLine($"\tpublic class {ProjectileClassName()} : ModProjectile");
            codeBuilder.AppendLine("\t{");
            codeBuilder.AppendLine($"\t\tprivate int LifeTime;");
            behavior.AppendFields(codeBuilder);
            // The splash area (Stats > Projectile > Splash radius): the projectile's own radius, read by SplashAround on
            // every hit (a value it owns, so a later block or track can change it in flight). Only with a radius, or when a
            // connected block calls the splash (Splash Burst: its RequiredHelpers include SplashAround).
            ProjectileDefinition splash = WorkshopProject.Current.Projectile;
            StatAutomationCodeGenerator stats = new StatAutomationCodeGenerator(WorkshopValues.ProjectileSettings, WorkshopValues.CurrentWeapon);
            // An automated radius splashes whenever it is above 0 during the flight, even from a base of 0.
            bool hasSplash = splash.SplashRadius > 0f || stats.AutomatesSplashRadius;
            bool blocksSplash = behavior.RequiredHelpers().Any(helper => helper.Key == SplashDamage.HelperMethod);
            if (hasSplash || blocksSplash)
                codeBuilder.AppendLine($"\t\tprivate float {SplashDamage.RadiusField} = {GeneratedCodeFormat.Float(splash.SplashRadius)};");
            stats.AppendFields(codeBuilder);
            motion.AppendMembers(codeBuilder);

            motion.AppendLoadUnload(codeBuilder);

            // Animated sprite: Terraria reads projectile sheets as vertical strips of Main.projFrames frames
            // (the texture is re-packed that way in SaveGeneratedWeaponCode). One frame: output unchanged.
            if (motion.OwnFrameCount > 1)
            {
                codeBuilder.AppendLine("\t\tpublic override void SetStaticDefaults()");
                codeBuilder.AppendLine("\t\t{");
                codeBuilder.AppendLine($"\t\t\tMain.projFrames[Type] = {motion.OwnFrameCount.ToString(CultureInfo.InvariantCulture)};");
                codeBuilder.AppendLine("\t\t}");
                codeBuilder.AppendLine();
            }

            // Inject standard defaults so it registers properly in-game
            codeBuilder.AppendLine("\t\tpublic override void SetDefaults()");
            codeBuilder.AppendLine("\t\t{");
            codeBuilder.AppendLine($"\t\t\tProjectile.width = {motion.InitialHitbox.Width.ToString(CultureInfo.InvariantCulture)};");
            codeBuilder.AppendLine($"\t\t\tProjectile.height = {motion.InitialHitbox.Height.ToString(CultureInfo.InvariantCulture)};");
            codeBuilder.AppendLine("\t\t\tProjectile.aiStyle = -1; // Custom behavior loop control flag");
            codeBuilder.AppendLine("\t\t\tProjectile.friendly = true;");
            codeBuilder.AppendLine("\t\t\tProjectile.hostile = false;");
            // Pierce, as the in-world interpreter sets it (WorkshopProject.Current.Projectile, InterpreterProjectile.SetDefaults).
            ProjectileDefinition projectile = WorkshopProject.Current.Projectile;
            codeBuilder.AppendLine($"\t\t\t{GeneratedCodeConstants.ProjectilePenetrate} = {projectile.Penetrate.ToString(CultureInfo.InvariantCulture)};");
            if (projectile.UsesLocalNPCImmunity)
            {
                // Hits each NPC once and keeps its own immunity, so it doesn't stop the sword or other shots from hitting.
                codeBuilder.AppendLine($"\t\t\t{GeneratedCodeConstants.ProjectileUsesLocalNPCImmunity} = true;");
                codeBuilder.AppendLine($"\t\t\t{GeneratedCodeConstants.ProjectileLocalNPCHitCooldown} = {ProjectileStatsSettings.HitEachNPCOnce.ToString(CultureInfo.InvariantCulture)};");
            }
            if (!projectile.CollidesWithTiles)
            {
                // "Collides with tiles" off (the Stats panel): flies through tiles, OnTileCollide never runs.
                codeBuilder.AppendLine($"\t\t\t{GeneratedCodeConstants.ProjectileTileCollide} = false;");
            }
            string lifetimeTicks = LifetimeTicks(WorkshopValues.Lifetime).ToString(CultureInfo.InvariantCulture);
            codeBuilder.AppendLine($"\t\t\tLifeTime = {lifetimeTicks};");
            codeBuilder.AppendLine($"\t\t\tProjectile.timeLeft = {lifetimeTicks};");
            codeBuilder.AppendLine("\t\t}");
            codeBuilder.AppendLine();

            // 4. Master AI Frame Solver Execution Branch Loop
            codeBuilder.AppendLine("\t\tpublic override void AI()");
            codeBuilder.AppendLine("\t\t{");

            // Same frame-advance rule as the previewer (SimulatorProjectile.AdvanceAnimation), once per tick.
            motion.AppendAnimation(codeBuilder);

            motion.AppendAIStart(codeBuilder);

            codeBuilder.AppendLine($"\t\t\tint {ElapsedTimeVariable} = LifeTime - Projectile.timeLeft;");
            pipeline.AppendTickStart(codeBuilder);

            // Inside AI(), automated values read the elapsedTicks local.
            using (GeneratedAutomation.InHook(ElapsedTimeVariable))
            {
                // The automated stats this projectile owns (splash radius, damage, knockback), before the behaviour.
                int lengthBeforeFlow = codeBuilder.Length;
                stats.AppendUpdates(codeBuilder, behavior);

                // The graph walk, as in the previewer: flow nodes linked straight from Spawn (first tick), the delays and
                // repeats due this tick, then the timeline pass (each action at its time, with what is chained after it).
                behavior.AppendAIFlow(codeBuilder);
                if (codeBuilder.Length == lengthBeforeFlow)
                {
                    // The flow's checks end with a blank line; without any, separate the locals from the timeline pass.
                    codeBuilder.AppendLine();
                }
                pipeline.AppendTimelinePass(codeBuilder);

                // 5. MOTION PIPELINE: default forces, steering, overrides, rotation (simple or rigid body, as in the previewer)
                pipeline.AppendStages(codeBuilder);
            }

            // End of AI Method
            codeBuilder.AppendLine("\t\t}");

            // 7. ON-IMPACT BLOCKS: only emitted when at least one impact block is placed, so the projectile
            // otherwise keeps tModLoader's default (OnTileCollide returns true: it dies on the first tile hit).
            codeBuilder.Append(behavior.GenerateOnTileCollide());
            string splashCall = hasSplash
                ? $"\t\t\t// Splash area: the other enemies around take splash damage\n\t\t\t{SplashDamage.HelperMethod}({SplashDamage.CallArguments("target", GeneratedCodeConstants.OnHitNPCSourceDamage)});\n"
                : null;
            codeBuilder.Append(behavior.GenerateEventMethod(GeneratedCodeConstants.ModProjectileOnHitNPCSignature, GraphEventType.HitNPC, splashCall));
            codeBuilder.Append(behavior.GenerateEventMethod(GeneratedCodeConstants.ModProjectileOnKillSignature, GraphEventType.Death));
            // Multiplayer: SendExtraAI / ReceiveExtraAI, only when some state slot is synced.
            codeBuilder.Append(behavior.GenerateNetSyncMethods());

            // 8. RIGID-BODY STEP (rigid body mode) AND DRAWING AROUND THE CENTER OF MASS
            motion.AppendHelperMethods(codeBuilder);
            // Helper methods the actions call (FindNearestEnemy...), each once.
            behavior.AppendHelperMethods(codeBuilder);
            if (hasSplash && !blocksSplash)
                codeBuilder.Append(SplashDamage.Helper(splash.SplashStyle, splash.SplashPercent).Source);
            // The automation lanes' helpers (once each), after every value that calls them was written.
            GeneratedAutomation.Current.AppendHelpers(codeBuilder);
            motion.AppendPreDraw(codeBuilder);

            // End of Class
            codeBuilder.AppendLine("\t}");

            // End of Namespace Namespace
            codeBuilder.AppendLine("}");

            return codeBuilder.ToString();
        }

        /// <summary>Usings of the generated file beyond the fixed ones: the drawing/loading ones, then those the actions need.</summary>
        private static IEnumerable<string> GeneratedUsings(BehaviorCodeGenerator behavior)
        {
            List<string> usings = new List<string>(ProjectileMotionCodeGenerator.RequiredUsings);
            foreach (string required in behavior.RequiredUsings())
            {
                if (!usings.Contains(required) && !FixedUsings.Contains(required))
                    usings.Add(required);
            }
            return usings;
        }

        /// <summary>
        /// Writes the projectile's code as "&lt;className&gt;.cs" and its textures and sounds next to it, all named after
        /// <paramref name="className"/> (<see cref="ProjectileClassName"/>), not after the user's files: the generated
        /// code requests them as Texture (+ suffix), and Texture is the namespace path + the class name.
        /// </summary>
        public static void SaveGeneratedWeaponCode(string className, string generatedCodeText)
        {
            string targetFolder = ExportFolder();
            Directory.CreateDirectory(targetFolder);

            string textureDestinationPath = Path.Combine(targetFolder, className + ProjectileExportPlan.TextureExtension);

            // Same plan as GenerateProjectileCode, so sprite indices and texture names agree with the generated code.
            ProjectileExportPlan plan = ProjectileExportPlan.Build();

            if (File.Exists(WorkshopValues.RuntimeProjectileTexturePath))
            {
                SpriteSheetCut animatedCut = plan.Sprites[0].AnimatedCut;
                if (animatedCut != null)
                {
                    // Re-pack the cut frames into the vertical strip the generated Main.projFrames code expects.
                    SpriteSheetExporter.WriteVerticalStrip(WorkshopValues.RuntimeProjectileTexturePath, textureDestinationPath, animatedCut);
                }
                else
                {
                    File.Copy(WorkshopValues.RuntimeProjectileTexturePath, textureDestinationPath, true);
                }

                // Transform Block sprites: "<class>_Transform<i>.png" next to the projectile's texture, the path the
                // generated code requests (Texture + suffix), so they always sit in the same folder as the main texture.
                plan.SaveTransformTextures(targetFolder, className);
            }

            // Sound Block files: "<class>_Sound<i>.<ext>" next to the projectile, the path its generated code requests.
            plan.SaveSounds(targetFolder, className);

            string fullFilePath = Path.Combine(targetFolder, className + ".cs");

            File.WriteAllText(fullFilePath, generatedCodeText);

            // --- Commented-out / temporary code ---
            //string targetFolder = Path.Combine(Main.SavePath, "ZensWeaponWorkshop", "GeneratedWeapons", "Melee"); //TEMP SOLUTION
        }

        /// <summary>The mod's own folder in the save folder: input sprites, generated weapons, saved projects.</summary>
        public const string WorkshopFolderName = "ZensWeaponWorkshop";

        /// <summary>The input folders' parent inside <see cref="WorkshopFolder"/>.</summary>
        public const string InputFolderName = "InputFolder";

        /// <summary><c>Main.SavePath/ZensWeaponWorkshop</c>.</summary>
        public static string WorkshopFolder => Path.Combine(Main.SavePath, WorkshopFolderName);

        /// <summary>The user's input folder for a class (sprites and sound files), created by the mod on load.</summary>
        public static string InputFolder(SupportedWeaponClass selectedClass) =>
            Path.Combine(WorkshopFolder, InputFolderName, Enum.GetName(selectedClass));

        /// <summary>The .png files in a class's input folder, by name (Directory.GetFiles' order isn't guaranteed).</summary>
        public static string[] FetchUploadedWeaponSprites(SupportedWeaponClass selectedClass)
        {
            string[] files = Directory.GetFiles(InputFolder(selectedClass), "*.png");
            Array.Sort(files, StringComparer.OrdinalIgnoreCase);
            return files;
        }

        private static string GenerateLibraryReferences()
        {
            return "using Terraria;\nusing Terraria.ID;\nusing Terraria.ModLoader;\n\n";
        }

    }
}
