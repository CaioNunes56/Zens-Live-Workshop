using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using System;
using ZensLiveWorkshop.Content.CodeGeneration;
using ZensLiveWorkshop.Content.Workshop;
using ZensLiveWorkshop.Content.Behavior;
using ZensLiveWorkshop.Content.Behavior.Motion;
using ZensLiveWorkshop.Content.State;
using ZensLiveWorkshop.Content.Parameters.Automation;

namespace ZensLiveWorkshop.Content.Previewer
{
    /// <summary>
    /// The "fake" projectile spawned in the previewer: re-simulates a Terraria projectile in the main menu, in
    /// Terraria's conventions (pixels, Y down, px/tick, one <see cref="AI"/> call per 1/60 s tick). What it does comes
    /// from the shared <see cref="BehaviorRunner"/> (graph walk + motion pipeline), which it drives like Projectile.Update
    /// drives a ModProjectile's hooks; this class only adds the previewer's own world: the box as solid tiles, the
    /// spawn-relative position, the sprite, animation and drawing, and the physics of the motion pipeline's stages 1 and
    /// 4 (<see cref="IMotionBody"/>). Blocks only see it through <see cref="IBehaviorProjectile"/>; the previewer
    /// (PlayerPreviewer) also gives it the box and the owner, and reads what it needs to draw it.
    /// </summary>
    public class SimulatorProjectile : IBehaviorProjectile, IMotionBody
    {
        /// <inheritdoc/>
        public bool RotationFollowsMotion { get; set; } = true;

        /// <inheritdoc/>
        public float SplashRadius { get; set; } = WorkshopValues.ProjectileSettings.SplashRadius;

        /// <inheritdoc/>
        /// <summary>The Stats panel's Damage (what the shot projectile would deal; the menu strikes nothing).</summary>
        public int Damage => WorkshopValues.CurrentWeapon.Damage;

        /// <summary>The Stats panel's Knockback (what the shot projectile would push with).</summary>
        public float Knockback => WorkshopValues.CurrentWeapon.Knockback;

        /// <inheritdoc/>
        /// <summary>The rigid body's <see cref="_spin"/> (radians per tick, screen space, positive = clockwise).</summary>
        public float Spin
        {
            get => _spin;
            set => _spin = value;
        }

        /// <summary>
        /// THIS projectile's per-projectile state, keyed by (owner, slot): trigger-limit counters (owner: the link), Delay
        /// timers, conditions' state (Branch "first N" counter; owner: the branch's condition) and any block's own slots.
        /// The generated code keeps one field per (owner, slot) (CodeGeneration.GeneratedStateFields). A new projectile
        /// starts with a new, empty store.
        /// </summary>
        private readonly StateStore _state = new();
        /// <summary>Runs the behaviour graph on this projectile (one runner per projectile, like its state).</summary>
        private readonly BehaviorRunner _runner;
        private Vector2 _center;
        private Vector2 _currentVelocity;
        /// <summary>AI ticks run so far (see <see cref="ElapsedTicks"/>).</summary>
        private int _elapsedTicks;
        private float _currentRotation;
        /// <summary>
        /// The sprite a Transform Block switched to, or null while the projectile shows its own sprite. Its own
        /// sprite's facing and center of mass are read live from WorkshopValues, so editing them moves projectiles in
        /// flight; its image and cut are a snapshot taken at spawn, so a new cut can't break a projectile in flight.
        /// </summary>
        private ProjectileSprite _transformSprite;
        /// <summary>How the current image is cut into frames (null = whole image).</summary>
        private SpriteSheetCut _spriteCut;
        /// <summary>True when <see cref="Texture"/> holds the current sprite (false when its file couldn't be read).</summary>
        private bool _hasTexture;
        /// <summary>Projectile.tileCollide at launch (the Stats panel's "Collides with tiles"): false = the box's edges don't stop it.</summary>
        private readonly bool _collidesWithTiles = WorkshopValues.ProjectileSettings.CollidesWithTiles;
        private int _frameIndex;
        private int _frameTickCounter;
        /// <summary>Shape of the current sprite (null = no readable sprite, rigid-body physics falls back to Simple).</summary>
        private SpriteSilhouette _silhouette;
        /// <summary>Rigid body: angular velocity in radians per tick (screen space, positive = clockwise).</summary>
        private float _spin;
        /// <summary>The collision box, centered on the projectile's position (ProjectileHitbox: the current sprite's custom or automatic box).</summary>
        private ProjectileHitbox _hitbox;

