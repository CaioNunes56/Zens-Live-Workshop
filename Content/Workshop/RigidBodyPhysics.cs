using Microsoft.Xna.Framework;
using System;

namespace ZensLiveWorkshop.Content.Workshop
{
    /// <summary>
    /// One tick of the 2D rigid-body flight model. Everything is in screen space (Y down, units px/tick, angles in
    /// radians where positive turns clockwise, the same as SpriteBatch rotation).
    /// <para>
    /// Drag = air resistance x shadow width across the flow x speed², pushing against the velocity. It acts along the
    /// middle of the shadow, so when that line misses the center of mass it also turns the body. Gravity acts on the
    /// center of mass and never turns it. Kept free of previewer types so the generated code can mirror it.
    /// </para>
    /// </summary>
    public static class RigidBodyPhysics
    {
        /// <summary>Turns the Air Drag slider (0.8..1, a per-tick speed multiplier in Simple mode) into a drag coefficient.
        /// The default 0.99 gives 0.033, which loses about 1% speed per tick for a 32 px arrow flying tip-first at 10 px/tick.</summary>
        public const float DragScale = 3.3f;
        /// <summary>
        /// Strengthens the drag torque relative to the inertia. Treating every opaque pixel as equal mass gives sprites
        /// far more inertia than a real arrow (whose fletching is light but catches a lot of air), so without it a
        /// tip-heavy arrow takes ~100 ticks to straighten out. At 8 it wobbles a couple of times and settles (tuned
        /// on a 32x3 px arrow at 10 px/tick).
        /// </summary>
        public const float TorqueScale = 8f;
        /// <summary>Spin damping per tick at Stability 0; even an unstable body slowly settles.</summary>
        public const float BaseSpinDamping = 0.01f;
        /// <summary>Extra spin damping per tick at Stability 1.</summary>
        public const float MaxStabilitySpinDamping = 0.25f;
        /// <summary>Spin limit in radians per tick. Keeps tiny sprites (very low inertia) from blowing up.</summary>
        public const float MaxSpin = 0.6f;
        /// <summary>Drag never removes more than this fraction of the speed in one tick, so it can't reverse the velocity.</summary>
        public const float MaxSpeedLossPerTick = 0.5f;

        /// <param name="velocity">Screen-space velocity, updated in place.</param>
        /// <param name="angle">Body rotation (the sprite is drawn with it), updated in place.</param>
        /// <param name="spin">Angular velocity in radians per tick, updated in place.</param>
        /// <param name="centerOfMass">Center of mass in frame pixels.</param>
        /// <param name="applyLinear">False when an action block controls the velocity: only the rotation is simulated.</param>
        public static void Step(
            ref Vector2 velocity, ref float angle, ref float spin,
            SpriteSilhouette silhouette, Vector2 centerOfMass,
            float gravity, float airDrag, float weight, float stability, bool applyLinear)
        {
            float speed = velocity.Length();
            if (speed > 0.001f)
            {
                Vector2 direction = velocity / speed;

                // Airflow direction as the (unrotated) sprite sees it.
                float flowAngle = MathF.Atan2(direction.Y, direction.X) - angle;
                Vector2 across = new Vector2(-MathF.Sin(flowAngle), MathF.Cos(flowAngle));

                float dragCoefficient = MathHelper.Clamp(1f - airDrag, 0f, 1f) * DragScale;
                float dragForce = dragCoefficient * silhouette.ShadowWidth(flowAngle) * speed * speed;
                float mass = Math.Max(0.01f, weight) * silhouette.PixelCount;

                if (applyLinear)
                {
                    float speedLoss = Math.Min(dragForce / mass, speed * MaxSpeedLossPerTick);
                    velocity -= direction * speedLoss;
                }

                // Lever arm: how far the drag line passes from the center of mass, measured across the flow.
                // Torque = arm x force (see SpriteSilhouette.ShadowCenter for the axis).
                float arm = silhouette.ShadowCenter(flowAngle) - Vector2.Dot(centerOfMass - silhouette.AreaCentroid, across);
                float inertia = Math.Max(1f, Math.Max(0.01f, weight) * silhouette.MomentOfInertia(centerOfMass));
                spin += TorqueScale * arm * dragForce / inertia;
            }

            float damping = BaseSpinDamping + MathHelper.Clamp(stability, 0f, 1f) * MaxStabilitySpinDamping;
            spin = MathHelper.Clamp(spin * (1f - damping), -MaxSpin, MaxSpin);
            angle = MathHelper.WrapAngle(angle + spin);

            if (applyLinear)
            {
                velocity.Y += gravity;
            }
        }
    }
}
