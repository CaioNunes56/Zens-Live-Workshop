using Microsoft.Xna.Framework;
using ZensLiveWorkshop.Content.State;
using ZensLiveWorkshop.Content.Workshop;

namespace ZensLiveWorkshop.Content.Behavior
{
    /// <summary>
    /// The projectile a behaviour runs on: what action blocks (<see cref="ActionBlocks.ActionBlock.ExecuteBehavior"/>),
    /// the flow nodes' conditions and the <see cref="BehaviorRunner"/> (state, ticks) read and change. Every member has the meaning of the Terraria member named in its
    /// summary, in Terraria's units: pixels, Y down, velocities in pixels per tick, angles clockwise.
    /// <para>
    /// Implemented by the previewer's SimulatorProjectile and, in a world, by Projectiles.RealProjectileFacade (a wrapper around a real Terraria
    /// <c>Projectile</c>, the in-world interpreter, ARCHITECTURE_REVIEW.md section 6), so a block
    /// written against it runs in both. Add a member only when a block needs it, with its Terraria meaning.
    /// </para>
    /// </summary>
    public interface IBehaviorProjectile
    {
        /// <summary>Projectile.velocity: pixels per tick, Y down. Setting it replaces the velocity (the next move uses it).</summary>
        Vector2 Velocity { get; set; }

        /// <summary>
        /// Projectile.Center: the center of the hitbox. Only differences and moves are meaningful: the previewer
        /// measures it from the spawn point, a real projectile in world coordinates.
        /// </summary>
        Vector2 Center { get; }

        /// <summary>Main.player[Projectile.owner].Center, in the same space as <see cref="Center"/>.</summary>
        Vector2 OwnerCenter { get; }

        /// <summary>
        /// What is around the projectile (particles, the camera; later enemies and the cursor), in the same space as
        /// <see cref="Center"/>: one member instead of one per effect (<see cref="IBehaviorWorld"/>). Never null on a
        /// projectile the runner drives; SoundBlock's edit-time preview calls ExecuteBehavior(null), so a block that uses
        /// the world must never be previewed that way.
        /// </summary>
        IBehaviorWorld World { get; }

        /// <summary>
        /// OnTileCollide's oldVelocity: the velocity from just before the tile collision cut it. Only meaningful while
        /// impact actions run (<see cref="Velocity"/> is then the velocity after the collision, as in OnTileCollide).
        /// </summary>
        Vector2 ImpactOldVelocity { get; }

        /// <summary>
        /// Ticks the projectile has lived: the generated code's <c>elapsedTicks</c> (<c>LifeTime - Projectile.timeLeft</c>).
        /// Counted, never accumulated from seconds, so comparisons with tick numbers are exact.
        /// </summary>
        int ElapsedTicks { get; }

        /// <summary>
        /// The projectile's whole life in ticks (its Projectile.timeLeft at spawn, the generated LifeTime). With
        /// <see cref="ElapsedTicks"/> it sets the automation clock: an automated parameter reads its lane at
        /// ElapsedTicks / LifetimeTicks (Parameters.Automation.AutomationClock, Plans/AutomationTracks.md).
        /// </summary>
        int LifetimeTicks { get; }

        /// <summary>Time alive in seconds: <see cref="ElapsedTicks"/> / 60 (derived, for display and second-based settings).</summary>
        float ElapsedSeconds { get; }

        /// <summary>
        /// True while the rotation follows the motion (the velocity in Simple mode, the airflow with rigid-body physics).
        /// The Freeze Block sets it false on the ticks it holds the projectile, so the rotation stays put; it turns
        /// true again on a tick without an active timeline block.
        /// </summary>
        bool RotationFollowsMotion { get; set; }

        /// <summary>
        /// The rigid body's angular velocity, radians per tick, positive = clockwise on screen (Y down; the Launch Spin
        /// slider's unit and sign, RigidBodyPhysics): the generated <c>_spin</c> field. Damped by Stability and turned
        /// into the airflow by the drag torque every rigid-body step; meaningless in Simple physics (the rotation follows
        /// the velocity there). The Spin Block adds to it.
        /// </summary>
        float Spin { get; set; }

        /// <summary>
        /// This projectile's splash area radius (pixels; 0 = none), started from the Stats panel's "Splash radius" and read
        /// by the splash rule (Targets.SplashDamage) every time it hits: a value the projectile owns, so a later block or
        /// automation track can grow it in flight. Generated: the <c>splashRadius</c> field.
        /// </summary>
        float SplashRadius { get; set; }

        /// <summary>
        /// Projectile.damage: the damage the projectile deals (the weapon's, when shot). The base of a Splash Burst or Damage
        /// Pulse (no hit to take it from). Menu: the Stats panel's Damage (the menu deals none).
        /// </summary>
        int Damage { get; }

        /// <summary>
        /// Projectile.knockBack: the knockback the projectile deals (the weapon's, when shot). The base of a Wave Block's
        /// knockback. Menu: the Stats panel's Knockback.
        /// </summary>
        float Knockback { get; }

        /// <summary>Projectile.position += offset (a teleport: the velocity is kept). A real projectile also sets netUpdate.</summary>
        void MoveBy(Vector2 offset);

        /// <summary>
        /// Switches to another sprite: image, frames, hitbox (resized around the same center), rigid-body shape and
        /// facing, as the generated SetSprite does. Does nothing when the sprite's file can't be read.
        /// </summary>
        void SwitchSprite(ProjectileSprite sprite);

        /// <summary>Projectile.Kill(): dies once, running the Death event's actions (OnKill).</summary>
        void Kill();

        /// <summary>
        /// Stops hitting anything (Stick to enemy: the hit that sticks is its last): <c>Projectile.damage = 0;
        /// Projectile.penetrate = -1; Projectile.tileCollide = false;</c> (ExampleJavelinProjectile sets damage and
        /// tileCollide the same way; penetrate -1 so running out of pierce never kills it). Nothing to do in the menu
        /// previewer (it never deals damage).
        /// </summary>
        void StopDealingDamage();

        /// <summary>
        /// This projectile's value of <paramref name="owner"/>'s <paramref name="slot"/> (the slot's initial value until
        /// written). The previewer keeps a StateStore per projectile; a real-Projectile wrapper keeps one on its
        /// ModProjectile instance (one per projectile). The generated code reads the matching field instead.
        /// </summary>
        T GetState<T>(IStateOwner owner, StateSlot<T> slot) where T : struct;

        /// <summary>
        /// Writes this projectile's value of <paramref name="owner"/>'s <paramref name="slot"/>. A real-Projectile wrapper
        /// also sets Projectile.netUpdate for a <see cref="StateSync.Synced"/> slot, like the generated code.
        /// </summary>
        void SetState<T>(IStateOwner owner, StateSlot<T> slot, T value) where T : struct;
    }
}
