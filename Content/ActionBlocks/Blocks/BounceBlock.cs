using Microsoft.Xna.Framework;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using ZensLiveWorkshop.Content.CodeGeneration;
using ZensLiveWorkshop.Content.Behavior;
using ZensLiveWorkshop.Content.Parameters;

namespace ZensLiveWorkshop.Content.ActionBlocks.Blocks
{
    /// <summary>
    /// Bounces the projectile off the tile it hit instead of killing it: every velocity component the collision
    /// changed is reversed from the pre-collision velocity (same rule as tModLoader's ExampleBullet), then the whole
    /// velocity is scaled by <see cref="EnergyConservedPercent"/>.
    /// ExecuteBehavior (previewer) and ToString (generated OnTileCollide body) apply the same rule.
    /// </summary>
    internal class BounceBlock : ImpactActionBlock
    {
        /// <summary>Divide (not multiply by 0.01f) so e.g. 50% gives exactly 0.5f and prints as "0.5f".</summary>
        private const float PercentPerUnit = 100f;

        /// <summary>Whole percent, 0..200. The default 100% keeps the speed it hit with (the original Bounce Block behaviour).</summary>
        private static readonly FloatParameter EnergyParameter =
            new("EnergyConservedPercent", "Energy conserved (%)", defaultValue: 100f, min: 0f, max: 200f) { StoredDecimals = 0, DisplayDecimals = 0 };

        private static readonly Parameter[] Declared = { EnergyParameter };

        public override string InfoTag => "Bounces off whatever it hits instead of breaking.";

        public override string BlockName => "Bounce Block";

        public override BlockGroup Group => BlockGroup.Collision;

        public override bool KillsProjectile => false;

        /// <summary>
        /// How much of the projectile's speed survives each bounce, in percent (0..200, whole numbers).
        /// Interpreted as a SPEED multiplier, not kinetic energy: 0 = stops dead, 100 = same speed,
        /// 200 = twice the speed after every bounce (as kinetic energy, 200% would only give about 1.41x speed).
        /// It scales the whole velocity after the reflection, not only the reflected component.
        /// </summary>
        public float EnergyConservedPercent
        {
            get => Settings.Get(EnergyParameter);
            set => Settings.Set(EnergyParameter, value);
        }

        protected override IReadOnlyList<Parameter> DeclaredParameters => Declared;

        private float SpeedMultiplier => EnergyConservedPercent / PercentPerUnit;

        public override void ExecuteBehavior(IBehaviorProjectile projectile)
        {
            Vector2 oldVelocity = projectile.ImpactOldVelocity;
            Vector2 velocity = projectile.Velocity;

            // Hit a wall (left/right side of a tile): reverse X.
            if (Math.Abs(velocity.X - oldVelocity.X) > float.Epsilon)
            {
                velocity.X = -oldVelocity.X;
            }

            // Hit a floor or ceiling (top/bottom side of a tile): reverse Y.
            if (Math.Abs(velocity.Y - oldVelocity.Y) > float.Epsilon)
            {
                velocity.Y = -oldVelocity.Y;
            }

            projectile.Velocity = velocity * SpeedMultiplier;
        }

        /// <summary>Statements for the body of the generated OnTileCollide (the compiler adds the return).</summary>
        public override string ToString()
        {
            string velocity = WeaponCompiler.ProjectileVelocityVariable;
            string oldVelocity = GeneratedCodeConstants.OnTileCollideOldVelocityParameter;

            StringBuilder builder = new StringBuilder();
            builder.Append($"\t\t\tif (Math.Abs({velocity}.X - {oldVelocity}.X) > float.Epsilon)\n\t\t\t{{\n");
            builder.Append($"\t\t\t\t{velocity}.X = -{oldVelocity}.X;\n");
            builder.Append($"\t\t\t}}\n");
            builder.Append($"\t\t\tif (Math.Abs({velocity}.Y - {oldVelocity}.Y) > float.Epsilon)\n\t\t\t{{\n");
            builder.Append($"\t\t\t\t{velocity}.Y = -{oldVelocity}.Y;\n");
            builder.Append($"\t\t\t}}\n");

            // At 100% the multiplication is a no-op in the previewer too, so leaving it out keeps them in sync (an automated
            // energy is always written: SpeedMultiplier's formula on the lane's value).
            if (EnergyConservedPercent != EnergyParameter.Default || IsAutomatedInCode(EnergyParameter))
            {
                string multiplier = Code(EnergyParameter, GeneratedCodeFormat.Float(SpeedMultiplier), energy => $"({energy} / {GeneratedCodeFormat.Float(PercentPerUnit)})");
                builder.Append($"\t\t\t{velocity} *= {multiplier}; // {CommentValue(EnergyParameter, EnergyConservedPercent.ToString(CultureInfo.InvariantCulture))}% of the speed is kept\n");
            }

            return builder.ToString();
        }
    }
}
