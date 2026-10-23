using Microsoft.Xna.Framework;
using System;
using System.Text;
using Terraria.GameContent.UI.Elements;
using ZensLiveWorkshop.Content.CodeGeneration;
using ZensLiveWorkshop.Content.Previewer;
using ZensLiveWorkshop.Content.UI;
using ZensLiveWorkshop.Content.UI.Components;
using ZensLiveWorkshop.Content.UI.Components.Layout;

namespace ZensLiveWorkshop.Content.ActionBlocks.Blocks
{
    /// <summary>
    /// Moves the projectile instantly, once, at <see cref="ActionBlock.StartTime"/>, keeping its velocity:
    /// blink forward along its direction of travel, jump by a fixed offset, or teleport to the owner's center.
    /// ExecuteBehavior (previewer) and ToString (generated code) read the same fields.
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
        private const float DefaultDistance = 80f;
        private const float DefaultDirectionRadians = 0f;
        private const float MinDistance = 0f;
        private const float MaxDistance = 400f;

        /// <summary>Offset components are rounded to this many decimals, in the previewer and the generated code alike.</summary>
        private const int ValueDecimals = 4;

        private const float ModeOptionWidth = 125f;
        private const float ModeToggleHeight = 30f;
        /// <summary>Fixed height of the mode-dependent controls area, so switching modes doesn't move the rest of the menu.</summary>
        private const float ModeAreaHeight = 150f;
        /// <summary>Space above the CircularSlider, which draws its label above itself.</summary>
        private const float DirectionLabelSpace = 24f;
        private const float DirectionSliderRadius = 30f;
        private const float InfoTextScale = 0.85f;

        private const string DistanceLabel = "Distance (pixels)";
        private const string DirectionLabel = "Direction";
        private const string BlinkInfoText = "Jumps ahead along its direction of travel";
        private const string ToOwnerInfoText = "Jumps to the center of the player";

        private static readonly string[] ModeLabels = { "Blink forward", "By offset", "To owner" };

        public override string InfoTag => "Blinks forward or teleports, keeping its speed.";

        public override string BlockName => "Teleport Block";

        public TeleportMode Mode { get; set; } = TeleportMode.BlinkForward;

        /// <summary>Blink forward and by-offset modes: how far it jumps, in pixels.</summary>
        public float Distance { get; set; } = DefaultDistance;

        /// <summary>By-offset mode: direction of the jump in radians, 0 = right, counter-clockwise, Y up (previewer convention).</summary>
        public float DirectionRadians { get; set; } = DefaultDirectionRadians;

        public override void SetStaticDefaults()
        {
            base.SetStaticDefaults();
            StartTime = DefaultStartTime;
        }

        public override void ExecuteBehavior(SimulatorProjectile projectile)
        {
            switch (Mode)
            {
                case TeleportMode.BlinkForward:
                    // No direction of travel when standing still: nothing happens (same guard in the generated code).
                    if (projectile.CurrentVelocity != Vector2.Zero)
                    {
                        projectile.MoveBy(Vector2.Normalize(projectile.CurrentVelocity) * Distance);
                    }
                    break;
                case TeleportMode.ByOffset:
                    projectile.MoveBy(GetOffset());
                    break;
                case TeleportMode.ToOwner:
                    projectile.MoveBy(projectile.OwnerCenter - projectile.OffsetFromSpawn);
                    break;
            }
        }

        public override void BuildConfigSection(StackPanel section)
        {
            OptionToggle modeToggle = new OptionToggle(ModeLabels, (int)Mode, ModeOptionWidth, ModeToggleHeight);
            section.InsertChild(modeToggle);

            StackPanel modeArea = new StackPanel().WithSize(Dim.Fill(), Dim.Px(ModeAreaHeight));
            section.InsertChild(modeArea);

            BuildModeControls(modeArea);

            modeToggle.SelectionChanged += index =>
            {
                Mode = (TeleportMode)index;
                modeArea.Clear();
                BuildModeControls(modeArea);
                modeArea.Activate();
                modeArea.Recalculate();
            };
        }

        public override string ToString()
        {
            string position = GeneratedCodeConstants.ProjectilePosition;
            string velocity = WeaponCompiler.ProjectileVelocityVariable;

            StringBuilder builder = new StringBuilder();
            builder.Append($"\t\t\tif ({WeaponCompiler.ElapsedTimeVariable} == {(int)(StartTime * WeaponCompiler.TicksPerSecond)})\n\t\t\t{{\n");

            switch (Mode)
            {
                case TeleportMode.BlinkForward:
                    builder.Append($"\t\t\t\tif ({velocity} != Vector2.Zero)\n\t\t\t\t{{\n");
                    builder.Append($"\t\t\t\t\t{position} += Vector2.Normalize({velocity}) * {GeneratedCodeFormat.Float(Distance)};\n");
                    builder.Append($"\t\t\t\t}}\n");
                    break;
                case TeleportMode.ByOffset:
                    Vector2 offset = GetOffset();
                    // The previewer uses Y up, Terraria uses Y down: flip Y for the generated code.
                    builder.Append($"\t\t\t\t{position} += new Vector2({GeneratedCodeFormat.Float(offset.X)}, {GeneratedCodeFormat.Float(-offset.Y)});\n");
                    break;
                case TeleportMode.ToOwner:
                    builder.Append($"\t\t\t\t{GeneratedCodeConstants.ProjectileCenter} = {GeneratedCodeConstants.ProjectileOwnerCenter};\n");
                    break;
            }

            builder.Append($"\t\t\t\t{GeneratedCodeConstants.ProjectileNetUpdate} = true;\n");
            builder.Append($"\t\t\t}}\n");
            return builder.ToString();
        }

        /// <summary>Offset for by-offset mode, Y up (previewer convention), components rounded.</summary>
        private Vector2 GetOffset()
        {
            return new Vector2(
                Round(MathF.Cos(DirectionRadians) * Distance),
                Round(MathF.Sin(DirectionRadians) * Distance));
        }

        private void BuildModeControls(StackPanel modeArea)
        {
            switch (Mode)
            {
                case TeleportMode.BlinkForward:
                    modeArea.InsertChild(new UIText(BlinkInfoText, InfoTextScale));
                    AddDistanceSlider(modeArea);
                    break;

                case TeleportMode.ByOffset:
                    AddDistanceSlider(modeArea);
                    modeArea.InsertSpace(DirectionLabelSpace);
                    CircularSlider directionSlider = new CircularSlider(0f, 0f, DirectionSliderRadius, DirectionLabel, DirectionRadians);
                    directionSlider.AngleChanged += angle => DirectionRadians = angle;
                    modeArea.InsertChild(directionSlider);
                    break;

                case TeleportMode.ToOwner:
                    modeArea.InsertChild(new UIText(ToOwnerInfoText, InfoTextScale));
                    break;
            }
        }

        private void AddDistanceSlider(StackPanel modeArea)
        {
            LinearSlider distanceSlider = new LinearSlider(0f, 0f, MinDistance, MaxDistance, DistanceLabel);
            distanceSlider.Decimals = 0;
            distanceSlider.Value = Distance;
            distanceSlider.ValueChanged += value => Distance = MathF.Round(value);
            modeArea.InsertChild(distanceSlider);
        }

        private static float Round(float value)
        {
            float rounded = MathF.Round(value, ValueDecimals);
            // Avoid "-0" in generated code.
            return rounded == 0f ? 0f : rounded;
        }
    }
}
