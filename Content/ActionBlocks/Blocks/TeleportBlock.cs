using Microsoft.Xna.Framework;
using System.Collections.Generic;
using System.Text;
using ZensLiveWorkshop.Content.CodeGeneration;
using ZensLiveWorkshop.Content.Behavior;
using ZensLiveWorkshop.Content.Parameters;

namespace ZensLiveWorkshop.Content.ActionBlocks.Blocks
{
    /// <summary>
    /// Moves the projectile instantly, once, at <see cref="ActionBlock.StartTime"/>, keeping its velocity:
    /// blink forward along its direction of travel, jump by a fixed offset, or teleport to the owner's center.
    /// ExecuteBehavior (previewer) and ActionStatements (generated code) read the same fields.
    /// </summary>
    internal class TeleportBlock : InstantActionBlock
    {
        public enum TeleportMode
        {
            BlinkForward,
            ByOffset,
            ToOwner,
        }

        private const float DefaultStartTime = 1f;

        // Mode comes first: the visibility rules below refer to it (static fields are initialized in order).
        private static readonly OptionParameter<TeleportMode> ModeParameter =
            new("Mode", "Mode", TeleportMode.BlinkForward, "Blink forward", "By offset", "To owner")
            {
                OptionWidth = 125f,
                OptionDescriptions = new[] { "Jumps ahead along its direction of travel", null, "Jumps to the center of the player" },
            };

        /// <summary>Blink forward and by-offset modes: how far it jumps, in pixels (whole numbers).</summary>
        private static readonly FloatParameter DistanceParameter = new("Distance", "Distance (pixels)", defaultValue: 80f, min: 0f, max: 400f)
        {
            StoredDecimals = 0,
            DisplayDecimals = 0,
            VisibleWhen = ModeParameter.IsAnyOf(TeleportMode.BlinkForward, TeleportMode.ByOffset),
        };

        /// <summary>By-offset mode: direction of the jump as the user sees it (CircularSlider): 0 = right, counter-clockwise.</summary>
        private static readonly DirectionParameter DirectionRadiansParameter = new("DirectionRadians", "Direction", defaultRadians: 0f)
        {
            VisibleWhen = ModeParameter.IsAnyOf(TeleportMode.ByOffset),
        };

        private static readonly Parameter[] Declared = { ModeParameter, DistanceParameter, DirectionRadiansParameter };

        public override string InfoTag => "Blinks forward or teleports, keeping its speed.";

        public override string BlockName => "Teleport Block";

        public override BlockGroup Group => BlockGroup.Motion;

        // Motion stage None (the default): it moves the position and keeps the velocity, so gravity and drag still apply
        // on the tick it teleports.

        public TeleportMode Mode
        {
            get => Settings.Get(ModeParameter);
            set => Settings.Set(ModeParameter, value);
        }

        public float Distance
        {
            get => Settings.Get(DistanceParameter);
            set => Settings.Set(DistanceParameter, value);
        }

        public float DirectionRadians
        {
            get => Settings.Get(DirectionRadiansParameter);
            set => Settings.Set(DirectionRadiansParameter, value);
        }

        protected override IReadOnlyList<Parameter> DeclaredParameters => Declared;

        public override void SetStaticDefaults()
        {
            base.SetStaticDefaults();
            StartTime = DefaultStartTime;
        }

        public override void ExecuteBehavior(IBehaviorProjectile projectile)
        {
            switch (Mode)
            {
                case TeleportMode.BlinkForward:
                    // No direction of travel when standing still: nothing happens (same guard in the generated code).
                    if (projectile.Velocity != Vector2.Zero)
                    {
                        projectile.MoveBy(Vector2.Normalize(projectile.Velocity) * Distance);
                    }
                    break;
                case TeleportMode.ByOffset:
                    projectile.MoveBy(GetOffset());
                    break;
                case TeleportMode.ToOwner:
                    projectile.MoveBy(projectile.OwnerCenter - projectile.Center);
                    break;
            }
        }

        protected override string ActionStatements()
        {
            string position = GeneratedCodeConstants.ProjectilePosition;
            string velocity = WeaponCompiler.ProjectileVelocityVariable;

            StringBuilder builder = new StringBuilder();
            switch (Mode)
            {
                case TeleportMode.BlinkForward:
                    builder.Append($"\t\t\tif ({velocity} != Vector2.Zero)\n\t\t\t{{\n");
                    builder.Append($"\t\t\t\t{position} += Vector2.Normalize({velocity}) * {Code(DistanceParameter)};\n");
                    builder.Append($"\t\t\t}}\n");
                    break;
                case TeleportMode.ByOffset:
                    Vector2 offset = GetOffset();
                    string offsetCode = Code(DistanceParameter, $"new Vector2({GeneratedCodeFormat.Float(offset.X)}, {GeneratedCodeFormat.Float(offset.Y)})",
                        distance => GeneratedParameterValue.ScreenVector(DirectionRadiansParameter, DirectionRadians, distance));
                    builder.Append($"\t\t\t{position} += {offsetCode};\n");
                    break;
                case TeleportMode.ToOwner:
                    builder.Append($"\t\t\t{GeneratedCodeConstants.ProjectileCenter} = {GeneratedCodeConstants.ProjectileOwnerCenter};\n");
                    break;
            }

            builder.Append($"\t\t\t{GeneratedCodeConstants.ProjectileNetUpdate} = true;\n");
            return builder.ToString();
        }

        /// <summary>Offset for by-offset mode in Terraria's Y-down convention (rounded, then flipped: DirectionParameter.ToScreenVector).</summary>
        private Vector2 GetOffset() => DirectionRadiansParameter.ToScreenVector(DirectionRadians, Distance);
    }
}
