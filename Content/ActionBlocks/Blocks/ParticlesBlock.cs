using Microsoft.Xna.Framework;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using Terraria;
using Terraria.ID;
using ZensLiveWorkshop.Content.Behavior;
using ZensLiveWorkshop.Content.CodeGeneration;
using ZensLiveWorkshop.Content.Parameters;

namespace ZensLiveWorkshop.Content.ActionBlocks.Blocks
{
    /// <summary>
    /// A burst of vanilla particles (dust) at the projectile's centre. A continuous trail is a Repeat node in front of it.
    /// Every particle flies off at a random angle inside the spread (around the chosen aim, or all around at 360 degrees)
    /// and a random speed between <see cref="MinSpeedFraction"/> and 1 times <see cref="Speed"/>: the random numbers come
    /// from Main.rand on every side, so the particles (visual only) are the one thing the three sides don't do identically;
    /// the projectile itself is never touched (stage None).
    /// <para>Menu previewer: an approximation drawn from the vanilla dust sheet (Previewer.PreviewEffects; vanilla only
    /// updates dust in a world). Arena: the real dust (Projectiles.RealWorld). Generated: the same loop with
    /// <c>Dust.NewDustPerfect</c> and <c>dust.noGravity</c>, inside <c>if (!Main.dedServ)</c>.</para>
    /// <para>Multiplayer: dust is local to each machine; AI, OnTileCollide and OnKill run everywhere, so everyone sees it.
    /// From On hit NPC only the owner sees it (OnHitNPC runs on the owner only; noted, not solved).</para>
    /// </summary>
    internal class ParticlesBlock : InstantActionBlock
    {
        /// <summary>
        /// The offered particles. The member names are the <c>DustID</c> field names written into the generated code (each
        /// checked in tModLoader.dll, all used in ExampleMod) and the stored values: never rename one. Add a name only after
        /// checking it exists in DustID.
        /// </summary>
        public enum ParticleKind
        {
            Torch,
            Smoke,
            Stone,
            Electric,
            MagicMirror,
            Pixie,
            BlueFlare,
            Snow,
            Glass,
            Firework_Red,
        }

        /// <summary>Where a burst narrower than a full circle points. Stored by name: never rename a member.</summary>
        public enum ParticleAim
        {
            AlongFlight,
            AgainstFlight,
            Up,
        }

        private const float DefaultStartTime = 0.5f;
        private const float FullCircleDegrees = 360f;
        /// <summary>The slowest particle flies at this fraction of the speed setting (the fastest at the full speed).</summary>
        private const float MinSpeedFraction = 0.5f;
        /// <summary>Half of a spread lies on each side of the aim: a random number in [0, 1) minus this, times the spread.</summary>
        private const float SpreadCentre = 0.5f;
        private const float ParticleDropdownWidth = 160f;
        private const float AimOptionWidth = 125f;
        /// <summary>Straight up, Y down (radians).</summary>
        private const float UpAngle = -MathHelper.PiOver2;

        private static readonly OptionParameter<ParticleKind> DustParameter =
            new("Dust", "Particle", ParticleKind.Torch,
                "Torch", "Smoke", "Stone", "Electric", "Magic mirror", "Pixie", "Blue flare", "Snow", "Glass", "Red firework")
            {
                Presentation = OptionPresentation.Dropdown,
                OptionWidth = ParticleDropdownWidth,
            };

        private static readonly IntParameter CountParameter = new("Count", "Amount", defaultValue: 10, min: 1, max: 50);

        /// <summary>The fastest particle's speed, pixels per tick.</summary>
        private static readonly FloatParameter SpeedParameter =
            new("Speed", "Speed", defaultValue: 3f, min: 0f, max: 12f) { StoredDecimals = 1, DisplayDecimals = 1 };

        // Spread before Aim: Aim's visibility rule reads it (static fields initialize in order).
        private static readonly FloatParameter SpreadDegreesParameter =
            new("SpreadDegrees", "Spread (degrees)", defaultValue: FullCircleDegrees, min: 0f, max: FullCircleDegrees)
            {
                StoredDecimals = 0,
                DisplayDecimals = 0,
            };

