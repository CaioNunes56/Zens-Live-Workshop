using Microsoft.Xna.Framework;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using ZensLiveWorkshop.Content.CodeGeneration;
using ZensLiveWorkshop.Content.Behavior;
using ZensLiveWorkshop.Content.Behavior.Motion;
using ZensLiveWorkshop.Content.Parameters;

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

        /// <summary>Divide (not multiply by 0.01f) so e.g. 50% gives exactly 0.5f, as in BounceBlock.</summary>
        private const float PercentPerUnit = 100f;

        /// <summary>
        /// The projectile is caught within this distance (pixels) of the owner's center, or within one tick of travel
        /// if that is longer, so a fast projectile can't fly past the owner between two ticks.
        /// </summary>
        private const float CatchDistance = 16f;
        /// <summary>Closer than this the direction to the owner is undefined (division by ~0): the velocity is left alone.</summary>
        private const float MinSteerDistance = 0.001f;

        /// <summary>Speed of the return trip, in pixels per tick (whole numbers).</summary>
        private static readonly FloatParameter ReturnSpeedParameter =
            new("ReturnSpeed", "Return speed", defaultValue: 10f, min: 1f, max: 30f) { StoredDecimals = 0, DisplayDecimals = 0 };

        /// <summary>How much of the way the velocity turns towards the owner each tick, in percent (whole numbers).</summary>
        private static readonly FloatParameter TurnPercentParameter =
            new("TurnPercent", "Turn sharpness (%)", defaultValue: 15f, min: 1f, max: 100f) { StoredDecimals = 0, DisplayDecimals = 0 };

        /// <summary>When true the projectile dies on reaching the owner; otherwise it keeps circling them.</summary>
        private static readonly BoolParameter CatchParameter = new("CatchOnReturn", "Disappear when caught", defaultValue: true);

        private static readonly Parameter[] Declared = { ReturnSpeedParameter, TurnPercentParameter, CatchParameter };

        public override string InfoTag => "Comes back to you, like a boomerang.";

        public override string BlockName => "Recall Block";

        public override BlockGroup Group => BlockGroup.Motion;

        /// <summary>Blends the velocity towards the owner every tick of its window: a steering block (after the default forces, before the overrides).</summary>
        public override MotionStage MotionStage => MotionStage.Steering;

        /// <summary>The return trip flies on its own: no gravity or drag while it runs (its turn sharpness and speed are the whole motion).</summary>
        public override bool ReplacesDefaultForces => true;

        public float ReturnSpeed
        {
            get => Settings.Get(ReturnSpeedParameter);
            set => Settings.Set(ReturnSpeedParameter, value);
        }

        public float TurnPercent
        {
            get => Settings.Get(TurnPercentParameter);
            set => Settings.Set(TurnPercentParameter, value);
        }

        public bool CatchOnReturn
        {
            get => Settings.Get(CatchParameter);
            set => Settings.Set(CatchParameter, value);
        }

        protected override IReadOnlyList<Parameter> DeclaredParameters => Declared;

        private float TurnAmount => TurnPercent / PercentPerUnit;

        private float CatchRadius => MathF.Max(CatchDistance, ReturnSpeed);

        public override void SetStaticDefaults()
        {
            base.SetStaticDefaults();
            StartTime = DefaultStartTime;
            Duration = DefaultDuration;
        }

        public override void ExecuteBehavior(IBehaviorProjectile projectile)
        {
            Vector2 toOwner = projectile.OwnerCenter - projectile.Center;
            float distance = toOwner.Length();

            if (CatchOnReturn && distance <= CatchRadius)
            {
                projectile.Kill();
                return;
            }

            if (distance <= MinSteerDistance)
                return;

            Vector2 desiredVelocity = toOwner / distance * ReturnSpeed;
            projectile.Velocity = Vector2.Lerp(projectile.Velocity, desiredVelocity, TurnAmount);
        }

        public override string ToString()
        {
            string velocity = WeaponCompiler.ProjectileVelocityVariable;
            StringBuilder builder = new StringBuilder();
            builder.Append(TimelineWindowGuard);
            builder.Append($"\t\t\t{{\n");
            builder.Append($"\t\t\t\t// {BlockName}: turn back towards the owner\n");
            builder.Append($"\t\t\t\tVector2 toOwner = {GeneratedCodeConstants.ProjectileOwnerCenter} - {GeneratedCodeConstants.ProjectileCenter};\n");
            builder.Append($"\t\t\t\tfloat distanceToOwner = toOwner.Length();\n");

            if (CatchOnReturn)
            {
                string catchRadius = Code(ReturnSpeedParameter, GeneratedCodeFormat.Float(CatchRadius), speed => $"MathF.Max({GeneratedCodeFormat.Float(CatchDistance)}, {speed})");
                builder.Append($"\t\t\t\tif (distanceToOwner <= {catchRadius})\n\t\t\t\t{{\n");
                builder.Append($"\t\t\t\t\t{GeneratedCodeConstants.ProjectileKillCall};\n");
                builder.Append($"\t\t\t\t}}\n");
                builder.Append($"\t\t\t\telse if (distanceToOwner > {GeneratedCodeFormat.Float(MinSteerDistance)})\n\t\t\t\t{{\n");
            }
            else
            {
                builder.Append($"\t\t\t\tif (distanceToOwner > {GeneratedCodeFormat.Float(MinSteerDistance)})\n\t\t\t\t{{\n");
            }

            builder.Append($"\t\t\t\t\tVector2 returnVelocity = toOwner / distanceToOwner * {Code(ReturnSpeedParameter)};\n");
            builder.Append($"\t\t\t\t\t{velocity} = Vector2.Lerp({velocity}, returnVelocity, {Code(TurnPercentParameter, GeneratedCodeFormat.Float(TurnAmount), percent => $"({percent} / {GeneratedCodeFormat.Float(PercentPerUnit)})")});\n");
            builder.Append($"\t\t\t\t}}\n");
            builder.Append($"\t\t\t}}\n");
            return builder.ToString();
        }
    }
}
