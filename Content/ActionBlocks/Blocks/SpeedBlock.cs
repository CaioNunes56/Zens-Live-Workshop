using Microsoft.Xna.Framework;
using System.Collections.Generic;
using ZensLiveWorkshop.Content.CodeGeneration;
using ZensLiveWorkshop.Content.Behavior;
using ZensLiveWorkshop.Content.Behavior.Motion;
using ZensLiveWorkshop.Content.Parameters;

namespace ZensLiveWorkshop.Content.ActionBlocks.Blocks
{
    /// <summary>
    /// Changes the projectile's speed once, at <see cref="ActionBlock.StartTime"/>:
    /// either sets a new velocity (speed + direction) or scales the current velocity.
    /// ExecuteBehavior (previewer) and ToString (generated code) read the same fields.
    /// </summary>
    internal class SpeedBlock : InstantActionBlock
    {
        public enum SpeedMode
        {
            SetVelocity,
            ScaleCurrent,
        }

        // Mode comes first: the visibility rules below refer to it (static fields are initialized in order).
        private static readonly OptionParameter<SpeedMode> ModeParameter =
            new("Mode", "Mode", SpeedMode.SetVelocity, "Set velocity", "Scale current speed") { OptionWidth = 170f };

        // Defaults reproduce the original block: velocity = (8, 0).
        /// <summary>Set-velocity mode: speed in pixels per tick.</summary>
        private static readonly FloatParameter SpeedParameter = new("Speed", "Speed", defaultValue: 8f, min: 0f, max: 30f)
        {
            StoredDecimals = 4,
            VisibleWhen = ModeParameter.IsAnyOf(SpeedMode.SetVelocity),
        };

        /// <summary>Set-velocity mode: direction as the user sees it (CircularSlider): 0 = right, counter-clockwise.</summary>
        private static readonly DirectionParameter DirectionRadiansParameter = new("DirectionRadians", "Direction", defaultRadians: 0f)
        {
            VisibleWhen = ModeParameter.IsAnyOf(SpeedMode.SetVelocity),
        };

        /// <summary>Scale mode: the current velocity is multiplied by this.</summary>
        private static readonly FloatParameter SpeedMultiplierParameter = new("SpeedMultiplier", "Multiplier", defaultValue: 2f, min: 0f, max: 5f)
        {
            StoredDecimals = 4,
            VisibleWhen = ModeParameter.IsAnyOf(SpeedMode.ScaleCurrent),
        };

        private static readonly Parameter[] Declared = { ModeParameter, SpeedParameter, DirectionRadiansParameter, SpeedMultiplierParameter };

        public override string InfoTag => "ZOOM";

        public override string BlockName => "Speed Block";

        public override string CodeSummary => Mode == SpeedMode.SetVelocity ? "sets the projectile's velocity (speed and direction)" : "multiplies the projectile's current speed";

        public override BlockGroup Group => BlockGroup.Motion;

        /// <summary>
        /// Both modes set the velocity outright, so the block is an override: on the tick it runs in AI() it has the last
        /// word (no gravity, drag or steering after it that tick; MotionPipeline.ClaimsVelocity), wherever it is reached
        /// from (timeline, chain, delay, repeat). Only a timed override (Freeze) still changes it that tick.
        /// </summary>
        public override MotionStage MotionStage => MotionStage.Override;

        public SpeedMode Mode
        {
            get => Settings.Get(ModeParameter);
            set => Settings.Set(ModeParameter, value);
        }

        public float Speed
        {
            get => Settings.Get(SpeedParameter);
            set => Settings.Set(SpeedParameter, value);
        }

        public float DirectionRadians
        {
            get => Settings.Get(DirectionRadiansParameter);
            set => Settings.Set(DirectionRadiansParameter, value);
        }

        public float SpeedMultiplier
        {
            get => Settings.Get(SpeedMultiplierParameter);
            set => Settings.Set(SpeedMultiplierParameter, value);
        }

        protected override IReadOnlyList<Parameter> DeclaredParameters => Declared;

        public override void SetStaticDefaults()
        {
            base.SetStaticDefaults();
            StartTime = 1.5f;
        }

        public override void ExecuteBehavior(IBehaviorProjectile projectile)
        {
            switch (Mode)
            {
                case SpeedMode.SetVelocity:
                    projectile.Velocity = GetVelocity();
                    break;
                case SpeedMode.ScaleCurrent:
                    projectile.Velocity *= SpeedMultiplier;
                    break;
            }
        }

        protected override string ActionStatements()
        {
            switch (Mode)
            {
                case SpeedMode.SetVelocity:
                    Vector2 velocity = GetVelocity();
                    string newVelocity = Code(SpeedParameter, $"new Vector2({GeneratedCodeFormat.Float(velocity.X)}, {GeneratedCodeFormat.Float(velocity.Y)})",
                        speed => GeneratedParameterValue.ScreenVector(DirectionRadiansParameter, DirectionRadians, speed));
                    return $"\t\t\t{WeaponCompiler.ProjectileVelocityVariable} = {newVelocity};\n";
                case SpeedMode.ScaleCurrent:
                default:
                    return $"\t\t\t{WeaponCompiler.ProjectileVelocityVariable} *= {Code(SpeedMultiplierParameter)};\n";
            }
        }

        /// <summary>Velocity for set-velocity mode in Terraria's Y-down convention (rounded, then flipped: DirectionParameter.ToScreenVector).</summary>
        private Vector2 GetVelocity() => DirectionRadiansParameter.ToScreenVector(DirectionRadians, Speed);
    }
}
