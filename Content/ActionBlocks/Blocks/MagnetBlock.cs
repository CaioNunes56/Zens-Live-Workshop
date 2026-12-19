using Microsoft.Xna.Framework;
using System.Collections.Generic;
using System.Text;
using ZensLiveWorkshop.Content.Behavior;
using ZensLiveWorkshop.Content.Behavior.Motion;
using ZensLiveWorkshop.Content.Behavior.Targets;
using ZensLiveWorkshop.Content.CodeGeneration;
using ZensLiveWorkshop.Content.Parameters;
using ZensLiveWorkshop.Content.State;

namespace ZensLiveWorkshop.Content.ActionBlocks.Blocks
{
    /// <summary>
    /// Pulls the projectile towards a target (or pushes it away) while it flies: every tick of its window, when the target
    /// is closer than <see cref="Range"/>, the velocity gains <see cref="Strength"/> pixels per tick towards it (away from
    /// it with <see cref="Repel"/>). Unlike Homing (which turns and keeps the speed) it accelerates, so it overshoots and
    /// swings like a spring; several Magnets and gravity add up.
    /// <para>Stage <see cref="MotionStage.Steering"/>, never replacing the default forces (always additive). The target
    /// comes from <see cref="TargetSelector"/> (owner, nearest enemy within the range, cursor).</para>
    /// </summary>
    internal class MagnetBlock : TimedActionBlock
    {
        /// <summary>What pulls it. Member names = TargetKind's (the stored values): never rename one.</summary>
        public enum MagnetTarget
        {
            Owner,
            NearestEnemy,
            Cursor,
        }

        private const float DefaultStartTime = 0.3f;
        private const float DefaultDuration = 3f;
        private const float TargetOptionWidth = 130f;

        private static readonly OptionParameter<MagnetTarget> TargetParameter =
            new("Target", "Pulled towards", MagnetTarget.Owner, "Owner", "Nearest enemy", "Cursor")
            {
                OptionWidth = TargetOptionWidth,
                OptionDescriptions = new[]
                {
                    "Your centre, following you while you move.",
                    "The nearest enemy within the range. Needs an enemy: not shown in the menu previewer, test it in the arena.",
                    "Your cursor, wherever it is.",
                },
            };

        /// <summary>Pixels per tick added to the velocity every tick (an acceleration).</summary>
        private static readonly FloatParameter StrengthParameter =
            new("Strength", "Pull (pixels per tick, each tick)", defaultValue: 0.5f, min: 0.1f, max: 3f) { StoredDecimals = 1, DisplayDecimals = 1 };

        private static readonly BoolParameter RepelParameter = new("Repel", "Push away instead", defaultValue: false);

        private static readonly FloatParameter RangeParameter =
            new("Range", "Works within (pixels)", defaultValue: 300f, min: 50f, max: 2000f) { StoredDecimals = 0, DisplayDecimals = 0 };

        private static readonly Parameter[] Declared = { TargetParameter, StrengthParameter, RepelParameter, RangeParameter };

        public override string InfoTag => "Pulls the projectile towards a target (or pushes it away) while it flies. Several pulls and gravity add up.";

        public override string BlockName => "Magnet Block";

        public override BlockGroup Group => BlockGroup.Motion;

        /// <summary>Adds to the velocity every tick of its window, after the default forces: a steering block.</summary>
        public override MotionStage MotionStage => MotionStage.Steering;

        /// <summary>Always additive: gravity and drag keep acting.</summary>
        public override bool ReplacesDefaultForces => false;

        protected override IReadOnlyList<Parameter> DeclaredParameters => Declared;

        public override IReadOnlyList<StateSlot> StateSlots => TargetSelector.SlotsFor(Kind);

        public override IEnumerable<GeneratedHelper> RequiredHelpers => TargetSelector.HelpersFor(Kind);

        public MagnetTarget Target
        {
            get => Settings.Get(TargetParameter);
            set => Settings.Set(TargetParameter, value);
        }

        public float Strength
        {
            get => Settings.Get(StrengthParameter);
            set => Settings.Set(StrengthParameter, value);
        }

        public bool Repel
        {
            get => Settings.Get(RepelParameter);
            set => Settings.Set(RepelParameter, value);
        }

        public float Range
        {
            get => Settings.Get(RangeParameter);
            set => Settings.Set(RangeParameter, value);
        }

        private TargetKind Kind => Target switch
        {
            MagnetTarget.NearestEnemy => TargetKind.NearestEnemy,
            MagnetTarget.Cursor => TargetKind.Cursor,
            _ => TargetKind.Owner,
        };

        /// <summary>The acceleration with its sign (negative = away): one float, written into the generated code as a literal.</summary>
        public float SignedStrength => Repel ? -Strength : Strength;

        public override void SetStaticDefaults()
        {
            base.SetStaticDefaults();
            StartTime = DefaultStartTime;
            Duration = DefaultDuration;
        }

        public override void ExecuteBehavior(IBehaviorProjectile projectile)
        {
            // The nearest enemy is looked for within the range; a pull never needs a line of sight.
            if (!TargetSelector.TryResolve(projectile, this, Kind, Range, needsLineOfSight: false, out Vector2 targetPoint))
                return;

            Vector2 toTarget = targetPoint - projectile.Center;
            float distance = toTarget.Length();
            if (distance > 0f && distance <= Range)
            {
                projectile.Velocity += toTarget / distance * SignedStrength;
            }
        }

        public override string ToString()
        {
            string velocity = WeaponCompiler.ProjectileVelocityVariable;
            const string Indent4 = "\t\t\t\t";
            const string Indent5 = "\t\t\t\t\t";
            string range = Code(RangeParameter);

            StringBuilder builder = new StringBuilder();
            builder.Append(TimelineWindowGuard);
            builder.Append("\t\t\t{\n");
            builder.Append($"{Indent4}// {BlockName}: {(Repel ? "pushed away from" : "pulled towards")} {TargetDescription()} within {CommentValue(RangeParameter, range)} px\n");
            builder.Append(GeneratedCodeFormat.Indent(TargetSelector.Statements(this, Kind, range, needsLineOfSight: false)));
            builder.Append($"{Indent4}Vector2 toMagnet = {TargetSelector.TargetPointVariable} - {GeneratedCodeConstants.ProjectileCenter};\n");
            builder.Append($"{Indent4}float magnetDistance = toMagnet.Length();\n");
            builder.Append($"{Indent4}if ({TargetSelector.HasTargetVariable} && magnetDistance > 0f && magnetDistance <= {range})\n");
            builder.Append($"{Indent4}{{\n");
            builder.Append($"{Indent5}{velocity} += toMagnet / magnetDistance * {Code(StrengthParameter, GeneratedCodeFormat.Float(SignedStrength), strength => Repel ? $"-{strength}" : strength)};\n");
            builder.Append($"{Indent4}}}\n");
            builder.Append("\t\t\t}\n");
            return builder.ToString();
        }

        private string TargetDescription() => Kind switch
        {
            TargetKind.NearestEnemy => "the nearest enemy",
            TargetKind.Cursor => "the owner's cursor",
            _ => "the owner",
        };
    }
}
