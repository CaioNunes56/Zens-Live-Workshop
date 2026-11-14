using Microsoft.Xna.Framework;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using ZensLiveWorkshop.Content.Parameters;
using ZensLiveWorkshop.Content.Workshop;

namespace ZensLiveWorkshop.Content.CodeGeneration
{
    /// <summary>
    /// Writes the projectile's sprites, default motion, rotation and drawing into the generated ModProjectile,
    /// mirroring the previewer (SimulatorProjectile + RigidBodyPhysics + PlayerPreviewer drawing).
    /// <para>Sprites: index 0 is the projectile's own sprite, the others come from Transform Blocks
    /// (<see cref="ProjectileExportPlan"/>). Everything that depends on the sprite (frames, hitbox, facing, draw origin,
    /// rigid-body shape) is a per-sprite array indexed by the current sprite, which the generated
    /// <see cref="SetSpriteMethod"/> switches like SimulatorProjectile.SwitchSprite.</para>
    /// <para>Unit mapping: the previewer simulation uses Terraria's conventions, pixels per tick at a fixed 1/60 s step
    /// with Y down, so values carry over unchanged (gravity included: velocity.Y += Gravity in both), and angles are
    /// screen/world space (Y down, clockwise), the same as SpriteBatch rotation and Projectile.rotation. Only settings
    /// the user enters as counter-clockwise directions are converted, once, by the block (UserDirection).</para>
    /// </summary>
    internal sealed class ProjectileMotionCodeGenerator
    {
        /// <summary>Generated method that switches the current sprite (called by TransformBlock's generated code).</summary>
        public const string SetSpriteMethod = "SetSprite";

        /// <summary>The per-sprite facing table (an instance array when a Transform Block's facing is automated: each projectile switches to its own).</summary>
        public const string SpriteFacingsField = "SpriteFacings";

        private const string SpriteIndexField = "_spriteIndex";
        private const string InitializedField = "_motionInitialized";
        /// <summary>The generated rigid body's angular velocity field (radians per tick; only in rigid-body mode). The Spin Block writes it.</summary>
        public const string SpinField = "_spin";
        /// <summary>The generated rigid body's spin limit constant (RigidBodyPhysics.MaxSpin; only in rigid-body mode).</summary>
        public const string MaxSpinConstant = "MaxSpin";
        private const string StepMethod = "StepRigidBody";
        private const string TexturesField = "SpriteTextures";

        private readonly ProjectileExportPlan _plan;
        private readonly bool _rigidBodyMode;
        /// <summary>The MotionPipeline.GravityOnSlot field, or null when gravity is always on (BehaviorCodeGenerator.GravityOnField).</summary>
        private readonly string _gravityOnField;

        public ProjectileMotionCodeGenerator(ProjectileExportPlan plan, string gravityOnField)
        {
            _plan = plan;
            _rigidBodyMode = WorkshopValues.PhysicsMode == ProjectilePhysicsMode.RigidBody;
            _gravityOnField = gravityOnField;
        }

        /// <summary>Extra usings needed by the generated drawing and texture loading.</summary>
        public static IEnumerable<string> RequiredUsings => new[] { "Microsoft.Xna.Framework.Graphics", "ReLogic.Content", "Terraria.GameContent" };

        private IReadOnlyList<ExportSprite> Sprites => _plan.Sprites;

        private bool HasTransforms => Sprites.Count > 1;

        private bool AnySpriteAnimated => Sprites.Any(sprite => sprite.FrameCount > 1);

        /// <summary>The box for Projectile.width/height in SetDefaults (the projectile's own sprite).</summary>
        public ProjectileHitbox InitialHitbox => Sprites[0].Hitbox;

        /// <summary>Frames of the projectile's own texture, for Main.projFrames (1 = not animated).</summary>
        public int OwnFrameCount => Sprites[0].FrameCount;

