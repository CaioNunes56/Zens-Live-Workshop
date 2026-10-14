using Microsoft.Xna.Framework;
using System;
using System.Globalization;
using System.Text;
using ZensLiveWorkshop.Content.CodeGeneration;
using ZensLiveWorkshop.Content.Previewer;
using ZensLiveWorkshop.Content.UI.Components;
using ZensLiveWorkshop.Content.UI.Components.Layout;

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

        // Defaults reproduce the original block: velocity = (8, 0).
        private const float DefaultSpeed = 8f;
        private const float DefaultDirectionRadians = 0f;
        private const float DefaultSpeedMultiplier = 2f;

        private const float MinSpeed = 0f;
        private const float MaxSpeed = 30f;
        private const float MinSpeedMultiplier = 0f;
        private const float MaxSpeedMultiplier = 5f;

        /// <summary>Velocity components are rounded to this many decimals, in the previewer and the generated code alike.</summary>
        private const int ValueDecimals = 4;

        private const float ModeOptionWidth = 170f;
        private const float ModeToggleHeight = 30f;
        /// <summary>Fixed height of the mode-dependent controls area, so switching modes doesn't move the rest of the menu.</summary>
        private const float ModeAreaHeight = 150f;
        /// <summary>Space above each LinearSlider, which draws its label above its bar.</summary>
        private const float SliderLabelSpace = 22f;
        /// <summary>Space above the CircularSlider, which draws its label above itself.</summary>
        private const float DirectionLabelSpace = 24f;
        private const float DirectionSliderRadius = 30f;

        private static readonly string[] ModeLabels = { "Set velocity", "Scale current speed" };

        public override string InfoTag => "ZOOM";

        public override string BlockName => "Speed Block";

        public SpeedMode Mode { get; set; } = SpeedMode.SetVelocity;

        /// <summary>Set-velocity mode: speed in pixels per tick.</summary>
        public float Speed { get; set; } = DefaultSpeed;

        /// <summary>Set-velocity mode: direction in radians, 0 = right, counter-clockwise, Y up (previewer convention).</summary>
        public float DirectionRadians { get; set; } = DefaultDirectionRadians;

        /// <summary>Scale mode: the current velocity is multiplied by this.</summary>
        public float SpeedMultiplier { get; set; } = DefaultSpeedMultiplier;

        public override void SetStaticDefaults()
        {
            base.SetStaticDefaults();
            StartTime = 1.5f;
        }

        public override void ExecuteBehavior(SimulatorProjectile projectile)
        {
            switch (Mode)
            {
                case SpeedMode.SetVelocity:
                    projectile.CurrentVelocity = GetVelocity();
                    break;
                case SpeedMode.ScaleCurrent:
                    projectile.CurrentVelocity *= SpeedMultiplier;
                    break;
            }
        }

        public override void BuildConfigSection(StackPanel section)
        {
            OptionToggle modeToggle = new OptionToggle(ModeLabels, (int)Mode, ModeOptionWidth, ModeToggleHeight);
            section.InsertChild(modeToggle);

            StackPanel modeArea = new StackPanel();
            modeArea.Width.Set(0f, 1f);
            modeArea.Height.Set(ModeAreaHeight, 0f);
            section.InsertChild(modeArea);

            BuildModeControls(modeArea);

            modeToggle.SelectionChanged += index =>
            {
                Mode = (SpeedMode)index;
                modeArea.Clear();
                BuildModeControls(modeArea);
                modeArea.Activate();
                modeArea.Recalculate();
            };
        }

        public override string ToString()
        {
            StringBuilder builder = new StringBuilder();

            builder.Append($"\t\t\tif ({WeaponCompiler.ElapsedTimeVariable} == {(int)(StartTime * WeaponCompiler.TicksPerSecond)})\n\t\t\t{{\n");

            switch (Mode)
            {
                case SpeedMode.SetVelocity:
                    Vector2 velocity = GetVelocity();
                    // The previewer uses Y up, Terraria uses Y down: flip Y for the generated code.
                    builder.Append($"\t\t\t\t{WeaponCompiler.ProjectileVelocityVariable} = new Vector2({FloatLiteral(velocity.X)}, {FloatLiteral(-velocity.Y)});\n");
                    break;
                case SpeedMode.ScaleCurrent:
                    builder.Append($"\t\t\t\t{WeaponCompiler.ProjectileVelocityVariable} *= {FloatLiteral(SpeedMultiplier)};\n");
                    break;
            }

            builder.Append($"\t\t\t}}\n");

            return builder.ToString();
        }

        /// <summary>Velocity for set-velocity mode, Y up (previewer convention), components rounded.</summary>
        private Vector2 GetVelocity()
        {
            return new Vector2(
                Round(MathF.Cos(DirectionRadians) * Speed),
                Round(MathF.Sin(DirectionRadians) * Speed));
        }

        private void BuildModeControls(StackPanel modeArea)
        {
            switch (Mode)
            {
                case SpeedMode.SetVelocity:
                    modeArea.InsertSpace(SliderLabelSpace);
                    LinearSlider speedSlider = new LinearSlider(0f, 0f, MinSpeed, MaxSpeed, "Speed");
                    speedSlider.Value = Speed;
                    speedSlider.ValueChanged += value => Speed = Round(value);
                    modeArea.InsertChild(speedSlider);

                    modeArea.InsertSpace(DirectionLabelSpace);
                    CircularSlider directionSlider = new CircularSlider(0f, 0f, DirectionSliderRadius, "Direction", DirectionRadians);
                    directionSlider.AngleChanged += angle => DirectionRadians = angle;
                    modeArea.InsertChild(directionSlider);
                    break;

                case SpeedMode.ScaleCurrent:
                    modeArea.InsertSpace(SliderLabelSpace);
                    LinearSlider multiplierSlider = new LinearSlider(0f, 0f, MinSpeedMultiplier, MaxSpeedMultiplier, "Multiplier");
                    multiplierSlider.Value = SpeedMultiplier;
                    multiplierSlider.ValueChanged += value => SpeedMultiplier = Round(value);
                    modeArea.InsertChild(multiplierSlider);
                    break;
            }
        }

        private static float Round(float value)
        {
            float rounded = MathF.Round(value, ValueDecimals);
            // Avoid "-0" in generated code.
            return rounded == 0f ? 0f : rounded;
        }

        /// <summary>C# float literal, always with '.' as decimal separator (a pt-BR locale would otherwise write "1,5").</summary>
        private static string FloatLiteral(float value)
        {
            float normalized = value == 0f ? 0f : value;
            return normalized.ToString(CultureInfo.InvariantCulture) + "f";
        }
    }
}
