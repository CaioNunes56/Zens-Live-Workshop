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
using ZensLiveWorkshop.Content.Behavior;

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

        public const string PlaceholderNamespace = "ArsTest.Content.Items";
        public const string PlaceholderClassName = "TestWorkshopWeapon";

        /// <summary>Name of the generated ModItem class (and of its .cs and .png files).</summary>
        public static string ItemClassName(WeaponState weapon) => ToPascalCase(weapon.Name);

        /// <summary>
        /// Exports the whole weapon into <see cref="WorkshopValues.OutputPath"/>: the projectile (code and textures) and
        /// the item that shoots it. Both use <see cref="PlaceholderNamespace"/>, so the item's ProjectileType reference resolves.
        /// </summary>
        public static void ExportWeapon()
        {
            SaveGeneratedWeaponCode(WorkshopValues.RuntimeProjectileName, GenerateProjectileCode());
            SaveGeneratedItemCode(WorkshopValues.CurrentWeapon);
        }

        /// <summary>
        /// Writes the generated ModItem as "&lt;class&gt;.cs" and its sprite as "&lt;class&gt;.png" next to it (tModLoader's
        /// default ModItem.Texture is the class's namespace path + name). For now the sprite is always the previewer's
        /// sword, RuntimeItem.png: creating the sword itself isn't part of the workshop yet.
        /// </summary>
        public static void SaveGeneratedItemCode(WeaponState weapon)
        {
            string targetFolder = WorkshopValues.OutputPath;
            Directory.CreateDirectory(targetFolder);

            string className = ItemClassName(weapon);
            File.WriteAllText(Path.Combine(targetFolder, className + ".cs"), GenerateWeaponCode(weapon, PlaceholderNamespace));

            string texturePath = Path.Combine(targetFolder, className + ".png");
            RuntimeItem sword = ModContent.GetInstance<RuntimeItem>();
            if (!ModAssetExporter.WriteTextureAsPng(sword.Mod, sword.Texture, texturePath))
            {
                ModContent.GetInstance<ZensLiveWorkshop>().Logger.Warn($"Couldn't export the item sprite: {nameof(RuntimeItem)}'s texture isn't in the mod file.");
            }
        }

        public static string GenerateWeaponCode(WeaponState weapon, string computedNameSpace)
        {
            string className = ItemClassName(weapon);
            StringBuilder codeBuilder = new StringBuilder();
            codeBuilder.Append(GenerateLibraryReferences());

            codeBuilder.Append($"namespace {computedNameSpace}\n{{\n");

            codeBuilder.Append($"\tpublic class {className} : ModItem\n\t{{\n");
            codeBuilder.Append($"\t\tpublic override void SetDefaults()\n\t\t{{\n");
            codeBuilder.Append($"\t\t\t{GeneratedCodeConstants.ModItemDamage} = {weapon.Damage};\n");
            // Numbers always with '.' as decimal separator (a pt-BR locale would write "2,5", which doesn't compile).
            string useSpeed = weapon.UseSpeed.ToString(CultureInfo.InvariantCulture);
            codeBuilder.Append($"\t\t\t{GeneratedCodeConstants.ModItemKnockback} = {GeneratedCodeFormat.Float(weapon.Knockback)};\n");
            codeBuilder.Append($"\t\t\t{GeneratedCodeConstants.ModItemUseTime} = {useSpeed};\n");
            codeBuilder.Append($"\t\t\t{GeneratedCodeConstants.ModItemCrit} = {weapon.CritChance};\n");
            codeBuilder.Append($"\t\t\t{GeneratedCodeConstants.ModItemDamageType} = DamageClass.{weapon.Class};\n");
            codeBuilder.Append($"\t\t\t{GeneratedCodeConstants.ModItemUseStyle} = ItemUseStyleID.Swing;\n");
            codeBuilder.Append($"\t\t\t{GeneratedCodeConstants.ModItemUseAnimation} = {useSpeed};\n");
            codeBuilder.Append($"\t\t\t{GeneratedCodeConstants.ModItemWidth} = 40;\n");
            codeBuilder.Append($"\t\t\t{GeneratedCodeConstants.ModItemHeight} = 40;\n");
            codeBuilder.Append($"\t\t\t{GeneratedCodeConstants.ModItemValue} = Item.sellPrice(0, 1, 0, 0);\n");
            codeBuilder.Append($"\t\t\t{GeneratedCodeConstants.ModItemRarity} = ItemRarityID.Green;\n");
            codeBuilder.Append($"\t\t\t{GeneratedCodeConstants.ModItemUseSound} = SoundID.Item1;\n");
            codeBuilder.Append($"\t\t\t{GeneratedCodeConstants.ModItemUseShoot} = ModContent.ProjectileType<{WorkshopValues.RuntimeProjectileName}>();\n");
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
        public static string GenerateProjectileCode()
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
            ProjectileMotionCodeGenerator motion = new ProjectileMotionCodeGenerator(plan);

            // 2. Namespace Container Scope Entry
            codeBuilder.AppendLine($"namespace {PlaceholderNamespace}");
            codeBuilder.AppendLine("{");

            // 3. ModProjectile Class Declaration Boundary
            codeBuilder.AppendLine($"\tpublic class {WorkshopValues.RuntimeProjectileName} : ModProjectile");
            codeBuilder.AppendLine("\t{");
            codeBuilder.AppendLine($"\t\tprivate int LifeTime;");
            behavior.AppendFields(codeBuilder);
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
            codeBuilder.AppendLine($"\t\t\tProjectile.width = {motion.InitialHitboxSize};");
            codeBuilder.AppendLine($"\t\t\tProjectile.height = {motion.InitialHitboxSize};");
            codeBuilder.AppendLine("\t\t\tProjectile.aiStyle = -1; // Custom behavior loop control flag");
            codeBuilder.AppendLine("\t\t\tProjectile.friendly = true;");
            codeBuilder.AppendLine("\t\t\tProjectile.hostile = false;");
            codeBuilder.AppendLine("\t\t\tProjectile.penetrate = 1;");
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

            // Flow nodes linked straight from Spawn (first tick), then the delays and repeats due this tick (as in the previewer).
            behavior.AppendAIFlow(codeBuilder);

            // Tracks whether ANY action block active states are intercepting default updates this frame
            codeBuilder.AppendLine("\t\t\tbool blockIsActiveThisFrame = false;");
            codeBuilder.AppendLine();

            // 5. STACK INDEPENDENT BLOCK TRANSLATIONS
            // By outputting each block as separate if-checks, multiple overlapping timeline blocks
            // can fire simultaneously without blocking or corrupting one another's coordinate states.
            // The Spawn event's (timeline) actions; the TileImpact event's actions go into OnTileCollide below.
            foreach (ActionBlock block in WorkshopValues.Behavior.Actions(GraphEventType.Spawn))
            {
                // Emit a structural conditional flag check right into the code to track current active status.
                // Culture-invariant and without an 'f' suffix, so the bounds read exactly as before (double literals).
                // The previewer applies the same window to its tick counter (ActionBlock.OwnsMotionOnTick).
                string activeFromTicks = block.ActiveFromTicks.ToString(CultureInfo.InvariantCulture);
                string activeToTicks = block.ActiveToTicks.ToString(CultureInfo.InvariantCulture);
                codeBuilder.AppendLine($"\t\t\tif ({WeaponCompiler.ElapsedTimeVariable} >= {activeFromTicks} && {WeaponCompiler.ElapsedTimeVariable} <= {activeToTicks})");
                codeBuilder.AppendLine("\t\t\t{");
                codeBuilder.AppendLine("\t\t\t\tblockIsActiveThisFrame = true;");
                codeBuilder.AppendLine("\t\t\t}");
                codeBuilder.AppendLine();

                // The block's code at its time, with what is chained after it inside the same guard
                codeBuilder.AppendLine(behavior.TimelineActionCode(block));
            }

            // 6. DEFAULT MOTION AND ROTATION (simple or rigid body, as in the previewer)
            motion.AppendAIEnd(codeBuilder, "blockIsActiveThisFrame");

            // End of AI Method
            codeBuilder.AppendLine("\t\t}");

            // 7. ON-IMPACT BLOCKS: only emitted when at least one impact block is placed, so the projectile
            // otherwise keeps tModLoader's default (OnTileCollide returns true: it dies on the first tile hit).
            codeBuilder.Append(behavior.GenerateOnTileCollide());
            codeBuilder.Append(behavior.GenerateEventMethod(GeneratedCodeConstants.ModProjectileOnHitNPCSignature, GraphEventType.HitNPC));
            codeBuilder.Append(behavior.GenerateEventMethod(GeneratedCodeConstants.ModProjectileOnKillSignature, GraphEventType.Death));
            // Multiplayer: SendExtraAI / ReceiveExtraAI, only when some state slot is synced.
            codeBuilder.Append(behavior.GenerateNetSyncMethods());

            // 8. RIGID-BODY STEP (rigid body mode) AND DRAWING AROUND THE CENTER OF MASS
            motion.AppendHelperMethods(codeBuilder);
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

        public static void SaveGeneratedWeaponCode(string fileName, string generatedCodeText)
        {
            string targetFolder = WorkshopValues.OutputPath;
            Directory.CreateDirectory(targetFolder);

            string textureFileName = Path.GetFileName(WorkshopValues.RuntimeProjectileTexturePath);
            string textureDestinationPath = Path.Combine(targetFolder, textureFileName);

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
                plan.SaveTransformTextures(targetFolder, WorkshopValues.RuntimeProjectileName);
            }

            string fullFilePath = Path.Combine(targetFolder, fileName);
            fullFilePath = Path.ChangeExtension(fullFilePath, ".cs");

            File.WriteAllText(fullFilePath, generatedCodeText);

            // --- Commented-out / temporary code ---
            //string targetFolder = Path.Combine(Main.SavePath, "ZensWeaponWorkshop", "GeneratedWeapons", "Melee"); //TEMP SOLUTION
        }

        public static string[] FetchUploadedWeaponSprites(SupportedWeaponClass selectedClass)
        {
            string folderPath = Path.Combine(Main.SavePath, "ZensWeaponWorkshop", "InputFolder", Enum.GetName(selectedClass));

            return Directory.GetFiles(folderPath, "*.png");
        }

        private static string GenerateLibraryReferences()
        {
            return "using Terraria;\nusing Terraria.ID;\nusing Terraria.ModLoader;\n\n";
        }

        private static string ToPascalCase(string input)
        {
            if (string.IsNullOrEmpty(input))
                return input;
            var words = input.Split(new char[] { ' ', '_' }, StringSplitOptions.RemoveEmptyEntries);
            var result = string.Join("", words.Select(w => char.ToUpper(w[0]) + w.Substring(1).ToLower()));
            return result;
        }
    }
}
