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
using Terraria.ModLoader.Default;
using ZensLiveWorkshop.Content.ActionBlocks;
using ZensLiveWorkshop.Content.Workshop;

namespace ZensLiveWorkshop.Content.CodeGeneration
{
    /// <summary>
    /// Class responsible for turning the workshop values into a readbable c# file for a given object
    /// </summary>
    internal static class WeaponCompiler
    {
        public const string ElapsedTimeVariable = "elapsedTicks";
        public const int TicksPerSecond = 60;

        public const string ProjectileVelocityVariable = "Projectile.velocity";
        public const string PlaceholderNamespace = "ArsTest.Content.Items";
        public const string PlaceholderClassName = "TestWorkshopWeapon";

        public static string GenerateWeaponCode(WeaponState weapon, string computedNameSpace)
        {
            string className = ToPascalCase(weapon.Name);
            StringBuilder codeBuilder = new StringBuilder();
            codeBuilder.Append(GenerateLibraryReferences());

            codeBuilder.Append($"namespace {computedNameSpace}\n{{\n");

            codeBuilder.Append($"\tpublic class {className} : ModItem\n\t{{\n");
            codeBuilder.Append($"\t\tpublic override void SetDefaults()\n\t\t{{\n");
            codeBuilder.Append($"\t\t\t{GeneratedCodeConstants.ModItemDamage} = {weapon.Damage};\n");
            codeBuilder.Append($"\t\t\t{GeneratedCodeConstants.ModItemKnockback} = {weapon.Knockback}f;\n");
            codeBuilder.Append($"\t\t\t{GeneratedCodeConstants.ModItemUseTime} = {weapon.UseSpeed};\n");
            codeBuilder.Append($"\t\t\t{GeneratedCodeConstants.ModItemCrit} = {weapon.CritChance};\n");
            codeBuilder.Append($"\t\t\t{GeneratedCodeConstants.ModItemDamageType} = DamageClass.{weapon.Class};\n");
            codeBuilder.Append($"\t\t\t{GeneratedCodeConstants.ModItemUseStyle} = ItemUseStyleID.Swing;\n");
            codeBuilder.Append($"\t\t\t{GeneratedCodeConstants.ModItemUseAnimation} = {weapon.UseSpeed};\n");
            codeBuilder.Append($"\t\t\t{GeneratedCodeConstants.ModItemWidth} = 40;\n");
            codeBuilder.Append($"\t\t\t{GeneratedCodeConstants.ModItemHeight} = 40;\n");
            codeBuilder.Append($"\t\t\t{GeneratedCodeConstants.ModItemValue} = Item.sellPrice(0, 1, 0, 0);\n");
            codeBuilder.Append($"\t\t\t{GeneratedCodeConstants.ModItemRarity} = ItemRarityID.Green;\n");
            codeBuilder.Append($"\t\t\t{GeneratedCodeConstants.ModItemUseSound} = SoundID.Item1;\n");
            codeBuilder.Append($"\t\t\t{GeneratedCodeConstants.ModItemUseShoot} = ModContent.ProjectileType<{WorkshopValues.RuntimeProjectileName}>();\n");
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

            // 1. Library References Assembly Header
            codeBuilder.AppendLine("using Microsoft.Xna.Framework;");
            codeBuilder.AppendLine("using Terraria;");
            codeBuilder.AppendLine("using Terraria.ModLoader;");
            codeBuilder.AppendLine();

            // 2. Namespace Container Scope Entry
            codeBuilder.AppendLine($"namespace {PlaceholderNamespace}");
            codeBuilder.AppendLine("{");

            // 3. ModProjectile Class Declaration Boundary
            codeBuilder.AppendLine($"\tpublic class {WorkshopValues.RuntimeProjectileName} : ModProjectile");
            codeBuilder.AppendLine("\t{");
            codeBuilder.AppendLine($"\t\tprivate int LifeTime;");

            // Animated sprite: Terraria reads projectile sheets as vertical strips of Main.projFrames frames
            // (the texture is re-packed that way in SaveGeneratedWeaponCode). One frame: output unchanged.
            SpriteSheetCut animatedCut = AnimatedSpriteCut;
            if (animatedCut != null)
            {
                codeBuilder.AppendLine("\t\tpublic override void SetStaticDefaults()");
                codeBuilder.AppendLine("\t\t{");
                codeBuilder.AppendLine($"\t\t\tMain.projFrames[Type] = {animatedCut.FrameCount.ToString(CultureInfo.InvariantCulture)};");
                codeBuilder.AppendLine("\t\t}");
                codeBuilder.AppendLine();
            }

            // Inject standard defaults so it registers properly in-game
            codeBuilder.AppendLine("\t\tpublic override void SetDefaults()");
            codeBuilder.AppendLine("\t\t{");
            codeBuilder.AppendLine("\t\t\tProjectile.width = 16;");
            codeBuilder.AppendLine("\t\t\tProjectile.height = 16;");
            codeBuilder.AppendLine("\t\t\tProjectile.aiStyle = -1; // Custom behavior loop control flag");
            codeBuilder.AppendLine("\t\t\tProjectile.friendly = true;");
            codeBuilder.AppendLine("\t\t\tProjectile.hostile = false;");
            codeBuilder.AppendLine("\t\t\tProjectile.penetrate = 1;");
            codeBuilder.AppendLine($"\t\t\tLifeTime = { Math.Round(WorkshopValues.Lifetime * 60)};");
            codeBuilder.AppendLine($"\t\t\tProjectile.timeLeft = {Math.Round(WorkshopValues.Lifetime * 60)};");
            codeBuilder.AppendLine("\t\t}");
            codeBuilder.AppendLine();

            // 4. Master AI Frame Solver Execution Branch Loop
            codeBuilder.AppendLine("\t\tpublic override void AI()");
            codeBuilder.AppendLine("\t\t{");

            // Same frame-advance rule as the previewer (SimulatorProjectile.AdvanceAnimation), once per tick.
            if (animatedCut != null)
            {
                codeBuilder.AppendLine($"\t\t\tif (++Projectile.frameCounter >= {WorkshopValues.ProjectileFrameTicks.ToString(CultureInfo.InvariantCulture)})");
                codeBuilder.AppendLine("\t\t\t{");
                codeBuilder.AppendLine("\t\t\t\tProjectile.frameCounter = 0;");
                codeBuilder.AppendLine("\t\t\t\tProjectile.frame = (Projectile.frame + 1) % Main.projFrames[Type];");
                codeBuilder.AppendLine("\t\t\t}");
                codeBuilder.AppendLine();
            }

            // Tracks whether ANY action block active states are intercepting default updates this frame
            codeBuilder.AppendLine("\t\t\tint elapsedTicks = LifeTime - Projectile.timeLeft;");
            codeBuilder.AppendLine("\t\t\tbool blockIsActiveThisFrame = false;");
            codeBuilder.AppendLine();

            // 5. STACK INDEPENDENT BLOCK TRANSLATIONS
            // By outputting each block as separate if-checks, multiple overlapping timeline blocks
            // can fire simultaneously without blocking or corrupting one another's coordinate states.
            foreach (ActionBlock block in WorkshopValues.SelectedActionBlocks)
            {
                // Emit a structural conditional flag check right into the code to track current active status
                codeBuilder.AppendLine($"\t\t\tif ({WeaponCompiler.ElapsedTimeVariable} >= {block.StartTime * WeaponCompiler.TicksPerSecond} && {WeaponCompiler.ElapsedTimeVariable} <= {(block.StartTime + (block is TimedActionBlock t ? t.Duration : 0f)) * WeaponCompiler.TicksPerSecond})");
                codeBuilder.AppendLine("\t\t\t{");
                codeBuilder.AppendLine("\t\t\t\tblockIsActiveThisFrame = true;");
                codeBuilder.AppendLine("\t\t\t}");
                codeBuilder.AppendLine();

                // Inject the block's native compiled implementation string text line
                codeBuilder.AppendLine(block.ToString());
            }

            // 6. FALLBACK GRAVITY ENGINE IMPLEMENTATION
            // Converts your previewer's physics mathematical simulation loop straight into active tModLoader physics variables
            codeBuilder.AppendLine("\t\t\tif (!blockIsActiveThisFrame)");
            codeBuilder.AppendLine("\t\t\t{");

            // Terraria tracks rotation naturally. If no freeze block is active, lock look-angles to velocity vectors.
            codeBuilder.AppendLine($"\t\t\t\tProjectile.rotation = {WeaponCompiler.ProjectileVelocityVariable}.ToRotation() + MathHelper.PiOver2;");
            codeBuilder.AppendLine();

            // Map your air drag parameter variables directly to standard physics vectors
            codeBuilder.AppendLine($"\t\t\t\t{WeaponCompiler.ProjectileVelocityVariable} *= {WorkshopValues.AirDrag}f;");

            // Map your gravity drop metrics (note: Terraria world coordinate space Y coordinates
            // move downward positive, which matches the direction subtraction model of your canvas layout)
            codeBuilder.AppendLine($"\t\t\t\t{WeaponCompiler.ProjectileVelocityVariable}.Y += {WorkshopValues.Gravity}f;");

            codeBuilder.AppendLine("\t\t\t}");

            // End of AI Method
            codeBuilder.AppendLine("\t\t}");

            // End of Class
            codeBuilder.AppendLine("\t}");

            // End of Namespace Namespace
            codeBuilder.AppendLine("}");

            return codeBuilder.ToString();
        }

