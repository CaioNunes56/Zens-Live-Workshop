using Microsoft.Build.Tasks;
using Newtonsoft.Json.Bson;
using Steamworks;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Terraria;
using Terraria.ModLoader.Default;
using TmodCreationTool.Constants;
using ZensLiveWorkshop.Content.LogicElements.ActionBlock;

namespace ZensLiveWorkshop.Content.DataControl
{

    public enum SupportedWeaponClass
    {
        Melee,
        Ranged,
        Magic
    }

    /// <summary>
    /// Class responsible for turning the workshop values into a readbable c# file for a given object
    /// </summary>
    internal static class WeaponCompiler
    {
        public const string ELAPSED_TIME_VARIBALE = "elapsedTicks";
        public const int TICKS_PER_SECOND = 60;

        public const string PROJECTILE_VELOCITY_VARIABLE = "Projectile.velocity";
        public const string PLACEHOLDER_NAMESPACE = "ArsTest.Content.Items";
        public const string PLACEHOLDER_CLASSNAME = "TestWorkshopWeapon";
        public static string GenerateWeaponCode(WeaponState weapon, string computedNameSpace)
        {
            string className = PascalCase(weapon.Name);
            StringBuilder codeBuilder = new StringBuilder();
            codeBuilder.Append(GenerateLibraryReferences());

            codeBuilder.Append($"namespace {computedNameSpace}\n{{\n");

            codeBuilder.Append($"\tpublic class {className} : ModItem\n\t{{\n");
            codeBuilder.Append($"\t\tpublic override void SetDefaults()\n\t\t{{\n");
            codeBuilder.Append($"\t\t\t{TmodConstants.MOD_ITEM_DAMAGE} = {weapon.Damage};\n");
            codeBuilder.Append($"\t\t\t{TmodConstants.MOD_ITEM_KNOCKBACK} = {weapon.Knockback}f;\n");
            codeBuilder.Append($"\t\t\t{TmodConstants.MOD_ITEM_USE_TIME} = {weapon.UseSpeed};\n");
            codeBuilder.Append($"\t\t\t{TmodConstants.MOD_ITEM_CRIT} = {weapon.CritChance};\n");
            codeBuilder.Append($"\t\t\t{TmodConstants.MOD_ITEM_DAMAGE_TYPE} = DamageClass.{weapon.Class};\n");
            codeBuilder.Append($"\t\t\t{TmodConstants.MOD_ITEM_USE_STYLE} = ItemUseStyleID.Swing;\n");
            codeBuilder.Append($"\t\t\t{TmodConstants.MOD_ITEM_USE_ANIMATION} = {weapon.UseSpeed};\n");
            codeBuilder.Append($"\t\t\t{TmodConstants.MOD_ITEM_WIDTH} = 40;\n");
            codeBuilder.Append($"\t\t\t{TmodConstants.MOD_ITEM_HEIGHT} = 40;\n");
            codeBuilder.Append($"\t\t\t{TmodConstants.MOD_ITEM_VALUE} = Item.sellPrice(0, 1, 0, 0);\n");
            codeBuilder.Append($"\t\t\t{TmodConstants.MOD_ITEM_RARITY} = ItemRarityID.Green;\n");
            codeBuilder.Append($"\t\t\t{TmodConstants.MOD_ITEM_USE_SOUND} = SoundID.Item1;\n");
            codeBuilder.Append($"\t\t\t{TmodConstants.MOD_ITEM_USE_SHOOT} = SoundID.Item1;\n");
            codeBuilder.Append($"\t\t}}\n");
            codeBuilder.Append($"\t\t}}\n");
            codeBuilder.Append($"\t\t}}\n");

            return codeBuilder.ToString();
        


        }

