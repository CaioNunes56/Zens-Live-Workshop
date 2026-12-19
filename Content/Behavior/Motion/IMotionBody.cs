namespace ZensLiveWorkshop.Content.Behavior.Motion
{
    /// <summary>
    /// The projectile's own physics, which the motion pipeline's stages 1 and 4 hand over to (<see cref="BehaviorRunner"/>
    /// decides WHEN, the body decides HOW): its physics mode (Simple or rigid body), sprite shape, drag and gravity
    /// settings. Not part of <see cref="IBehaviorProjectile"/>: blocks must never apply the default forces themselves
    /// (motion-pipeline pattern), only the runner calls these, once per AI tick, in this order.
    /// <para>
    /// Implemented by the previewer's SimulatorProjectile. The generated code writes the same two steps inline
    /// (CodeGeneration.ProjectileMotionCodeGenerator.AppendDefaultForces / AppendRotation); Projectiles.RealProjectileFacade (around a
    /// real Projectile) implements them the same way on Projectile.velocity / Projectile.rotation.
    /// </para>
    /// </summary>
    public interface IMotionBody
    {
        /// <summary>
        /// Stage 1, only on a tick the default forces apply (<see cref="MotionPipeline.DefaultForcesApply"/>): drag, and
        /// gravity when <paramref name="gravityOn"/> (this projectile's <see cref="MotionPipeline.GravityOnSlot"/>).
        /// Simple mode: <c>velocity.X *= AirDrag; velocity.Y += Gravity;</c>; rigid body: the full RigidBodyPhysics step.
        /// </summary>
        void ApplyDefaultForces(bool gravityOn);

        /// <summary>
        /// Stage 4, every AI tick after the overrides: the rotation. While the rotation follows the motion
        /// (<see cref="MotionPipeline.RotationFollowsVelocity"/>), Simple mode faces the velocity and a rigid body that got
        /// no default forces this tick (<paramref name="defaultForcesRan"/> false) still turns in the airflow (when
        /// they ran, stage 1's step already turned it).
        /// </summary>
        void ApplyRotation(bool defaultForcesRan);
    }
}