        private static readonly OptionParameter<ParticleAim> DirectionParameter =
            new("Direction", "Aim", ParticleAim.AlongFlight, "Along its flight", "Against its flight", "Up")
            {
                OptionWidth = AimOptionWidth,
                VisibleWhen = values => values.Get(SpreadDegreesParameter) < FullCircleDegrees,
            };

        private static readonly FloatParameter ScaleParameter =
            new("Scale", "Size", defaultValue: 1f, min: 0.5f, max: 3f) { StoredDecimals = 1, DisplayDecimals = 1 };

        private static readonly BoolParameter FloatsParameter = new("Floats", "No gravity", defaultValue: false);

        private static readonly Parameter[] Declared =
        {
            DustParameter, CountParameter, SpeedParameter, SpreadDegreesParameter, DirectionParameter, ScaleParameter, FloatsParameter,
        };

        private static readonly GraphEventType[] Events =
        {
            GraphEventType.Spawn,
            GraphEventType.TileImpact,
            GraphEventType.HitNPC,
            GraphEventType.Death,
        };

        private static readonly string[] Usings = { GeneratedCodeConstants.TerrariaIdNamespace };

        public override string InfoTag => "A burst of particles. Put a Repeat in front of it for a trail.";

        public override string BlockName => "Particles Block";

        public override BlockGroup Group => BlockGroup.Effects;

        /// <summary>Makes sense on every event (a puff at a time, on impact, on hit, on death).</summary>
        public override IReadOnlyList<GraphEventType> SupportedEvents => Events;

        public override IEnumerable<string> RequiredUsings => Usings;

        protected override IReadOnlyList<Parameter> DeclaredParameters => Declared;

        public ParticleKind Dust
        {
            get => Settings.Get(DustParameter);
            set => Settings.Set(DustParameter, value);
        }

        public int Count
        {
            get => Settings.Get(CountParameter);
            set => Settings.Set(CountParameter, value);
        }

        public float Speed
        {
            get => Settings.Get(SpeedParameter);
            set => Settings.Set(SpeedParameter, value);
        }

        public float SpreadDegrees
        {
            get => Settings.Get(SpreadDegreesParameter);
            set => Settings.Set(SpreadDegreesParameter, value);
        }

        public ParticleAim Direction
        {
            get => Settings.Get(DirectionParameter);
            set => Settings.Set(DirectionParameter, value);
        }

        public float Scale
        {
            get => Settings.Get(ScaleParameter);
            set => Settings.Set(ScaleParameter, value);
        }

        public bool Floats
        {
            get => Settings.Get(FloatsParameter);
            set => Settings.Set(FloatsParameter, value);
        }

        private bool IsFullCircle => SpreadDegrees >= FullCircleDegrees;

        private float SpreadRadians => MathHelper.ToRadians(SpreadDegrees);

        public override void SetStaticDefaults()
        {
            base.SetStaticDefaults();
            StartTime = DefaultStartTime;
        }

        public override void ExecuteBehavior(IBehaviorProjectile projectile)
        {
            int dustType = DustType(Dust);
            float baseAngle = AimAngle(projectile.Velocity);
            for (int i = 0; i < Count; i++)
            {
                float angle = IsFullCircle
                    ? Main.rand.NextFloat() * MathHelper.TwoPi
                    : baseAngle + (Main.rand.NextFloat() - SpreadCentre) * SpreadRadians;
                Vector2 velocity = angle.ToRotationVector2() * (Speed * Main.rand.NextFloat(MinSpeedFraction, 1f));
                projectile.World.SpawnDust(projectile.Center, dustType, velocity, Scale, Floats);
            }
        }

        /// <summary>The direction a narrow burst points (radians, Y down); unused for a full circle.</summary>
        private float AimAngle(Vector2 velocity)
        {
            switch (Direction)
            {
                case ParticleAim.AgainstFlight:
                    return velocity.ToRotation() + MathHelper.Pi;
                case ParticleAim.Up:
                    return UpAngle;
                case ParticleAim.AlongFlight:
                default:
                    return velocity.ToRotation();
            }
        }

