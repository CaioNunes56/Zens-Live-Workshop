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
    /// Brings the projectile back to its owner, like a boomerang: every tick of its window the velocity turns
    /// towards the owner's center at <see cref="ReturnSpeed"/>, by <see cref="TurnPercent"/> of the way (low = wide
    /// curve, 100 = straight line). With <see cref="CatchOnReturn"/> the projectile dies when it reaches the owner.
    /// ExecuteBehavior (previewer) and ToString (generated code) apply the same rule.
    /// </summary>
    internal class RecallBlock : TimedActionBlock
    {
        private const float DefaultStartTime = 1f;
        private const float DefaultDuration = 3f;

        private const float DefaultReturnSpeed = 10f;
        private const float MinReturnSpeed = 1f;
        private const float MaxReturnSpeed = 30f;

        private const float DefaultTurnPercent = 15f;
        private const float MinTurnPercent = 1f;
        private const float MaxTurnPercent = 100f;
        /// <summary>Divide (not multiply by 0.01f) so e.g. 50% gives exactly 0.5f, as in BounceBlock.</summary>
        private const float PercentPerUnit = 100f;

        /// <summary>
        /// The projectile is caught within this distance (pixels) of the owner's center, or within one tick of travel
        /// if that is longer, so a fast projectile can't fly past the owner between two ticks.
        /// </summary>
        private const float CatchDistance = 16f;
        /// <summary>Closer than this the direction to the owner is undefined (division by ~0): the velocity is left alone.</summary>
        private const float MinSteerDistance = 0.001f;

        private const float RowGap = 6f;
        private const string SpeedSliderLabel = "Return speed";
        private const string TurnSliderLabel = "Turn sharpness (%)";
        private const string CatchLabel = "Disappear when caught";

        public override string InfoTag => "Comes back to you, like a boomerang.";

        public override string BlockName => "Recall Block";

        /// <summary>Speed of the return trip, in pixels per tick.</summary>
        public float ReturnSpeed { get; set; } = DefaultReturnSpeed;

        /// <summary>How much of the way the velocity turns towards the owner each tick, in percent (whole numbers).</summary>
        public float TurnPercent { get; set; } = DefaultTurnPercent;

        /// <summary>When true the projectile dies on reaching the owner; otherwise it keeps circling them.</summary>
        public bool CatchOnReturn { get; set; } = true;

        private float TurnAmount => TurnPercent / PercentPerUnit;

        private float CatchRadius => MathF.Max(CatchDistance, ReturnSpeed);

        public override void SetStaticDefaults()
        {
            base.SetStaticDefaults();
            StartTime = DefaultStartTime;
            Duration = DefaultDuration;
        }

        // Positions in the simulation are Y up, in-game Y down; the rule only uses the difference between two
        // positions in the same space, so the generated code needs no Y flip.
        public override void ExecuteBehavior(SimulatorProjectile projectile)
        {
            Vector2 toOwner = projectile.OwnerCenter - projectile.OffsetFromSpawn;
            float distance = toOwner.Length();

            if (CatchOnReturn && distance <= CatchRadius)
            {
                projectile.Kill();
                return;
            }

            if (distance <= MinSteerDistance)
                return;

            Vector2 desiredVelocity = toOwner / distance * ReturnSpeed;
            projectile.CurrentVelocity = Vector2.Lerp(projectile.CurrentVelocity, desiredVelocity, TurnAmount);
        }

        public override void BuildConfigSection(StackPanel section)
        {
            LinearSlider speedSlider = new LinearSlider(0f, 0f, MinReturnSpeed, MaxReturnSpeed, SpeedSliderLabel);
            speedSlider.Decimals = 0;
            speedSlider.Value = ReturnSpeed;
            speedSlider.ValueChanged += value => ReturnSpeed = MathF.Round(value);
            section.InsertChild(speedSlider);

            section.InsertSpace(RowGap);
            LinearSlider turnSlider = new LinearSlider(0f, 0f, MinTurnPercent, MaxTurnPercent, TurnSliderLabel);
            turnSlider.Decimals = 0;
            turnSlider.Value = TurnPercent;
            turnSlider.ValueChanged += value => TurnPercent = MathF.Round(value);
            section.InsertChild(turnSlider);

            section.InsertSpace(RowGap);
            Checkbox catchCheckbox = new Checkbox(CatchLabel, CatchOnReturn);
            catchCheckbox.CheckedChanged += isChecked => CatchOnReturn = isChecked;
            section.InsertChild(catchCheckbox);
        }

        public override string ToString()
        {
            string velocity = WeaponCompiler.ProjectileVelocityVariable;
            string startTick = ((int)(StartTime * WeaponCompiler.TicksPerSecond)).ToString(CultureInfo.InvariantCulture);
            string endTick = ((int)((StartTime + Duration) * WeaponCompiler.TicksPerSecond)).ToString(CultureInfo.InvariantCulture);

            StringBuilder builder = new StringBuilder();
            builder.Append($"\t\t\tif ({WeaponCompiler.ElapsedTimeVariable} >= {startTick} && {WeaponCompiler.ElapsedTimeVariable} <= {endTick})\n\t\t\t{{\n");
            builder.Append($"\t\t\t\t// {BlockName}: turn back towards the owner\n");
            builder.Append($"\t\t\t\tVector2 toOwner = {GeneratedCodeConstants.ProjectileOwnerCenter} - {GeneratedCodeConstants.ProjectileCenter};\n");
            builder.Append($"\t\t\t\tfloat distanceToOwner = toOwner.Length();\n");

            if (CatchOnReturn)
            {
                builder.Append($"\t\t\t\tif (distanceToOwner <= {GeneratedCodeFormat.Float(CatchRadius)})\n\t\t\t\t{{\n");
                builder.Append($"\t\t\t\t\t{GeneratedCodeConstants.ProjectileKillCall};\n");
                builder.Append($"\t\t\t\t}}\n");
                builder.Append($"\t\t\t\telse if (distanceToOwner > {GeneratedCodeFormat.Float(MinSteerDistance)})\n\t\t\t\t{{\n");
            }
            else
            {
                builder.Append($"\t\t\t\tif (distanceToOwner > {GeneratedCodeFormat.Float(MinSteerDistance)})\n\t\t\t\t{{\n");
            }

            builder.Append($"\t\t\t\t\tVector2 returnVelocity = toOwner / distanceToOwner * {GeneratedCodeFormat.Float(ReturnSpeed)};\n");
            builder.Append($"\t\t\t\t\t{velocity} = Vector2.Lerp({velocity}, returnVelocity, {GeneratedCodeFormat.Float(TurnAmount)});\n");
            builder.Append($"\t\t\t\t}}\n");
            builder.Append($"\t\t\t}}\n");
            return builder.ToString();
        }
    }
}
