using System.Collections.Generic;
using ZensLiveWorkshop.Content.CodeGeneration;
using ZensLiveWorkshop.Content.Parameters;

namespace ZensLiveWorkshop.Content.Behavior.Conditions
{
    /// <summary>True while the projectile's speed is at least <see cref="Speed"/> pixels per tick.</summary>
    public sealed class SpeedAtLeastCondition : BehaviorCondition
    {
        private static readonly FloatParameter SpeedParameter = new("Speed", "Speed (px/tick)", defaultValue: 1f, min: 0f, max: 30f) { Automatable = false };

        private static readonly Parameter[] Declared = { SpeedParameter };

        public float Speed
        {
            get => Settings.Get(SpeedParameter);
            set => Settings.Set(SpeedParameter, value);
        }

        public override string DisplayName => "Speed at least N";

        public override int MenuOrder => 2;

        public override string Summary => $"speed >= {Number(Speed)}?";

        public override string Explanation => $"\"yes\" while the projectile moves at least {Number(Speed)} px/tick, \"no\" when slower.";

        protected override IReadOnlyList<Parameter> DeclaredParameters => Declared;

        public override bool Evaluate(IBehaviorProjectile projectile) => projectile.Velocity.Length() >= Speed;

        public override string GenerateExpression() =>
            $"{WeaponCompiler.ProjectileVelocityVariable}.Length() >= {GeneratedCodeFormat.Float(Speed)}";
    }
}
