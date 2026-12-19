using System;
using System.Collections.Generic;
using System.Globalization;
using ZensLiveWorkshop.Content.CodeGeneration;
using ZensLiveWorkshop.Content.Parameters;
using ZensLiveWorkshop.Content.Workshop;

namespace ZensLiveWorkshop.Content.Behavior.Conditions
{
    /// <summary>True once the projectile has lived at least <see cref="Seconds"/>, compared in ticks (<see cref="ThresholdTicks"/>).</summary>
    public sealed class ElapsedAtLeastCondition : BehaviorCondition
    {
        /// <summary>Up to the projectile's lifetime (at least 1 s).</summary>
        private static readonly FloatParameter SecondsParameter = new("Seconds", "Seconds", defaultValue: 1f, min: 0f, max: 1f)
        {
            DynamicMax = () => WorkshopValues.Lifetime,
            // Conditions aren't offered by the automation picker (only blocks and the stats are).
            Automatable = false,
        };

        private static readonly Parameter[] Declared = { SecondsParameter };

        public float Seconds
        {
            get => Settings.Get(SecondsParameter);
            set => Settings.Set(SecondsParameter, value);
        }

        /// <summary>
        /// <see cref="Seconds"/> in ticks, rounded: true once the projectile's elapsed ticks reach it (the previewer's
        /// ElapsedTicks, the generated <c>LifeTime - Projectile.timeLeft</c>).
        /// </summary>
        public int ThresholdTicks => TickRule.RoundedTicks(Seconds);

        public override string DisplayName => "After N seconds";

        public override int MenuOrder => 1;

        public override string Summary => $"after {Number(Seconds)}s?";

        public override string Explanation => $"\"yes\" once the projectile has lived {Number(Seconds)}s, \"no\" before.";

        protected override IReadOnlyList<Parameter> DeclaredParameters => Declared;

        public override bool Evaluate(IBehaviorProjectile projectile) => projectile.ElapsedTicks >= ThresholdTicks;

        public override string GenerateExpression() =>
            $"{ElapsedTicksExpression} >= {ThresholdTicks.ToString(CultureInfo.InvariantCulture)}";
    }
}