        public static void SaveGeneratedWeaponCode(string fileName, string generatedCodeText)
        {
            string targetFolder = WorkshopValues.OutputPath;
            Directory.CreateDirectory(targetFolder);

            string textureFileName = Path.GetFileName(WorkshopValues.RuntimeProjectileTexturePath);
            string textureDestinationPath = Path.Combine(targetFolder, textureFileName);

            if (File.Exists(WorkshopValues.RuntimeProjectileTexturePath))
            {
                SpriteSheetCut animatedCut = AnimatedSpriteCut;
                if (animatedCut != null)
                {
                    // Re-pack the cut frames into the vertical strip the generated Main.projFrames code expects.
                    SpriteSheetExporter.WriteVerticalStrip(WorkshopValues.RuntimeProjectileTexturePath, textureDestinationPath, animatedCut);
                }
                else
                {
                    File.Copy(WorkshopValues.RuntimeProjectileTexturePath, textureDestinationPath, true);
                }
            }

            string fullFilePath = Path.Combine(targetFolder, fileName);
            fullFilePath = Path.ChangeExtension(fullFilePath, ".cs");

            File.WriteAllText(fullFilePath, generatedCodeText);

            // --- Commented-out / temporary code ---
            //string targetFolder = Path.Combine(Main.SavePath, "ZensWeaponWorkshop", "GeneratedWeapons", "Melee"); //TEMP SOLUTION
        }

        /// <summary>The projectile sprite cut when it has more than one frame, else null (single frame: export unchanged).</summary>
        private static SpriteSheetCut AnimatedSpriteCut =>
            WorkshopValues.ProjectileSpriteCut is { IsAnimated: true } cut ? cut : null;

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
