using Microsoft.Xna.Framework;
using System.Collections.Generic;
using System.Text;
using Terraria;
using ZensLiveWorkshop.Content.Behavior;
using ZensLiveWorkshop.Content.Behavior.Motion;
using ZensLiveWorkshop.Content.Behavior.Targets;
using ZensLiveWorkshop.Content.CodeGeneration;
using ZensLiveWorkshop.Content.Parameters;
using ZensLiveWorkshop.Content.State;

namespace ZensLiveWorkshop.Content.ActionBlocks.Blocks
{
    /// <summary>
    /// Turns towards the nearest enemy while it flies: every tick of its window the velocity's
    /// direction turns at most <see cref="TurnDegrees"/> towards the target and keeps its speed (ExampleMod's
    /// ExampleHomingProjectile: <c>velocity.ToRotation().AngleTowards(angleToTarget, radians).ToRotationVector2() * speed</c>).
    /// No target (none in range, none in sight) = the velocity is left alone.
    /// <para>Stage <see cref="MotionStage.Steering"/>: after gravity and drag, so a homing arrow still drops, unless
    /// "Flies on its own" (<see cref="ReplacesDefaultForces"/> reads that setting). The target comes from
    /// <see cref="TargetSelector"/> (the nearest enemy, looked up again every tick). Can't be shown in the menu previewer
    /// (no NPCs): its description says so. Its Cursor target was dropped on 2026-11-13 (a fixed turn rate orbits the
    /// cursor): following the cursor is FollowCursorBlock's job.</para>
    /// </summary>
    internal class HomingBlock : TimedActionBlock
    {
        private const float DefaultStartTime = 0.2f;
        private const float DefaultDuration = 3f;
        private static readonly FloatParameter TurnDegreesParameter =
            new("TurnDegrees", "Turn speed (degrees per tick)", defaultValue: 3f, min: 0.5f, max: 30f) { StoredDecimals = 1, DisplayDecimals = 1 };

        private static readonly FloatParameter RangeParameter =
            new("Range", "Sees enemies within (pixels)", defaultValue: 400f, min: 50f, max: 2000f)
            {
                StoredDecimals = 0,
                DisplayDecimals = 0,
            };

        private static readonly BoolParameter NeedsLineOfSightParameter =
            new("NeedsLineOfSight", "Not through walls", defaultValue: true);

        private static readonly BoolParameter IgnoreGravityParameter =
            new("IgnoreGravity", "Flies on its own (no gravity or drag)", defaultValue: false);

        private static readonly Parameter[] Declared =
        {
            TurnDegreesParameter, RangeParameter, NeedsLineOfSightParameter, IgnoreGravityParameter,
        };

        public override string InfoTag => "Turns towards the nearest enemy while it flies. Keeps its speed. Needs an enemy: not shown in the menu previewer, test it in the arena.";

        public override string BlockName => "Homing Block";

        public override BlockGroup Group => BlockGroup.Motion;

        /// <summary>Turns the velocity every tick of its window, after the default forces: a steering block.</summary>
        public override MotionStage MotionStage => MotionStage.Steering;

        /// <summary>The "Flies on its own" setting: no gravity or drag while it runs (asked on every use, so it follows the setting).</summary>
        public override bool ReplacesDefaultForces => IgnoreGravity;

        protected override IReadOnlyList<Parameter> DeclaredParameters => Declared;

        public override IEnumerable<GeneratedHelper> RequiredHelpers => TargetSelector.HelpersFor(Kind);

        public float TurnDegrees
        {
            get => Settings.Get(TurnDegreesParameter);
            set => Settings.Set(TurnDegreesParameter, value);
        }

        public float Range
        {
            get => Settings.Get(RangeParameter);
            set => Settings.Set(RangeParameter, value);
        }

        public bool NeedsLineOfSight
        {
            get => Settings.Get(NeedsLineOfSightParameter);
            set => Settings.Set(NeedsLineOfSightParameter, value);
        }

        public bool IgnoreGravity
        {
            get => Settings.Get(IgnoreGravityParameter);
            set => Settings.Set(IgnoreGravityParameter, value);
        }

        /// <summary>Always the nearest enemy (no target option since 2026-11-13).</summary>
        private const TargetKind Kind = TargetKind.NearestEnemy;

        /// <summary>The most it turns per tick, radians: one float, written into the generated code as a literal.</summary>
        public float TurnRadians => MathHelper.ToRadians(TurnDegrees);

        public override void SetStaticDefaults()
        {
            base.SetStaticDefaults();
            StartTime = DefaultStartTime;
            Duration = DefaultDuration;
        }

        public override void ExecuteBehavior(IBehaviorProjectile projectile)
        {
            if (!TargetSelector.TryResolve(projectile, this, Kind, Range, NeedsLineOfSight, out Vector2 targetPoint))
                return;

            float speed = projectile.Velocity.Length();
            if (speed > 0f)
            {
                float targetAngle = projectile.Center.AngleTo(targetPoint);
                projectile.Velocity = projectile.Velocity.ToRotation().AngleTowards(targetAngle, TurnRadians).ToRotationVector2() * speed;
            }
        }

        public override string ToString()
        {
            string velocity = WeaponCompiler.ProjectileVelocityVariable;
            const string Indent4 = "\t\t\t\t";
            const string Indent5 = "\t\t\t\t\t";

            StringBuilder builder = new StringBuilder();
            builder.Append(TimelineWindowGuard);
            builder.Append("\t\t\t{\n");
            builder.Append($"{Indent4}// {BlockName}: turn towards the nearest enemy, keeping the speed\n");
            builder.Append(GeneratedCodeFormat.Indent(TargetSelector.Statements(this, Kind, Code(RangeParameter), NeedsLineOfSight)));
            builder.Append($"{Indent4}float homingSpeed = {velocity}.Length();\n");
            builder.Append($"{Indent4}if ({TargetSelector.HasTargetVariable} && homingSpeed > 0f)\n");
            builder.Append($"{Indent4}{{\n");
            builder.Append($"{Indent5}float targetAngle = {GeneratedCodeConstants.ProjectileCenter}.AngleTo({TargetSelector.TargetPointVariable});\n");
            builder.Append($"{Indent5}{velocity} = {velocity}.ToRotation().AngleTowards(targetAngle, {Code(TurnDegreesParameter, GeneratedCodeFormat.Float(TurnRadians), degrees => $"MathHelper.ToRadians({degrees})")}).ToRotationVector2() * homingSpeed;\n");
            builder.Append($"{Indent4}}}\n");
            builder.Append("\t\t\t}\n");
            return builder.ToString();
        }
    }
}