        /// <summary>
        /// Draw rotation, in screen space. In Simple mode it follows the velocity (facing side first) while
        /// <see cref="MotionPipeline.RotationFollowsVelocity"/>, and keeps its last angle otherwise; with rigid-body
        /// physics it is the body's own angle, set in <see cref="AI"/>.
        /// </summary>
        public float CurrentAdjustedRotation
        {
            get
            {
                if (RotationFollowsVelocity && !UsesRigidBody)
                {
                    _currentRotation = VelocityScreenAngle - Facing;
                }
                return _currentRotation;
            }
        }

        /// <summary>The point of the current frame the projectile is drawn and rotated around: the center of mass for the user's sprite.</summary>
        public Vector2 DrawOrigin
        {
            get
            {
                Rectangle source = SourceRectangle;
                Vector2 fraction = CenterOfMassFraction;
                return new Vector2(fraction.X * source.Width, fraction.Y * source.Height);
            }
        }

        private bool UsesRigidBody => WorkshopValues.PhysicsMode == ProjectilePhysicsMode.RigidBody && _silhouette != null;

        /// <summary>The motion pipeline's rotation rule (stage 4, <see cref="MotionPipeline.RotationFollowsVelocity"/>).</summary>
        private bool RotationFollowsVelocity => MotionPipeline.RotationFollowsVelocity(this);

        /// <summary>Direction the current sprite's art points (the generated code keeps one per sprite).</summary>
        private float Facing => _transformSprite?.Facing ?? WorkshopValues.SpriteFacing;

        /// <summary>Center of mass of the current sprite, as a fraction of its frame.</summary>
        private Vector2 CenterOfMassFraction => _transformSprite?.CenterOfMass ?? WorkshopValues.CenterOfMass;

        /// <summary>Direction of travel (Y down, like Projectile.velocity.ToRotation()).</summary>
        private float VelocityScreenAngle => MathF.Atan2(Velocity.Y, Velocity.X);

        /// <inheritdoc/>
        public Vector2 Velocity
        {
            get => _currentVelocity;
            set
            {
                _currentVelocity = value;
            }
        }

        /// <summary>
        /// Projectile.Center, measured from the spawn point (the player's top-left corner) in unzoomed pixels with
        /// Y down. Not a screen position: the previewer converts it every frame, so already-spawned projectiles
        /// follow the previewer when it moves, resizes or zooms.
        /// </summary>
        public Vector2 Center => _center;

        /// <summary>Lifetime in seconds, as set when shot.</summary>
        public float LifeTime { get; }

        /// <summary>How many ticks the projectile lives: the generated Projectile.timeLeft (WeaponCompiler.LifetimeTicks).</summary>
        public int LifetimeTicks { get; }

        /// <summary>
        /// Ticks the projectile has lived: 0 during the first <see cref="AI"/> call, then one more after each (the
        /// generated <c>elapsedTicks = LifeTime - Projectile.timeLeft</c>, since timeLeft drops after AI and the tile
        /// collision). The Death event sees the final count, like OnKill.
        /// </summary>
        public int ElapsedTicks => _elapsedTicks;

        /// <summary>Time alive in seconds, from <see cref="ElapsedTicks"/> (never accumulated, so it doesn't drift).</summary>
        public float ElapsedSeconds => _elapsedTicks / (float)TickRule.TicksPerSecond;

