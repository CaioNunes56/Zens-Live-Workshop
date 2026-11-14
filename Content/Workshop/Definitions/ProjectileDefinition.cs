using Microsoft.Xna.Framework;
using ZensLiveWorkshop.Content.Behavior;
using ZensLiveWorkshop.Content.CodeGeneration;

namespace ZensLiveWorkshop.Content.Workshop.Definitions
{
    /// <summary>
    /// What the in-world interpreter projectile runs, read through <see cref="WorkshopProject"/>: its behaviour graph,
    /// lifetime, sprite and physics settings. A live view of <see cref="WorkshopValues"/>: every read returns the current
    /// value, so (like the previewer) physics, facing and center of mass edits reach projectiles in flight, while what a
    /// projectile snapshots at spawn (lifetime, sprite image and cut) is the projectile's choice.
    /// The previewer's SimulatorProjectile and the code generator still read WorkshopValues directly (unchanged by the spike).
    /// </summary>
    public sealed class ProjectileDefinition
    {
        /// <summary>The behaviour graph (edited in place, never replaced, so a reference stays live).</summary>
        public BehaviorGraph Behavior => WorkshopValues.Behavior;

        /// <summary>Projectile.timeLeft at spawn: the same number of ticks the generated projectile and the previewer use (WeaponCompiler.LifetimeTicks).</summary>
        public int LifetimeTicks => WeaponCompiler.LifetimeTicks(WorkshopValues.Lifetime);

        /// <summary>Projectile.penetrate (the Stats panel's pierce), as the generated projectile sets it.</summary>
        public int Penetrate => WorkshopValues.ProjectileSettings.Penetrate;

        /// <summary>Projectile.tileCollide: false = flies through tiles (the Stats panel's "Collides with tiles").</summary>
        public bool CollidesWithTiles => WorkshopValues.ProjectileSettings.CollidesWithTiles;

        /// <summary>The splash area's radius a new projectile starts with (pixels; 0 = no splash). Each projectile then reads its own.</summary>
        public float SplashRadius => WorkshopValues.ProjectileSettings.SplashRadius;

        /// <summary>Whether an automation lane drives the splash radius: each projectile then writes <see cref="SplashRadius"/> (read inside its clock) every AI tick (Workshop.StatAutomation).</summary>
        public bool SplashRadiusAutomated => StatAutomation.SplashRadiusAutomated(WorkshopValues.ProjectileSettings);

        /// <summary>How the splash hurts (Full / Part of the hit / Falls off).</summary>
        public SplashDamageStyle SplashStyle => WorkshopValues.ProjectileSettings.SplashStyle;

        /// <summary>The projectile stats' parameters, for the code generator (an automated splash percent is written as a lane's call).</summary>
        public Parameters.ParameterSet StatSettings => WorkshopValues.ProjectileSettings.Settings;

        /// <summary>The splash's percentage of the hit (Part of the hit; Falls off: at the edge).</summary>
        public int SplashPercent => WorkshopValues.ProjectileSettings.SplashPercent;

        /// <summary>Projectile.usesLocalNPCImmunity (+ localNPCHitCooldown = hit each NPC once) for a piercing projectile.</summary>
        public bool UsesLocalNPCImmunity => WorkshopValues.ProjectileSettings.UsesLocalNPCImmunity;

        /// <summary>The projectile's own sprite (image file, cut, facing, center of mass).</summary>
        public ProjectileSprite Sprite => ProjectileSprite.FromWorkshop();

        /// <summary>Direction the own sprite's art points (radians, 0 = right, Y down).</summary>
        public float SpriteFacing => WorkshopValues.SpriteFacing;

        /// <summary>Center of mass of the own sprite, as a fraction of its frame (0..1, Y down).</summary>
        public Vector2 CenterOfMass => WorkshopValues.CenterOfMass;

        /// <summary>Ticks each animation frame is shown.</summary>
        public int FrameTicks => WorkshopValues.ProjectileFrameTicks;

        public ProjectilePhysicsMode PhysicsMode => WorkshopValues.PhysicsMode;

        /// <summary>Added to velocity.Y per tick while gravity is on (px/tick², Y down).</summary>
        public float Gravity => WorkshopValues.Gravity;

        /// <summary>Simple mode: velocity.X multiplier per tick; rigid body: turned into a drag coefficient (RigidBodyPhysics.DragCoefficient).</summary>
        public float AirDrag => WorkshopValues.AirDrag;

        /// <summary>Rigid body: mass per opaque pixel.</summary>
        public float BodyWeight => WorkshopValues.BodyWeight;

        /// <summary>Rigid body: 0..1, how quickly wobbling and spinning die down.</summary>
        public float BodyStability => WorkshopValues.BodyStability;

        /// <summary>Rigid body: spin at launch, radians per tick.</summary>
        public float LaunchSpin => WorkshopValues.LaunchSpin;
    }
}