        /// <summary>
        /// Generates the c# code for a projectile type item
        /// </summary>
        /// <returns></returns>
        public static string GenerateProjectileCode ()
        {

            StringBuilder codeBuilder = new StringBuilder();

            // 1. Library References Assembly Header
            codeBuilder.AppendLine("using Microsoft.Xna.Framework;");
            codeBuilder.AppendLine("using Terraria;");
            codeBuilder.AppendLine("using Terraria.ModLoader;");
            codeBuilder.AppendLine();

            // 2. Namespace Container Scope Entry
            codeBuilder.AppendLine($"namespace {PLACEHOLDER_NAMESPACE}");
            codeBuilder.AppendLine("{");
            
            
            // 3. ModProjectile Class Declaration Boundary
            codeBuilder.AppendLine($"\tpublic class {WorkshopValues.RUNTIME_PROJECTILE_NAME} : ModProjectile");
            codeBuilder.AppendLine("\t{");
            codeBuilder.AppendLine($"\t\tprivate int LifeTime;");

            // Inject standard defaults so it registers properly in-game
            codeBuilder.AppendLine("\t\tpublic override void SetDefaults()");
            codeBuilder.AppendLine("\t\t{");
            codeBuilder.AppendLine("\t\t\tProjectile.width = 16;");
            codeBuilder.AppendLine("\t\t\tProjectile.height = 16;");
            codeBuilder.AppendLine("\t\t\tProjectile.aiStyle = -1; // Custom behavior loop control flag");
            codeBuilder.AppendLine("\t\t\tProjectile.friendly = true;");
            codeBuilder.AppendLine("\t\t\tProjectile.hostile = false;");
            codeBuilder.AppendLine("\t\t\tProjectile.penetrate = 1;");
            codeBuilder.AppendLine($"\t\t\tLifeTime = { Math.Round(WorkshopValues.LIFETIME * 60)};");
            codeBuilder.AppendLine($"\t\t\tProjectile.timeLeft = {Math.Round(WorkshopValues.LIFETIME * 60)};");
            codeBuilder.AppendLine("\t\t}");
            codeBuilder.AppendLine();

            // 4. Master AI Frame Solver Execution Branch Loop
            codeBuilder.AppendLine("\t\tpublic override void AI()");
            codeBuilder.AppendLine("\t\t{");

            // Tracks whether ANY action block active states are intercepting default updates this frame
            codeBuilder.AppendLine("\t\t\tint elapsedTicks = LifeTime - Projectile.timeLeft;");
            codeBuilder.AppendLine("\t\t\tbool blockIsActiveThisFrame = false;");
            codeBuilder.AppendLine();

            // 5. STACK INDEPENDENT BLOCK TRANSLATIONS
            // By outputting each block as separate if-checks, multiple overlapping timeline blocks 
            // can fire simultaneously without blocking or corrupting one another's coordinate states.
            foreach (ActionBlock block in WorkshopValues.SELECTED_ACTION_BLOCKS)
            {
                // Emit a structural conditional flag check right into the code to track current active status
                codeBuilder.AppendLine($"\t\t\tif ({WeaponCompiler.ELAPSED_TIME_VARIBALE} >= {block.StartTime * WeaponCompiler.TICKS_PER_SECOND} && {WeaponCompiler.ELAPSED_TIME_VARIBALE} <= {(block.StartTime + (block is TimedActionBlock t ? t.Duration : 0f)) * WeaponCompiler.TICKS_PER_SECOND})");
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
            codeBuilder.AppendLine($"\t\t\t\tProjectile.rotation = {WeaponCompiler.PROJECTILE_VELOCITY_VARIABLE}.ToRotation() + MathHelper.PiOver2;");
            codeBuilder.AppendLine();

            // Map your air drag parameter variables directly to standard physics vectors
            codeBuilder.AppendLine($"\t\t\t\t{WeaponCompiler.PROJECTILE_VELOCITY_VARIABLE} *= {WorkshopValues.AIR_DRAG}f;");

            // Map your gravity drop metrics (note: Terraria world coordinate space Y coordinates 
            // move downward positive, which matches the direction subtraction model of your canvas layout)
            codeBuilder.AppendLine($"\t\t\t\t{WeaponCompiler.PROJECTILE_VELOCITY_VARIABLE}.Y += {WorkshopValues.GRAVITY}f;");

            codeBuilder.AppendLine("\t\t\t}");

            // End of AI Method
            codeBuilder.AppendLine("\t\t}");

            // End of Class
            codeBuilder.AppendLine("\t}");

            // End of Namespace Namespace
            codeBuilder.AppendLine("}");

            return codeBuilder.ToString();
        }

        private static string GenerateLibraryReferences()
        {
            return "using Terraria;\nusing Terraria.ID;\nusing Terraria.ModLoader;\n\n";
        }

        public static string PascalCase(string input)
        {
            if (string.IsNullOrEmpty(input))
                return input;
            var words = input.Split(new char[] { ' ', '_' }, StringSplitOptions.RemoveEmptyEntries);
            var result = string.Join("", words.Select(w => char.ToUpper(w[0]) + w.Substring(1).ToLower()));
            return result;
        }

        public static void SaveGeneratedWeaponCode(string fileName, string generatedCodeText)
        {

            //string targetFolder = Path.Combine(Main.SavePath, "ZensWeaponWorkshop", "GeneratedWeapons", "Melee"); //TEMP SOLUTION
            string targetFolder = WorkshopValues.OUTPUT_PATH;
            Directory.CreateDirectory(targetFolder);


            string textureFileName = Path.GetFileName(WorkshopValues.RUNTIME_PROJECTILE_TEXTURE_PATH);
            string textureDestinationPath = Path.Combine(targetFolder, textureFileName);

            if (File.Exists(WorkshopValues.RUNTIME_PROJECTILE_TEXTURE_PATH))
            {
                File.Copy(WorkshopValues.RUNTIME_PROJECTILE_TEXTURE_PATH, textureDestinationPath, true);
            }

            string fullFilePath = Path.Combine(targetFolder, fileName);
            fullFilePath = Path.ChangeExtension(fullFilePath, ".cs");

            File.WriteAllText(fullFilePath, generatedCodeText);
        }

        public static string[] FetchUploadedWeaponSprites(SupportedWeaponClass selectedClass)
        {
            string folderPath = Path.Combine(Main.SavePath, "ZensWeaponWorkshop", "InputFolder", Enum.GetName(selectedClass));


            return Directory.GetFiles(folderPath, "*.png");
        }

    }
}