        public Texture2D Texture { get; private set; }

        /// <summary>The collision box (frame pixels), centered on <see cref="Center"/>: the generated Projectile.width/height.</summary>
        public ProjectileHitbox Hitbox => _hitbox;

        public bool Active { get; private set; } = true;

        /// <summary>
        /// Top-left corner of the solid box the projectile lives in (the previewer box), in <see cref="Center"/>
        /// units (unzoomed, Y down). Set every frame with <see cref="SetCollisionBounds"/>, since the box can be moved,
        /// resized and zoomed. Every edge acts as a solid tile.
        /// </summary>
        public Vector2 CollisionMin { get; private set; }

        /// <summary>Bottom-right corner of the collision box, same units as <see cref="CollisionMin"/>.</summary>
        public Vector2 CollisionMax { get; private set; }

        /// <summary>False until the previewer has given the box bounds: no collision before that.</summary>
        public bool HasCollisionBounds { get; private set; }

        /// <summary>
        /// Center of the player who shot the projectile, in <see cref="Center"/> units (unzoomed, Y down): the
        /// previewer's Main.player[Projectile.owner].Center. Set every frame with <see cref="SetOwnerCenter"/>.
        /// </summary>
        public Vector2 OwnerCenter { get; private set; }

        /// <summary>
        /// Impact blocks only: the velocity from just before the collision with a box edge changed it, the previewer's
        /// equivalent of OnTileCollide's oldVelocity parameter (<see cref="Velocity"/> is the velocity after the
        /// collision, like Projectile.velocity in OnTileCollide). Y down, like <see cref="Velocity"/>.
        /// </summary>
        public Vector2 ImpactOldVelocity { get; private set; }

        /// <inheritdoc/>
        /// <summary>The previewer's world (<see cref="PreviewWorld"/>: its approximate particles and shake), in this projectile's space.</summary>
        public IBehaviorWorld World { get; }

        /// <summary>A projectile whose world effects go nowhere (<see cref="PreviewWorld.Detached"/>: no previewer draws them).</summary>
        public SimulatorProjectile(Vector2 initialVelocity, float lifeTime)
            : this(initialVelocity, lifeTime, PreviewWorld.Detached)
        {
        }

        /// <param name="world">Where particles and shakes go: the previewer's <see cref="PreviewWorld"/>.</param>
        public SimulatorProjectile(Vector2 initialVelocity, float lifeTime, IBehaviorWorld world)
        {
            World = world ?? PreviewWorld.Detached;
            Velocity = initialVelocity;
            LifeTime = lifeTime;
            LifetimeTicks = WeaponCompiler.LifetimeTicks(lifeTime);
            ApplySprite(ProjectileSprite.FromWorkshop());
            _runner = new BehaviorRunner(WorkshopValues.Behavior, this, this, BehaviorActivity.Listener);
            _runner.OnSpawn();

            // Launched facing side first, with the chosen spin.
            _currentRotation = VelocityScreenAngle - Facing;
            _spin = WorkshopValues.LaunchSpin;
        }

        /// <summary>
        /// One tick of the simulation (the previewer calls it at a fixed 1/60 s step), in Projectile.Update's order:
        /// the animation frame, the runner's AI tick (graph walk + motion stages), the tile collision with the box
        /// (OnTileCollide on an impact), the move, then the tick counts as elapsed and the lifetime is checked.
        /// </summary>
        public void AI()
        {
            // A dead projectile stays in the list until the previewer removes it; it no longer moves.
            if (!Active)
                return;

            AdvanceAnimation();

            // Automated stats this projectile owns, at its age (Workshop.StatAutomation; generated: start of AI()).
            ApplyAutomatedStats();

            // Same order as the generated AI(): the graph walk, then the motion pipeline's stages (BehaviorRunner.AI).
            _runner.AI();

            HandleImpact();

            _center += Velocity;

            // Terraria's Projectile.Update runs AI(), then the movement and tile collision, then timeLeft--: the tick
            // only counts as elapsed now, so AI and OnTileCollide saw the same ElapsedTicks (generated: elapsedTicks).
            _elapsedTicks++;

            // Lifetime over: dies like the generated projectile when Projectile.timeLeft reaches 0 (OnKill).
            if (Active && _elapsedTicks >= LifetimeTicks)
            {
                Kill();
            }

            // --- Commented-out / temporary code ---
            // (was at the end of the "no active blocks" else-branch)
            //if (Velocity.LengthSquared() < 0.01f)
            //{
            //    Velocity = Vector2.Zero;
            //}
        }