        /// <summary>The generated twin of <see cref="AimAngle"/>.</summary>
        private string AimAngleExpression()
        {
            string velocity = WeaponCompiler.ProjectileVelocityVariable;
            switch (Direction)
            {
                case ParticleAim.AgainstFlight:
                    return $"{velocity}.ToRotation() + MathHelper.Pi";
                case ParticleAim.Up:
                    return GeneratedCodeFormat.Float(UpAngle);
                case ParticleAim.AlongFlight:
                default:
                    return $"{velocity}.ToRotation()";
            }
        }

        /// <summary>The DustID constant of an offered particle (the enum member names are the DustID field names).</summary>
        private static int DustType(ParticleKind kind)
        {
            switch (kind)
            {
                case ParticleKind.Smoke: return DustID.Smoke;
                case ParticleKind.Stone: return DustID.Stone;
                case ParticleKind.Electric: return DustID.Electric;
                case ParticleKind.MagicMirror: return DustID.MagicMirror;
                case ParticleKind.Pixie: return DustID.Pixie;
                case ParticleKind.BlueFlare: return DustID.BlueFlare;
                case ParticleKind.Snow: return DustID.Snow;
                case ParticleKind.Glass: return DustID.Glass;
                case ParticleKind.Firework_Red: return DustID.Firework_Red;
                case ParticleKind.Torch:
                default: return DustID.Torch;
            }
        }

        protected override string ActionStatements()
        {
            const string Indent3 = "\t\t\t";
            const string Indent4 = "\t\t\t\t";
            const string Indent5 = "\t\t\t\t\t";
            string count = Code(CountParameter);
            string dustType = $"{GeneratedCodeConstants.DustIdClass}.{Enum.GetName(Dust)}";

            StringBuilder builder = new StringBuilder();
            builder.Append($"{Indent3}// {BlockName}: {CommentValue(CountParameter, count)} particles (none on a dedicated server: no graphics)\n");
            builder.Append($"{Indent3}if (!{GeneratedCodeConstants.MainDedicatedServer})\n");
            builder.Append($"{Indent3}{{\n");
            // An automated spread: the general form, full circle or not decided at run time (IsFullCircle, SpreadRadians).
            bool spreadAutomated = IsAutomatedInCode(SpreadDegreesParameter);
            if (spreadAutomated)
            {
                builder.Append($"{Indent4}float particleSpread = {Code(SpreadDegreesParameter)};\n");
            }
            if (!IsFullCircle || spreadAutomated)
            {
                builder.Append($"{Indent4}float particleBaseAngle = {AimAngleExpression()};\n");
            }
            builder.Append($"{Indent4}for (int particleIndex = 0; particleIndex < {count}; particleIndex++)\n");
            builder.Append($"{Indent4}{{\n");
            string angle = spreadAutomated
                ? $"particleSpread >= {GeneratedCodeFormat.Float(FullCircleDegrees)} ? Main.rand.NextFloat() * MathHelper.TwoPi : particleBaseAngle + (Main.rand.NextFloat() - {GeneratedCodeFormat.Float(SpreadCentre)}) * MathHelper.ToRadians(particleSpread)"
                : IsFullCircle
                ? "Main.rand.NextFloat() * MathHelper.TwoPi"
                : $"particleBaseAngle + (Main.rand.NextFloat() - {GeneratedCodeFormat.Float(SpreadCentre)}) * {GeneratedCodeFormat.Float(SpreadRadians)}";
            builder.Append($"{Indent5}float particleAngle = {angle};\n");
            builder.Append($"{Indent5}Vector2 particleVelocity = particleAngle.ToRotationVector2() * ({Code(SpeedParameter)} * Main.rand.NextFloat({GeneratedCodeFormat.Float(MinSpeedFraction)}, 1f));\n");
            builder.Append($"{Indent5}Dust particleDust = {GeneratedCodeConstants.DustNewDustPerfect}({GeneratedCodeConstants.ProjectileCenter}, {dustType}, particleVelocity, 0, default, {Code(ScaleParameter)});\n");
            if (Floats)
            {
                builder.Append($"{Indent5}particleDust.{GeneratedCodeConstants.DustNoGravityField} = true;\n");
            }
            builder.Append($"{Indent4}}}\n");
            builder.Append($"{Indent3}}}\n");
            return builder.ToString();
        }
    }
}
