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
using ZensLiveWorkshop.Content.Behavior;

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

        /// <summary>Usings every generated projectile starts with.</summary>
        private static readonly string[] FixedUsings = { "System", "Microsoft.Xna.Framework", "Terraria", "Terraria.ModLoader" };

        /// <summary>Generated OnTileCollide: counter field name prefix (+ index among the impact blocks), see ImpactTriggerCountField.</summary>
        public const string ImpactTriggerCountFieldPrefix = "impactTriggers";
        /// <summary>Generated OnTileCollide local: true once any impact block ran this hit.</summary>
        public const string ImpactBlockRanVariable = "impactBlockRan";
        /// <summary>Generated OnTileCollide local: true when a block that ran votes to kill the projectile.</summary>
        public const string ImpactKillVariable = "killProjectile";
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
            foreach (string fixedUsing in FixedUsings)
            {
                codeBuilder.AppendLine($"using {fixedUsing};");
            }
            foreach (string extraUsing in GeneratedUsings())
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
            List<GraphLink> impactLinks = WorkshopValues.Behavior.ActionLinks(GraphEventType.TileImpact).ToList();
            codeBuilder.Append(GenerateTriggerFields(impactLinks));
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
            codeBuilder.AppendLine($"\t\t\tLifeTime = { Math.Round(WorkshopValues.Lifetime * 60)};");
            codeBuilder.AppendLine($"\t\t\tProjectile.timeLeft = {Math.Round(WorkshopValues.Lifetime * 60)};");
            codeBuilder.AppendLine("\t\t}");
            codeBuilder.AppendLine();

            // 4. Master AI Frame Solver Execution Branch Loop
            codeBuilder.AppendLine("\t\tpublic override void AI()");
            codeBuilder.AppendLine("\t\t{");

            // Same frame-advance rule as the previewer (SimulatorProjectile.AdvanceAnimation), once per tick.
            motion.AppendAnimation(codeBuilder);

            motion.AppendAIStart(codeBuilder);

            // Tracks whether ANY action block active states are intercepting default updates this frame
            codeBuilder.AppendLine("\t\t\tint elapsedTicks = LifeTime - Projectile.timeLeft;");
            codeBuilder.AppendLine("\t\t\tbool blockIsActiveThisFrame = false;");
            codeBuilder.AppendLine();

            // 5. STACK INDEPENDENT BLOCK TRANSLATIONS
            // By outputting each block as separate if-checks, multiple overlapping timeline blocks
            // can fire simultaneously without blocking or corrupting one another's coordinate states.
            // The Spawn event's (timeline) actions; the TileImpact event's actions go into OnTileCollide below.
            foreach (ActionBlock block in WorkshopValues.Behavior.Actions(GraphEventType.Spawn))
            {
                // Emit a structural conditional flag check right into the code to track current active status
                codeBuilder.AppendLine($"\t\t\tif ({WeaponCompiler.ElapsedTimeVariable} >= {block.StartTime * WeaponCompiler.TicksPerSecond} && {WeaponCompiler.ElapsedTimeVariable} <= {(block.StartTime + (block is TimedActionBlock t ? t.Duration : 0f)) * WeaponCompiler.TicksPerSecond})");
                codeBuilder.AppendLine("\t\t\t{");
                codeBuilder.AppendLine("\t\t\t\tblockIsActiveThisFrame = true;");
                codeBuilder.AppendLine("\t\t\t}");
                codeBuilder.AppendLine();

                // Inject the block's native compiled implementation string text line
                codeBuilder.AppendLine(block.GenerateCode(GraphEventType.Spawn));
            }

            // 6. DEFAULT MOTION AND ROTATION (simple or rigid body, as in the previewer)
            motion.AppendAIEnd(codeBuilder, "blockIsActiveThisFrame");

            // End of AI Method
            codeBuilder.AppendLine("\t\t}");

            // 7. ON-IMPACT BLOCKS: only emitted when at least one impact block is placed, so the projectile
            // otherwise keeps tModLoader's default (OnTileCollide returns true: it dies on the first tile hit).
            codeBuilder.Append(GenerateOnTileCollide(impactLinks));
            codeBuilder.Append(GenerateEventMethod(GeneratedCodeConstants.ModProjectileOnHitNPCSignature, GraphEventType.HitNPC));
            codeBuilder.Append(GenerateEventMethod(GeneratedCodeConstants.ModProjectileOnKillSignature, GraphEventType.Death));

            // 8. RIGID-BODY STEP (rigid body mode) AND DRAWING AROUND THE CENTER OF MASS
            motion.AppendHelperMethods(codeBuilder);
            motion.AppendPreDraw(codeBuilder);

            // End of Class
            codeBuilder.AppendLine("\t}");

            // End of Namespace Namespace
            codeBuilder.AppendLine("}");

            return codeBuilder.ToString();
        }

        /// <summary>
        /// Per-projectile counter field of the event-to-action link at this index (among the event's links), only for
        /// links with a trigger limit. ModProjectile instance fields are per projectile: tModLoader creates a new
        /// instance for every Projectile (ModType.NewInstance, default constructor).
        /// </summary>
        private static string TriggerCountField(int linkIndex) => $"{ImpactTriggerCountFieldPrefix}{linkIndex}";

        /// <summary>Field declarations for <see cref="TriggerCountField"/>, one per limited link.</summary>
        private static string GenerateTriggerFields(IReadOnlyList<GraphLink> links)
        {
            StringBuilder builder = new StringBuilder();
            for (int i = 0; i < links.Count; i++)
            {
                if (IsLimited(links[i]))
                {
                    builder.AppendLine($"\t\tprivate int {TriggerCountField(i)};");
                }
            }
            return builder.ToString();
        }

        /// <summary>
        /// The OnTileCollide override running the TileImpact event's actions, in link order. Mirrors
        /// SimulatorProjectile.HandleImpact and TriggerLimit.TryTrigger: an action whose link limit is used up is
        /// skipped; only impact blocks (Bounce) can keep the projectile alive (<c>impactBlockRan</c>); it dies when an
        /// action that ran votes to kill (KillsProjectile, or the link's last trigger with despawn on), or when no
        /// impact block ran (tModLoader's default). Empty string without impact actions.
        /// </summary>
        private static string GenerateOnTileCollide(IReadOnlyList<GraphLink> links)
        {
            if (links.Count == 0)
                return string.Empty;

            StringBuilder builder = new StringBuilder();
            builder.AppendLine();
            builder.AppendLine($"\t\t{GeneratedCodeConstants.ModProjectileOnTileCollideSignature}");
            builder.AppendLine("\t\t{");
            builder.AppendLine($"\t\t\tbool {ImpactBlockRanVariable} = false;");
            builder.AppendLine($"\t\t\tbool {ImpactKillVariable} = false;");

            for (int i = 0; i < links.Count; i++)
            {
                GraphLink link = links[i];
                ActionBlock action = link.Action;
                bool isImpactBlock = action is ImpactActionBlock;
                bool killsProjectile = action is ImpactActionBlock impactAction && impactAction.KillsProjectile;
                string code = action.GenerateCode(GraphEventType.TileImpact);
                builder.AppendLine();

                if (!IsLimited(link))
                {
                    builder.AppendLine($"\t\t\t// {action.BlockName}: every impact");
                    if (isImpactBlock)
                        builder.AppendLine($"\t\t\t{ImpactBlockRanVariable} = true;");
                    builder.Append(code);
                    if (killsProjectile)
                        builder.AppendLine($"\t\t\t{ImpactKillVariable} = true;");
                    continue;
                }

                TriggerLimit triggerLimit = link.Limit;
                string counter = TriggerCountField(i);
                string limit = triggerLimit.MaxTriggers.ToString(CultureInfo.InvariantCulture);
                builder.AppendLine($"\t\t\t// {action.BlockName}: first {limit} impacts{(triggerLimit.DespawnAfterMaxTriggers ? ", then the projectile despawns" : "")}");
                builder.AppendLine($"\t\t\tif ({counter} < {limit})");
                builder.AppendLine("\t\t\t{");
                if (isImpactBlock)
                    builder.AppendLine($"\t\t\t\t{ImpactBlockRanVariable} = true;");
                builder.Append(GeneratedCodeFormat.Indent(code));
                builder.AppendLine($"\t\t\t\t{counter}++;");
                if (killsProjectile)
                {
                    builder.AppendLine($"\t\t\t\t{ImpactKillVariable} = true;");
                }
                else if (triggerLimit.DespawnAfterMaxTriggers)
                {
                    builder.AppendLine($"\t\t\t\tif ({counter} >= {limit})");
                    builder.AppendLine("\t\t\t\t{");
                    builder.AppendLine($"\t\t\t\t\t{ImpactKillVariable} = true;");
                    builder.AppendLine("\t\t\t\t}");
                }
                builder.AppendLine("\t\t\t}");
            }

            builder.AppendLine();
            builder.AppendLine($"\t\t\treturn {ImpactKillVariable} || !{ImpactBlockRanVariable};");
            builder.AppendLine("\t\t}");

            return builder.ToString();
        }

        private static bool IsLimited(GraphLink link) => link.Limit != null && link.Limit.IsLimited;

        /// <summary>
        /// An event hook without trigger limits or return value (OnHitNPC, OnKill): each linked action's code for that
        /// event, in link order. Empty string when the event has no actions (the hook isn't overridden).
        /// </summary>
        private static string GenerateEventMethod(string signature, GraphEventType eventType)
        {
            List<GraphLink> links = WorkshopValues.Behavior.ActionLinks(eventType).ToList();
            if (links.Count == 0)
                return string.Empty;

            StringBuilder builder = new StringBuilder();
            builder.AppendLine();
            builder.AppendLine($"\t\t{signature}");
            builder.AppendLine("\t\t{");
            for (int i = 0; i < links.Count; i++)
            {
                ActionBlock action = links[i].Action;
                if (i > 0)
                    builder.AppendLine();
                builder.AppendLine($"\t\t\t// {action.BlockName}");
                builder.Append(action.GenerateCode(eventType));
            }
            builder.AppendLine("\t\t}");
            return builder.ToString();
        }

        /// <summary>Usings of the generated file beyond the fixed ones: the drawing/loading ones, then those the actions need.</summary>
        private static IEnumerable<string> GeneratedUsings()
        {
            List<string> usings = new List<string>(ProjectileMotionCodeGenerator.RequiredUsings);
            foreach (GraphNode node in WorkshopValues.Behavior.Nodes)
            {
                if (node is not ActionNode actionNode)
                    continue;

                foreach (string required in actionNode.Action.RequiredUsings)
                {
                    if (!usings.Contains(required) && !FixedUsings.Contains(required))
                        usings.Add(required);
                }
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