        /// <summary>Sets the collision box (see <see cref="CollisionMin"/>). Called by the previewer every frame before <see cref="AI"/>.</summary>
        /// <summary>
        /// The splash radius follows its automation lane (Workshop.StatAutomation), read at this projectile's age. The menu
        /// has no NPCs, so the damage and knockback lanes have nothing to change here (<see cref="Damage"/> reads the stat).
        /// </summary>
        private void ApplyAutomatedStats()
        {
            ProjectileStatsSettings stats = WorkshopValues.ProjectileSettings;
            if (!StatAutomation.SplashRadiusAutomated(stats))
                return;

            using (AutomationClock.At(_elapsedTicks, LifetimeTicks))
            {
                SplashRadius = stats.SplashRadius;
            }
        }

        public void SetCollisionBounds(Vector2 min, Vector2 max)
        {
            CollisionMin = min;
            CollisionMax = max;
            HasCollisionBounds = true;
        }

        /// <summary>Sets <see cref="OwnerCenter"/>. Called by the previewer every frame before <see cref="AI"/>.</summary>
        public void SetOwnerCenter(Vector2 ownerCenter)
        {
            OwnerCenter = ownerCenter;
        }

        /// <summary>
        /// Teleports the projectile by <paramref name="offset"/> (Y down), the previewer's Projectile.position += offset.
        /// Previewer only: the projectile is then kept inside the box, since its collision can't bring back a
        /// projectile that left it (in-game a teleport can land inside tiles).
        /// </summary>
        public void MoveBy(Vector2 offset)
        {
            _center += offset;
            KeepHitboxInsideBounds();
        }

        /// <summary>
        /// The previewer's version of Terraria's tile collision + ModProjectile.OnTileCollide, with the four edges of
        /// the previewer box as the solid tiles. Like Collision.TileCollision it works per axis: a velocity component
        /// that would carry the hitbox through a wall this tick is cut so the hitbox stops on it (X for the side
        /// walls, Y for floor and ceiling, both in a corner). When that changed the velocity it is an impact: the
        /// runner's OnTileCollide runs the impact actions (oldVelocity = <see cref="ImpactOldVelocity"/>, the cut
        /// velocity in <see cref="Velocity"/>) and the projectile dies when it returns true, as in tModLoader.
        /// </summary>
        private void HandleImpact()
        {
            // Like Projectile.tileCollide = false: no tile collision at all, so it flies out of the box and never has an impact.
            if (!HasCollisionBounds || !_collidesWithTiles)
                return;

            // The hitbox is centered on the draw position: its center can get this close to an edge.
            Vector2 halfHitbox = HalfHitbox;
            Vector2 contactMin = CollisionMin + halfHitbox;
            Vector2 contactMax = CollisionMax - halfHitbox;

            Vector2 oldVelocity = _currentVelocity;
            _currentVelocity.X = ClipToWalls(_center.X, _currentVelocity.X, contactMin.X, contactMax.X);
            _currentVelocity.Y = ClipToWalls(_center.Y, _currentVelocity.Y, contactMin.Y, contactMax.Y);

            if (_currentVelocity == oldVelocity)
                return;

            ImpactOldVelocity = oldVelocity;
            if (_runner.OnTileCollide())
            {
                Kill();
            }
        }