        /// <summary>Per-sprite tables, physics constants and state fields, inside the class body.</summary>
        public void AppendMembers(StringBuilder builder)
        {
            builder.AppendLine($"\t\t// Sprites: 0 = this projectile's texture; i > 0 = Transform Block sprites, textures \"<class>{ProjectileExportPlan.TransformTextureSuffix}<i>.png\" next to it.");
            builder.AppendLine($"\t\tprivate static readonly string[] SpriteTextureSuffixes = {{ {List(Sprites, sprite => $"\"{sprite.TextureSuffix}\"")} }};");
            builder.AppendLine($"\t\tprivate static readonly int[] SpriteFrameCounts = {{ {List(Sprites, sprite => Int(sprite.FrameCount))} }};");
            builder.AppendLine($"\t\t/// <summary>Each sprite's collision box in frame pixels, centred on its center of mass (Projectile.width/height).</summary>");
            builder.AppendLine($"\t\tprivate static readonly int[] SpriteHitboxWidths = {{ {List(Sprites, sprite => Int(sprite.Hitbox.Width))} }};");
            builder.AppendLine($"\t\tprivate static readonly int[] SpriteHitboxHeights = {{ {List(Sprites, sprite => Int(sprite.Hitbox.Height))} }};");
            builder.AppendLine($"\t\t/// <summary>Direction each sprite's art points in its frame (radians, 0 = right, Y down).</summary>");
            string facingsModifiers = AnyTransformFacingAutomated ? "private readonly" : "private static readonly";
            builder.AppendLine($"\t\t{facingsModifiers} float[] {SpriteFacingsField} = {{ {List(Sprites, sprite => GeneratedCodeFormat.Float(sprite.Sprite.Facing))} }};");
            builder.AppendLine($"\t\t/// <summary>Center of mass of each sprite in frame pixels: the point it is drawn and rotated around.</summary>");
            builder.AppendLine($"\t\tprivate static readonly Vector2[] SpriteOrigins = {{ {List(Sprites, sprite => Vector(sprite.DrawOrigin))} }};");
            builder.AppendLine($"\t\tprivate static Asset<Texture2D>[] {TexturesField};");
            builder.AppendLine($"\t\tprivate int {SpriteIndexField};");
            builder.AppendLine();

            builder.AppendLine($"\t\t// Physics from the workshop previewer ({(_rigidBodyMode ? "rigid body" : "simple")} mode).");
            AppendFloatMember(builder, "Gravity", MotionSettings.GravityParameter);
            AppendFloatMember(builder, "AirDrag", MotionSettings.AirDragParameter);
            builder.AppendLine($"\t\tprivate bool {InitializedField};");

            if (_rigidBodyMode)
            {
                AppendRigidBodyMembers(builder);
            }
            builder.AppendLine();
        }

        private void AppendRigidBodyMembers(StringBuilder builder)
        {
            builder.AppendLine($"\t\tprivate const float LaunchSpin = {GeneratedCodeFormat.Float(WorkshopValues.LaunchSpin)};");
            // Derived from automated values: computed members with RigidBodyPhysics' formulas (the same float operations).
            AppendDerivedMember(builder, "DragCoefficient", MotionSettings.AirDragParameter,
                GeneratedCodeFormat.Float(RigidBodyPhysics.DragCoefficient(WorkshopValues.AirDrag)),
                airDrag => $"MathHelper.Clamp(1f - {airDrag}, 0f, 1f) * {GeneratedCodeFormat.Float(RigidBodyPhysics.DragScale)}");
            AppendDerivedMember(builder, "SpinDamping", MotionSettings.StabilityParameter,
                GeneratedCodeFormat.Float(RigidBodyPhysics.SpinDamping(WorkshopValues.BodyStability)),
                stability => $"{GeneratedCodeFormat.Float(RigidBodyPhysics.BaseSpinDamping)} + MathHelper.Clamp({stability}, 0f, 1f) * {GeneratedCodeFormat.Float(RigidBodyPhysics.MaxStabilitySpinDamping)}");
            builder.AppendLine($"\t\tprivate const float TorqueScale = {GeneratedCodeFormat.Float(RigidBodyPhysics.TorqueScale)};");
            builder.AppendLine($"\t\tprivate const float MaxSpin = {GeneratedCodeFormat.Float(RigidBodyPhysics.MaxSpin)};");
            builder.AppendLine($"\t\tprivate const float MaxSpeedLossPerTick = {GeneratedCodeFormat.Float(RigidBodyPhysics.MaxSpeedLossPerTick)};");
            builder.AppendLine($"\t\tprivate const float MinAirflowSpeed = {GeneratedCodeFormat.Float(RigidBodyPhysics.MinAirflowSpeed)};");
            builder.AppendLine($"\t\t/// <summary>Per sprite: false = no readable shape, Simple physics (as in the previewer).</summary>");
            builder.AppendLine($"\t\tprivate static readonly bool[] SpriteUsesRigidBody = {{ {List(Sprites, sprite => sprite.Silhouette != null ? "true" : "false")} }};");
            if (GeneratedParameterValue.IsAutomated(Motion, MotionSettings.WeightParameter))
            {
                // Automated weight: the tables follow it, with RigidBodyPhysics.Mass / Inertia's formulas per sprite.
                string weight = GeneratedParameterValue.Float(Motion, MotionSettings.WeightParameter);
                string minWeight = GeneratedCodeFormat.Float(RigidBodyPhysics.MinWeight);
                builder.AppendLine($"\t\tprivate float[] BodyMasses => new float[] {{ {List(Sprites, sprite => sprite.Silhouette != null ? $"Math.Max({minWeight}, {weight}) * {Int(sprite.Silhouette.PixelCount)}" : GeneratedCodeFormat.Float(0f))} }};");
                builder.AppendLine($"\t\tprivate float[] BodyInertias => new float[] {{ {List(Sprites, sprite => sprite.Silhouette != null ? $"Math.Max({GeneratedCodeFormat.Float(RigidBodyPhysics.MinInertia)}, Math.Max({minWeight}, {weight}) * {GeneratedCodeFormat.Float(sprite.Silhouette.MomentOfInertia(RigidBodyCenterOfMass(sprite)))})" : GeneratedCodeFormat.Float(0f))} }};");
            }
            else
            {
                builder.AppendLine($"\t\tprivate static readonly float[] BodyMasses = {{ {List(Sprites, sprite => sprite.Silhouette != null ? GeneratedCodeFormat.Float(RigidBodyPhysics.Mass(sprite.Silhouette, WorkshopValues.BodyWeight)) : GeneratedCodeFormat.Float(0f))} }};");
                builder.AppendLine($"\t\tprivate static readonly float[] BodyInertias = {{ {List(Sprites, sprite => sprite.Silhouette != null ? GeneratedCodeFormat.Float(RigidBodyPhysics.Inertia(sprite.Silhouette, WorkshopValues.BodyWeight, RigidBodyCenterOfMass(sprite))) : GeneratedCodeFormat.Float(0f))} }};");
            }
            builder.AppendLine($"\t\t/// <summary>Per sprite: center of mass minus the center of the opaque area, in frame pixels.</summary>");
            builder.AppendLine($"\t\tprivate static readonly Vector2[] CenterOfMassOffsets = {{ {List(Sprites, sprite => Vector(sprite.Silhouette != null ? RigidBodyCenterOfMass(sprite) - sprite.Silhouette.AreaCentroid : Vector2.Zero))} }};");
            builder.AppendLine($"\t\t/// <summary>Per sprite: shadow width across the airflow, sampled every 2pi/{SpriteSilhouette.SampleCount} rad of flow angle.</summary>");
            builder.AppendLine("\t\tprivate static readonly float[][] ShadowWidths =");
            builder.AppendLine("\t\t{");
            foreach (ExportSprite sprite in Sprites)
            {
                builder.AppendLine($"\t\t\t{Table(sprite.Silhouette?.ShadowWidthSamples)},");
            }
            builder.AppendLine("\t\t};");
            builder.AppendLine($"\t\t/// <summary>Per sprite: where the middle of that shadow is, across the flow from the opaque area's center.</summary>");
            builder.AppendLine("\t\tprivate static readonly float[][] ShadowCenters =");
            builder.AppendLine("\t\t{");
            foreach (ExportSprite sprite in Sprites)
            {
                builder.AppendLine($"\t\t\t{Table(sprite.Silhouette?.ShadowCenterSamples)},");
            }
            builder.AppendLine("\t\t};");
            builder.AppendLine($"\t\tprivate float {SpinField};");
        }

        /// <summary>
        /// Requests every sprite texture once, the way ExampleMod's MinionBossPetProjectile caches its extra texture
        /// (ModContent.Request&lt;Texture2D&gt;(Texture + suffix) in Load), and clears them in Unload.
        /// Only with a readable own sprite: otherwise the default drawing is kept.
        /// </summary>
        public void AppendLoadUnload(StringBuilder builder)
        {
            if (!_plan.HasReadableOwnSprite)
                return;

            builder.AppendLine("\t\tpublic override void Load()");
            builder.AppendLine("\t\t{");
            builder.AppendLine($"\t\t\t{TexturesField} = new Asset<Texture2D>[SpriteTextureSuffixes.Length];");
            builder.AppendLine($"\t\t\tfor (int i = 0; i < {TexturesField}.Length; i++)");
            builder.AppendLine("\t\t\t{");
            builder.AppendLine($"\t\t\t\t{TexturesField}[i] = ModContent.Request<Texture2D>(Texture + SpriteTextureSuffixes[i]);");
            builder.AppendLine("\t\t\t}");
            builder.AppendLine("\t\t}");
            builder.AppendLine();
            builder.AppendLine("\t\tpublic override void Unload()");
            builder.AppendLine("\t\t{");
            builder.AppendLine($"\t\t\t{TexturesField} = null;");
            builder.AppendLine("\t\t}");
            builder.AppendLine();
        }

        /// <summary>Frame animation, once per tick (SimulatorProjectile.AdvanceAnimation), with the current sprite's frame count.</summary>
        public void AppendAnimation(StringBuilder builder)
        {
            if (!AnySpriteAnimated)
                return;

            builder.AppendLine($"\t\t\tif (++Projectile.frameCounter >= {Int(WorkshopValues.ProjectileFrameTicks)})");
            builder.AppendLine("\t\t\t{");
            builder.AppendLine("\t\t\t\tProjectile.frameCounter = 0;");
            builder.AppendLine($"\t\t\t\tProjectile.frame = (Projectile.frame + 1) % SpriteFrameCounts[{SpriteIndexField}];");
            builder.AppendLine("\t\t\t}");
            builder.AppendLine();
        }

        /// <summary>Launch orientation (and spin), once, like the SimulatorProjectile constructor.</summary>
        public void AppendAIStart(StringBuilder builder)
        {
            builder.AppendLine($"\t\t\tif (!{InitializedField})");
            builder.AppendLine("\t\t\t{");
            builder.AppendLine($"\t\t\t\t{InitializedField} = true;");
            builder.AppendLine($"\t\t\t\tProjectile.rotation = {WeaponCompiler.ProjectileVelocityVariable}.ToRotation() - SpriteFacings[{SpriteIndexField}];");
            if (_rigidBodyMode)
            {
                builder.AppendLine($"\t\t\t\t{SpinField} = LaunchSpin;");
            }
            builder.AppendLine("\t\t\t}");
            builder.AppendLine();
        }

        /// <summary>
        /// Motion pipeline stage 1 (BehaviorRunner.RunMotionPipeline calls IMotionBody.ApplyDefaultForces; previewer:
        /// SimulatorProjectile's implementation): when <paramref name="applyVariable"/> is
        /// true, Simple mode drags X only (the previewer keeps the falling speed out of the drag) and then adds gravity;
        /// rigid body runs the full step (drag, airflow torque, gravity). Gravity is tested against the
        /// MotionPipeline.GravityOnSlot field only when there is one (a block that changes the default forces).
        /// </summary>
        public void AppendDefaultForces(StringBuilder builder, string applyVariable)
        {
            string indent = "\t\t\t";
            if (_rigidBodyMode)
            {
                builder.AppendLine($"\t\t\tif (SpriteUsesRigidBody[{SpriteIndexField}])");
                builder.AppendLine("\t\t\t{");
                builder.AppendLine($"\t\t\t\tif ({applyVariable})");
                builder.AppendLine("\t\t\t\t{");
                builder.AppendLine($"\t\t\t\t\t{StepMethod}(applyLinear: true);");
                builder.AppendLine("\t\t\t\t}");
                builder.AppendLine("\t\t\t}");
                builder.AppendLine("\t\t\telse");
                builder.AppendLine("\t\t\t{");
                indent = "\t\t\t\t";
            }

            string velocity = WeaponCompiler.ProjectileVelocityVariable;
            builder.AppendLine($"{indent}if ({applyVariable})");
            builder.AppendLine($"{indent}{{");
            builder.AppendLine($"{indent}\t{velocity}.X *= AirDrag;");
            if (_gravityOnField == null)
            {
                builder.AppendLine($"{indent}\t{velocity}.Y += Gravity;");
            }
            else
            {
                builder.AppendLine($"{indent}\tif ({_gravityOnField})");
                builder.AppendLine($"{indent}\t{{");
                builder.AppendLine($"{indent}\t\t{velocity}.Y += Gravity;");
                builder.AppendLine($"{indent}\t}}");
            }
            builder.AppendLine($"{indent}}}");

            if (_rigidBodyMode)
            {
                builder.AppendLine("\t\t\t}");
            }
        }

        /// <summary>
        /// Motion pipeline stage 4 (end of BehaviorRunner.RunMotionPipeline: IMotionBody.ApplyRotation; previewer:
        /// SimulatorProjectile's implementation, and its CurrentAdjustedRotation): Simple
        /// mode faces the velocity, facing side first; a rigid body that got no default forces (<paramref name="applyVariable"/>
        /// false) still turns in the airflow. "The projectile stands still" stands in for the previewer's
        /// RotationFollowsMotion flag (only the Freeze block clears it, and it also zeroes the velocity).
        /// </summary>
        public void AppendRotation(StringBuilder builder, string applyVariable)
        {
            string velocity = WeaponCompiler.ProjectileVelocityVariable;
            string indent = "\t\t\t";
            if (_rigidBodyMode)
            {
                builder.AppendLine($"\t\t\tif (SpriteUsesRigidBody[{SpriteIndexField}])");
                builder.AppendLine("\t\t\t{");
                builder.AppendLine($"\t\t\t\tif (!{applyVariable} && {velocity} != Vector2.Zero)");
                builder.AppendLine("\t\t\t\t{");
                builder.AppendLine($"\t\t\t\t\t{StepMethod}(applyLinear: false);");
                builder.AppendLine("\t\t\t\t}");
                builder.AppendLine("\t\t\t}");
                builder.AppendLine("\t\t\telse");
                builder.AppendLine("\t\t\t{");
                indent = "\t\t\t\t";
            }

            builder.AppendLine($"{indent}if ({velocity} != Vector2.Zero)");
            builder.AppendLine($"{indent}{{");
            builder.AppendLine($"{indent}\tProjectile.rotation = {velocity}.ToRotation() - SpriteFacings[{SpriteIndexField}];");
            builder.AppendLine($"{indent}}}");

            if (_rigidBodyMode)
            {
                builder.AppendLine("\t\t\t}");
            }
        }

        /// <summary>SetSprite (with transforms), the rigid-body step and table lookup (rigid body mode).</summary>
        public void AppendHelperMethods(StringBuilder builder)
        {
            if (HasTransforms)
            {
                AppendLines(builder, new[]
                {
                    "",
                    "/// <summary>Transform Block: switch to another sprite (SimulatorProjectile.SwitchSprite). The animation",
                    "/// restarts and the hitbox takes the new sprite's size, keeping its center (Projectile.Resize).</summary>",
                    $"private void {SetSpriteMethod}(int index)",
                    "{",
                    $"\t{SpriteIndexField} = index;",
                    "\tProjectile.frame = 0;",
                    "\tProjectile.frameCounter = 0;",
                    "\tProjectile.Resize(SpriteHitboxWidths[index], SpriteHitboxHeights[index]);",
                    "}",
                });
            }

            if (!_rigidBodyMode)
                return;

            AppendLines(builder, new[]
            {
                "",
                "/// <summary>One tick of the workshop's rigid-body flight model (RigidBodyPhysics.Step) for the current sprite.</summary>",
                $"private void {StepMethod}(bool applyLinear)",
                "{",
                "\tVector2 velocity = Projectile.velocity;",
                "\tfloat angle = Projectile.rotation;",
                "\tfloat speed = velocity.Length();",
                "\tif (speed > MinAirflowSpeed)",
                "\t{",
                "\t\tVector2 direction = velocity / speed;",
                "\t\tfloat flowAngle = MathF.Atan2(direction.Y, direction.X) - angle;",
                "\t\tVector2 across = new Vector2(-MathF.Sin(flowAngle), MathF.Cos(flowAngle));",
                $"\t\tfloat dragForce = DragCoefficient * SampleTable(ShadowWidths[{SpriteIndexField}], flowAngle) * speed * speed;",
                "\t\tif (applyLinear)",
                "\t\t{",
                $"\t\t\tfloat speedLoss = Math.Min(dragForce / BodyMasses[{SpriteIndexField}], speed * MaxSpeedLossPerTick);",
                "\t\t\tvelocity -= direction * speedLoss;",
                "\t\t}",
                "",
                $"\t\tfloat arm = SampleTable(ShadowCenters[{SpriteIndexField}], flowAngle) - Vector2.Dot(CenterOfMassOffsets[{SpriteIndexField}], across);",
                $"\t\t{SpinField} += TorqueScale * arm * dragForce / BodyInertias[{SpriteIndexField}];",
                "\t}",
                "",
                $"\t{SpinField} = MathHelper.Clamp({SpinField} * (1f - SpinDamping), -MaxSpin, MaxSpin);",
                $"\tProjectile.rotation = MathHelper.WrapAngle(angle + {SpinField});",
                _gravityOnField == null ? "\tif (applyLinear)" : $"\tif (applyLinear && {_gravityOnField})",
                "\t{",
                "\t\tvelocity.Y += Gravity;",
                "\t}",
                "\tProjectile.velocity = velocity;",
                "}",
                "",
                "/// <summary>Linear interpolation in a circular table of samples over a full turn (SpriteSilhouette.Lerp).</summary>",
                "private static float SampleTable(float[] table, float angle)",
                "{",
                "\tfloat position = MathHelper.WrapAngle(angle) / MathHelper.TwoPi * table.Length;",
                "\tif (position < 0f)",
                "\t{",
                "\t\tposition += table.Length;",
                "\t}",
                "\tint lower = (int)position % table.Length;",
                "\tint upper = (lower + 1) % table.Length;",
                "\treturn MathHelper.Lerp(table[lower], table[upper], position - MathF.Floor(position));",
                "}",
            });
        }

        /// <summary>
        /// PreDraw that draws the current sprite's current frame rotated around its center of mass, placed on the
        /// hitbox center, the way the previewer draws it (PlayerPreviewer.DrawProjectile with
        /// SimulatorProjectile.DrawOrigin). Body from ExampleMod's ExampleAdvancedAnimatedProjectile. Nothing is
        /// written without a readable own sprite (default drawing).
        /// </summary>
        public void AppendPreDraw(StringBuilder builder)
        {
            if (!_plan.HasReadableOwnSprite)
                return;

            AppendLines(builder, new[]
            {
                "",
                GeneratedCodeConstants.ModProjectilePreDrawSignature,
                "{",
                $"\tTexture2D texture = {TexturesField}[{SpriteIndexField}].Value;",
                $"\tint frameHeight = texture.Height / SpriteFrameCounts[{SpriteIndexField}];",
                "\tRectangle sourceRectangle = new Rectangle(0, frameHeight * Projectile.frame, texture.Width, frameHeight);",
                "\tMain.EntitySpriteDraw(texture, Projectile.Center - Main.screenPosition + new Vector2(0f, Projectile.gfxOffY),",
                $"\t\tsourceRectangle, Projectile.GetAlpha(lightColor), Projectile.rotation, SpriteOrigins[{SpriteIndexField}], Projectile.scale, SpriteEffects.None, 0);",
                "\treturn false;",
                "}",
            });
        }

        /// <summary>Whether a placed Transform Block's facing follows an automation lane (SpriteFacings is then per projectile).</summary>
        private static bool AnyTransformFacingAutomated =>
            WorkshopValues.Behavior.Nodes.OfType<Behavior.ActionNode>().Any(node => node.Action is ActionBlocks.Blocks.TransformBlock transform && transform.FacingAutomatedInCode);

        /// <summary>The Motion panel's values (automatable: their members follow a lane when one is bound).</summary>
        private static ParameterSet Motion => WorkshopValues.Motion.Settings;

        /// <summary><c>private const float {name} = 0.1f;</c>, or, automated, <c>private float {name} => {name}Automation0(...);</c> (same name, so its uses don't change).</summary>
        private static void AppendFloatMember(StringBuilder builder, string name, FloatParameter parameter)
        {
            string value = GeneratedParameterValue.Float(Motion, parameter);
            builder.AppendLine(GeneratedParameterValue.IsAutomated(Motion, parameter)
                ? $"\t\tprivate float {name} => {value};"
                : $"\t\tprivate const float {name} = {value};");
        }

        /// <summary>A constant derived from a parameter (<paramref name="literal"/>), or, automated, a computed member (<paramref name="derived"/> of the lane's call).</summary>
        private static void AppendDerivedMember(StringBuilder builder, string name, FloatParameter parameter, string literal, Func<string, string> derived)
        {
            string value = GeneratedParameterValue.Value(Motion, parameter, literal, derived);
            builder.AppendLine(GeneratedParameterValue.IsAutomated(Motion, parameter)
                ? $"\t\tprivate float {name} => {value};"
                : $"\t\tprivate const float {name} = {value};");
        }

        /// <summary>Center of mass in silhouette frame pixels, as SimulatorProjectile.StepRigidBody computes it.</summary>
        private static Vector2 RigidBodyCenterOfMass(ExportSprite sprite) =>
            sprite.Sprite.CenterOfMass * new Vector2(sprite.Silhouette.FrameWidth, sprite.Silhouette.FrameHeight);

        private static void AppendLines(StringBuilder builder, IEnumerable<string> lines)
        {
            foreach (string line in lines)
            {
                builder.AppendLine(line.Length == 0 ? string.Empty : "\t\t" + line);
            }
        }

        private static string List<T>(IEnumerable<T> items, Func<T, string> format) => string.Join(", ", items.Select(format));

        private static string Int(int value) => value.ToString(CultureInfo.InvariantCulture);

        private static string Vector(Vector2 value) =>
            $"new Vector2({GeneratedCodeFormat.Float(value.X)}, {GeneratedCodeFormat.Float(value.Y)})";

        private static string Table(IReadOnlyList<float> samples) =>
            samples == null ? "null" : $"new float[] {{ {string.Join(", ", samples.Select(GeneratedCodeFormat.Float))} }}";
    }
}
