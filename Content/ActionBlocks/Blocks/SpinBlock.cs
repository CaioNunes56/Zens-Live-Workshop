using Microsoft.Xna.Framework;
using System.Collections.Generic;
using ZensLiveWorkshop.Content.Behavior;
using ZensLiveWorkshop.Content.CodeGeneration;
using ZensLiveWorkshop.Content.Parameters;
using ZensLiveWorkshop.Content.Workshop;
using ZensLiveWorkshop.Content.Workshop.Definitions;

namespace ZensLiveWorkshop.Content.ActionBlocks.Blocks
{
    /// <summary>
    /// Like the Speed Block, but for the rotation: adds <see cref="Spin"/> to the rigid body's angular velocity
    /// (radians per tick, positive = clockwise: the Launch Spin slider's unit and sign), clamped to
    /// <see cref="RigidBodyPhysics.MaxSpin"/> as RigidBodyPhysics.Step clamps it. It doesn't touch the velocity (stage
    /// None). Only Rigid body physics has a spin: in Simple physics the rotation follows the velocity and the block does
    /// nothing (its description says so; the generated code then has a comment instead). The kick fades like any spin:
    /// Stability damps it and the drag torque turns the sprite into the airflow (TODOS "REWORK physics").
    /// </summary>
    internal class SpinBlock : InstantActionBlock
    {
        private const float DefaultStartTime = 0.5f;
        /// <summary>The Launch Spin slider's range (ProjectileMotionPanel), radians per tick.</summary>
        private const float MaxSpinKick = 0.5f;

        private static readonly FloatParameter SpinParameter =
            new("Spin", "Spin added (radians per tick, + = clockwise)", defaultValue: 0.2f, min: -MaxSpinKick, max: MaxSpinKick)
            {
                StoredDecimals = 2,
                DisplayDecimals = 2,
            };

        private static readonly Parameter[] Declared = { SpinParameter };

        public override string InfoTag => "Adds spin to the projectile, like the Speed Block for its rotation. Rigid body physics only (the Motion tab); Stability slows the spin down.";

        public override string BlockName => "Spin Block";

        public override BlockGroup Group => BlockGroup.Motion;

        protected override IReadOnlyList<Parameter> DeclaredParameters => Declared;

        public float Spin
        {
            get => Settings.Get(SpinParameter);
            set => Settings.Set(SpinParameter, value);
        }

        public override void SetStaticDefaults()
        {
            base.SetStaticDefaults();
            StartTime = DefaultStartTime;
        }

        public override void ExecuteBehavior(IBehaviorProjectile projectile)
        {
            projectile.Spin = MathHelper.Clamp(projectile.Spin + Spin, -RigidBodyPhysics.MaxSpin, RigidBodyPhysics.MaxSpin);
        }

        protected override string ActionStatements()
        {
            if (WorkshopProject.Current.Projectile.PhysicsMode != ProjectilePhysicsMode.RigidBody)
                return $"\t\t\t// {BlockName}: no spin in Simple physics (the rotation follows the velocity): nothing to do\n";

            string spin = ProjectileMotionCodeGenerator.SpinField;
            string max = ProjectileMotionCodeGenerator.MaxSpinConstant;
            return $"\t\t\t{spin} = MathHelper.Clamp({spin} + {GeneratedCodeFormat.Float(Spin)}, -{max}, {max}); // {BlockName}\n";
        }
    }
}