        /// <summary>
        /// One axis of the collision: the velocity that stops exactly on the wall it is moving towards, or the
        /// velocity unchanged when this tick's move stays inside. Never reverses the direction, so a projectile left
        /// outside the box (the box shrank under it) is stopped on that axis instead of being thrown back in.
        /// </summary>
        private static float ClipToWalls(float position, float velocity, float contactMin, float contactMax)
        {
            if (velocity > 0f && position + velocity > contactMax)
                return Math.Max(0f, contactMax - position);

            if (velocity < 0f && position + velocity < contactMin)
                return Math.Min(0f, contactMin - position);

            return velocity;
        }

        /// <summary>
        /// Motion pipeline stage 1 (called by the runner on a tick the default forces apply): gravity (when
        /// <paramref name="gravityOn"/>, this projectile's <see cref="MotionPipeline.GravityOnSlot"/>) and drag. Simple
        /// mode drags only X (the falling speed is kept out of the drag) and then adds gravity, as the generated
        /// <c>velocity.X *= AirDrag; velocity.Y += Gravity;</c>; rigid body runs the full step (drag, torque, gravity).
        /// </summary>
        void IMotionBody.ApplyDefaultForces(bool gravityOn)
        {
            if (UsesRigidBody)
            {
                StepRigidBody(applyLinear: true, gravityOn);
                return;
            }

            float currentFallingSpeed = Velocity.Y;

            Velocity *= WorkshopValues.AirDrag;

            _currentVelocity.Y = gravityOn ? currentFallingSpeed + WorkshopValues.Gravity : currentFallingSpeed;
        }

        /// <summary>
        /// Motion pipeline stage 4 (called by the runner every tick, after the overrides): a rigid body that got no
        /// default forces still turns in the airflow while <see cref="RotationFollowsVelocity"/>. Simple mode's rotation
        /// follows the velocity in <see cref="CurrentAdjustedRotation"/> (same rule, computed when drawn).
        /// </summary>
        void IMotionBody.ApplyRotation(bool defaultForcesRan)
        {
            if (!defaultForcesRan && UsesRigidBody && RotationFollowsVelocity)
            {
                StepRigidBody(applyLinear: false, gravityOn: false);
            }
        }

        /// <summary>Runs one <see cref="RigidBodyPhysics"/> tick (same Y-down space as the simulation, no conversion).</summary>
        private void StepRigidBody(bool applyLinear, bool gravityOn)
        {
            Vector2 centerOfMass = CenterOfMassFraction * new Vector2(_silhouette.FrameWidth, _silhouette.FrameHeight);

            RigidBodyPhysics.Step(
                ref _currentVelocity, ref _currentRotation, ref _spin,
                _silhouette, centerOfMass,
                gravityOn ? WorkshopValues.Gravity : 0f, WorkshopValues.AirDrag, WorkshopValues.BodyWeight, WorkshopValues.BodyStability,
                applyLinear);
        }

        /// <summary>Nothing to stop: the menu previewer has no NPCs and never deals damage (no tile collision change either: only Stick to enemy calls it, from On hit NPC).</summary>
        public void StopDealingDamage()
        {
        }

        /// <summary>The projectile dies (once): the Death event's actions run (the runner's OnKill), as in the generated OnKill.</summary>
        public void Kill()
        {
            if (!Active)
                return;

            Active = false;
            _runner.OnKill();
        }

        /// <summary>
        /// The part of <see cref="Texture"/> to draw this tick: the current animation frame of the current sprite,
        /// or the whole texture (single frame). Empty when there is no texture.
        /// </summary>
        public Rectangle SourceRectangle
        {
            get
            {
                if (!_hasTexture)
                    return Rectangle.Empty;

                SpriteSheetCut cut = ActiveCut;
                return cut != null ? cut.Frames[_frameIndex % cut.FrameCount] : new Rectangle(0, 0, Texture.Width, Texture.Height);
            }
        }

        /// <summary>The cut to animate with, or null when frames don't apply (no texture, no cut, single frame, or a cut made for a different image size).</summary>
        private SpriteSheetCut ActiveCut =>
            _hasTexture && _spriteCut != null && _spriteCut.IsAnimated
            && _spriteCut.SheetWidth == Texture.Width && _spriteCut.SheetHeight == Texture.Height
                ? _spriteCut
                : null;

        /// <summary>
        /// Called once per AI tick (the previewer's fixed 1/60 s step). Same rule as the generated code:
        /// if (++frameCounter &gt;= ticksPerFrame) { frameCounter = 0; frame = (frame + 1) % frameCount; }
        /// </summary>
        private void AdvanceAnimation()
        {
            SpriteSheetCut cut = ActiveCut;
            if (cut == null)
                return;

            if (++_frameTickCounter >= WorkshopValues.ProjectileFrameTicks)
            {
                _frameTickCounter = 0;
                _frameIndex = (_frameIndex + 1) % cut.FrameCount;
            }
        }

        /// <summary>
        /// Transform Block: from now on the projectile shows <paramref name="sprite"/>, with its frames, hitbox, shape
        /// (rigid body) and facing. Same as the generated SetSprite: animation restarts at frame 0 and the hitbox is
        /// resized around the same center. Nothing happens when the sprite's file can't be read.
        /// </summary>
        public void SwitchSprite(ProjectileSprite sprite)
        {
            if (sprite == null || !sprite.FileExists)
                return;

            _transformSprite = sprite;
            ApplySprite(sprite);
            KeepHitboxInsideBounds();
        }

        /// <summary>
        /// Loads the image, cut, shape and hitbox of a sprite, and restarts its animation. Only the image, cut and
        /// hitbox are taken from <paramref name="sprite"/> (a snapshot, like the generated code's per-sprite tables);
        /// the own sprite's facing and center of mass stay live reads of WorkshopValues.
        /// </summary>
        private void ApplySprite(ProjectileSprite sprite)
        {
            Texture = PreviewTextureCache.Get(sprite.TexturePath);
            _hasTexture = Texture != null;
            _spriteCut = sprite.Cut;
            _frameIndex = 0;
            _frameTickCounter = 0;
            _silhouette = SpriteSilhouette.Get(sprite.TexturePath, sprite.Cut);

            // Same rule as the generated Projectile.width/height (ProjectileHitbox.ForFrame): the sprite's custom box
            // clamped to the drawn frame, else the automatic square.
            Rectangle frame = SourceRectangle;
            _hitbox = _hasTexture ? sprite.HitboxForFrame(frame.Width, frame.Height) : ProjectileHitbox.Default;
        }

        /// <summary>Half the hitbox on each axis: how close <see cref="Center"/> can get to a wall.</summary>
        private Vector2 HalfHitbox => new Vector2(_hitbox.Width / 2f, _hitbox.Height / 2f);

        /// <summary>
        /// After the hitbox grew, a projectile close to an edge would overlap it, and the collision (which never
        /// reverses a move) could no longer separate them, so it is moved back inside. Previewer only: see the
        /// code-generation pattern for what happens in-game.
        /// </summary>
        private void KeepHitboxInsideBounds()
        {
            if (!HasCollisionBounds)
                return;

            Vector2 halfHitbox = HalfHitbox;
            Vector2 contactMin = CollisionMin + halfHitbox;
            Vector2 contactMax = CollisionMax - halfHitbox;
            if (contactMin.X > contactMax.X || contactMin.Y > contactMax.Y)
                return;

            _center = Vector2.Clamp(_center, contactMin, contactMax);
        }

        /// <inheritdoc/>
        public T GetState<T>(IStateOwner owner, StateSlot<T> slot) where T : struct => _state.Get(owner, slot);

        /// <inheritdoc/>
        public void SetState<T>(IStateOwner owner, StateSlot<T> slot, T value) where T : struct => _state.Set(owner, slot, value);
    }
}
