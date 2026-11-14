using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using ZensLiveWorkshop.Content.Behavior;
using ZensLiveWorkshop.Content.Behavior.Motion;
using ZensLiveWorkshop.Content.Parameters.Automation;
using ZensLiveWorkshop.Content.Previewer;
using ZensLiveWorkshop.Content.State;
using ZensLiveWorkshop.Content.Utilities;
using ZensLiveWorkshop.Content.Workshop;
using ZensLiveWorkshop.Content.Workshop.Definitions;

namespace ZensLiveWorkshop.Content.Projectiles
{
    /// <summary>
    /// A real Terraria <see cref="Projectile"/> as the behaviour sees it: <see cref="IBehaviorProjectile"/> (what blocks,
    /// conditions and the <see cref="BehaviorRunner"/> act on) and <see cref="IMotionBody"/> (the physics of motion stages 1
    /// and 4), so the same <c>ExecuteBehavior</c> code that runs in the previewer runs on a projectile in a world. One per
    /// projectile, owned by its <see cref="InterpreterProjectile"/> with the projectile's runner and state.
    /// <para>
    /// Every member is the generated code's Terraria member (projectile-facade pattern's table), and the physics and
    /// drawing are the generated code's (ProjectileMotionCodeGenerator), through the same helpers the previewer calls
    /// (<see cref="RigidBodyPhysics.Step"/>, <see cref="MotionPipeline.RotationFollowsVelocity"/>,
    /// <see cref="ProjectileHitbox"/>). It also owns the sprite: the own sprite or a Transform Block's, its frames, hitbox
    /// and rigid-body shape, drawn from the user's image file (not from TextureAssets.Projectile, which only holds the
    /// placeholder). See the in-world-interpreter pattern (DRAFT).
    /// </para>
    /// </summary>
    internal sealed class RealProjectileFacade : IBehaviorProjectile, IMotionBody
    {
        private readonly Projectile _projectile;
        private readonly ProjectileDefinition _definition;
        /// <summary>The real world around this projectile (its hit context is set by InterpreterProjectile.OnHitNPC).</summary>
        private readonly RealWorld _world;
        /// <summary>This projectile's state slots (the generated code's one field per (owner, slot)).</summary>
        private readonly StateStore _state = new();
        /// <summary>Projectile.timeLeft at spawn: the generated LifeTime field.</summary>
        private readonly int _lifetimeTicks;
        /// <summary>
        /// The timeLeft the projectile had when it was killed (OnKill's parameter), or null while it lives.
        /// Projectile.Kill sets timeLeft to 0 BEFORE it calls OnKill, so from then on the age is taken from here.
        /// </summary>
        private int? _timeLeftAtKill;

        /// <summary>The sprite a Transform Block switched to, or null while the projectile shows its own (read live, like the previewer).</summary>
        private ProjectileSprite _transformSprite;
        /// <summary>The current sprite's image, or null (unreadable file, or a dedicated server: no graphics device).</summary>
        private Texture2D _texture;
        /// <summary>The cut that animates <see cref="_texture"/>, or null (one frame).</summary>
        private SpriteSheetCut _activeCut;
        /// <summary>The current sprite's shape (null = Simple physics even in rigid-body mode, as in the previewer and the generated code).</summary>
        private SpriteSilhouette _silhouette;
        private int _frameIndex;
        private int _frameTickCounter;
        /// <summary>Rigid body: angular velocity, radians per tick (the generated _spin field).</summary>
        private float _spin;
        /// <summary>Projectile.damage / knockBack on the first AI tick (the shot's, with the player's bonuses): what an automated damage / knockback scales (Workshop.StatAutomation).</summary>
        private int _launchDamage;
        private float _launchKnockback;

        public RealProjectileFacade(Projectile projectile, ProjectileDefinition definition, int lifetimeTicks)
        {
            _projectile = projectile;
            _definition = definition;
            _lifetimeTicks = lifetimeTicks;
            SplashRadius = definition.SplashRadius;
            _world = new RealWorld(projectile);
        }

        // ---------------------------------------------------------------- IBehaviorProjectile

        /// <inheritdoc/>
        public Vector2 Velocity
        {
            get => _projectile.velocity;
            set => _projectile.velocity = value;
        }

        /// <inheritdoc/>
        public Vector2 Center => _projectile.Center;

        /// <inheritdoc/>
        public Vector2 OwnerCenter => Main.player[_projectile.owner].Center;

        /// <inheritdoc/>
        /// <summary>The real world (<see cref="RealWorld"/>: Terraria's Dust and camera modifiers), exactly as the generated code calls them.</summary>
        public IBehaviorWorld World => _world;

        /// <summary>OnTileCollide's oldVelocity: set by <see cref="InterpreterProjectile.OnTileCollide"/> before the runner's OnTileCollide.</summary>
        public Vector2 ImpactOldVelocity { get; set; }

        /// <summary>
        /// The generated <c>elapsedTicks = LifeTime - Projectile.timeLeft</c>: 0 during the first AI tick, the same during
        /// AI, the tile collision (OnTileCollide) and OnHitNPC of one tick, since Projectile.Update only does
        /// <c>timeLeft--</c> after them. After Projectile.Kill (which zeroes timeLeft before OnKill) it stays at the age
        /// the projectile died at, like the previewer's counter.
        /// </summary>
        public int ElapsedTicks => _lifetimeTicks - (_timeLeftAtKill ?? _projectile.timeLeft);

        /// <inheritdoc/>
        public int LifetimeTicks => _lifetimeTicks;

        /// <inheritdoc/>
        public float ElapsedSeconds => ElapsedTicks / (float)TickRule.TicksPerSecond;

        /// <inheritdoc/>
        public bool RotationFollowsMotion { get; set; } = true;

        /// <inheritdoc/>
        public float SplashRadius { get; set; }

        /// <inheritdoc/>
        public int Damage => _projectile.damage;

        /// <inheritdoc/>
        public float Knockback => _projectile.knockBack;

        /// <summary>The rigid body's spin (the generated _spin field), radians per tick, positive = clockwise.</summary>
        public float Spin
        {
            get => _spin;
            set => _spin = value;
        }

        /// <summary>
        /// Projectile.position += offset (a teleport). Sets netUpdate, like the generated code: other clients only see a
        /// teleport through a sync. Unlike the previewer, nothing keeps it out of tiles (in-game a teleport can land in them).
        /// </summary>
        public void MoveBy(Vector2 offset)
        {
            _projectile.position += offset;
            _projectile.netUpdate = true;
        }

        /// <summary>
        /// Transform Block: the generated SetSprite (animation from frame 0, hitbox resized around the same center with
        /// Projectile.Resize) plus the new image, shape and facing. Nothing happens without a readable file (previewer rule).
        /// </summary>
        public void SwitchSprite(ProjectileSprite sprite)
        {
            if (sprite == null || !sprite.FileExists)
                return;

            _transformSprite = sprite;
            ApplySprite(sprite);
        }

        /// <summary>Projectile.Kill(): its OnKill runs the Death event (InterpreterProjectile.OnKill); a second call does nothing.</summary>
        public void Kill() => _projectile.Kill();

        /// <summary>The generated statements: damage 0, infinite pierce, no tile collision (on the owner's machine: OnHitNPC).</summary>
        public void StopDealingDamage()
        {
            _projectile.damage = 0;
            _projectile.penetrate = -1;
            _projectile.tileCollide = false;
        }

        /// <inheritdoc/>
        public T GetState<T>(IStateOwner owner, StateSlot<T> slot) where T : struct => _state.Get(owner, slot);

        /// <summary>
        /// Writes this projectile's value; a Synced slot also sets Projectile.netUpdate, like the generated code, and
        /// InterpreterProjectile.SendExtraAI sends it (BehaviorStateOwners.SyncedSlots order, the generated one).
        /// </summary>
        /// <summary>This projectile's state (the in-world interpreter's SendExtraAI / ReceiveExtraAI read and write it).</summary>
        public StateStore State => _state;

        public void SetState<T>(IStateOwner owner, StateSlot<T> slot, T value) where T : struct
        {
            _state.Set(owner, slot, value);
            if (slot.IsSynced)
            {
                _projectile.netUpdate = true;
            }
        }

        // ---------------------------------------------------------------- IMotionBody (generated: AppendDefaultForces / AppendRotation)

        private bool UsesRigidBody => _definition.PhysicsMode == ProjectilePhysicsMode.RigidBody && _silhouette != null;

        /// <summary>Direction the current sprite's art points (the generated SpriteFacings[_spriteIndex]).</summary>
        private float Facing => _transformSprite?.Facing ?? _definition.SpriteFacing;

        /// <summary>Center of mass of the current sprite as a fraction of its frame.</summary>
        private Vector2 CenterOfMassFraction => _transformSprite?.CenterOfMass ?? _definition.CenterOfMass;

        /// <summary>
        /// Stage 1. Simple mode, as generated: <c>velocity.X *= AirDrag; if (gravityOn) velocity.Y += Gravity;</c> (the
        /// falling speed is kept out of the drag); rigid body: the full <see cref="RigidBodyPhysics.Step"/> on
        /// Projectile.velocity / Projectile.rotation (the generated StepRigidBody(applyLinear: true)).
        /// </summary>
        void IMotionBody.ApplyDefaultForces(bool gravityOn)
        {
            if (UsesRigidBody)
            {
                StepRigidBody(applyLinear: true, gravityOn);
                return;
            }

            _projectile.velocity.X *= _definition.AirDrag;
            if (gravityOn)
            {
                _projectile.velocity.Y += _definition.Gravity;
            }
        }

        /// <summary>
        /// Stage 4, as generated, while the rotation follows the motion (<see cref="MotionPipeline.RotationFollowsVelocity"/>):
        /// Simple mode faces the velocity, facing side first (<c>Projectile.rotation = velocity.ToRotation() - facing</c>);
        /// a rigid body that got no default forces this tick still turns in the airflow.
        /// </summary>
        void IMotionBody.ApplyRotation(bool defaultForcesRan)
        {
            if (!MotionPipeline.RotationFollowsVelocity(this))
                return;

            if (UsesRigidBody)
            {
                if (!defaultForcesRan)
                {
                    StepRigidBody(applyLinear: false, gravityOn: false);
                }
                return;
            }

            _projectile.rotation = _projectile.velocity.ToRotation() - Facing;
        }

        /// <summary>One RigidBodyPhysics tick on the real projectile (Terraria's Y-down space, no conversion).</summary>
        private void StepRigidBody(bool applyLinear, bool gravityOn)
        {
            Vector2 centerOfMass = CenterOfMassFraction * new Vector2(_silhouette.FrameWidth, _silhouette.FrameHeight);

            RigidBodyPhysics.Step(
                ref _projectile.velocity, ref _projectile.rotation, ref _spin,
                _silhouette, centerOfMass,
                gravityOn ? _definition.Gravity : 0f, _definition.AirDrag, _definition.BodyWeight, _definition.BodyStability,
                applyLinear);
        }

        // ---------------------------------------------------------------- host side (called by InterpreterProjectile)

        /// <summary>
        /// The kill happened (OnKill's timeLeft parameter, the value from before Projectile.Kill zeroed it): from now on
        /// <see cref="ElapsedTicks"/> is the age at death.
        /// </summary>
        public void MarkKilled(int timeLeft)
        {
            _timeLeftAtKill = timeLeft;
        }

        /// <summary>OnHitNPC's target and damageDone for the On hit NPC actions (World.HitEnemy / HitDamage), until <see cref="EndHit"/>.</summary>
        public void BeginHit(int enemy, int damageDone, int sourceDamage) => _world.BeginHit(enemy, damageDone, sourceDamage);

        /// <summary>After the On hit NPC actions: the other hooks have no hit context.</summary>
        public void EndHit() => _world.EndHit();

        /// <summary>
        /// Once, on the first AI tick before anything else (the previewer does it at spawn, the generated code at the start
        /// of the first AI()): the own sprite (snapshot of image and cut, hitbox, shape), the launch rotation (facing side
        /// first) and the launch spin. In AI, not OnSpawn, because OnSpawn only runs on the machine that spawns the
        /// projectile, while AI runs on every machine in multiplayer.
        /// </summary>
        public void Launch()
        {
            ApplySprite(_definition.Sprite);
            _projectile.rotation = _projectile.velocity.ToRotation() - Facing;
            _spin = _definition.LaunchSpin;
            _launchDamage = _projectile.damage;
            _launchKnockback = _projectile.knockBack;
        }

        /// <summary>
        /// Every AI tick, after <see cref="Launch"/> and before the runner: the automated stats this projectile owns, read at
        /// its age (Workshop.StatAutomation, generated twin: the start of the generated AI()). The splash radius takes the
        /// lane's value; the damage and knockback scale the launch values by the lane's value over the stat's base (the
        /// damage stays 0 once Stick to enemy stopped it).
        /// </summary>
        public void ApplyAutomatedStats()
        {
            ItemDefinition weapon = WorkshopProject.Current.Weapon;
            bool radius = _definition.SplashRadiusAutomated;
            bool damage = weapon.DamageAutomated;
            bool knockback = weapon.KnockbackAutomated;
            if (!radius && !damage && !knockback)
                return;

            using (AutomationClock.At(ElapsedTicks, _lifetimeTicks))
            {
                if (radius)
                    SplashRadius = _definition.SplashRadius;
                if (damage && _projectile.damage != 0)
                    _projectile.damage = StatAutomation.ScaledDamage(_launchDamage, weapon.Damage, weapon.BaseDamage);
                else if (damage && GetState(MotionPipeline.EnemyHold, MotionPipeline.HoldEnemySlot) != 0)
                    // Stuck in an enemy (damage 0, no contact hits): the damage its deliberate strikes use (Splash Burst,
                    // MotionPipeline.StrikeDamage) keeps following the lane.
                    SetState(MotionPipeline.EnemyHold, MotionPipeline.HeldDamageSlot, StatAutomation.ScaledDamage(_launchDamage, weapon.Damage, weapon.BaseDamage));
                if (knockback)
                    _projectile.knockBack = StatAutomation.ScaledKnockback(_launchKnockback, weapon.Knockback, weapon.BaseKnockback);
            }
        }

        /// <summary>
        /// Once per AI tick, before the runner: the frame animation, same rule as the previewer and the generated code:
        /// if (++frameCounter &gt;= ticksPerFrame) { frameCounter = 0; frame = (frame + 1) % frameCount; }
        /// Kept in this object, not Projectile.frame, so the per-type Main.projFrames (1 for this type) never applies.
        /// </summary>
        public void AdvanceAnimation()
        {
            if (_activeCut == null)
                return;

            if (++_frameTickCounter >= _definition.FrameTicks)
            {
                _frameTickCounter = 0;
                _frameIndex = (_frameIndex + 1) % _activeCut.FrameCount;
            }
        }

        /// <summary>
        /// Draws the current frame rotated around the sprite's center of mass, placed on the hitbox center (the generated
        /// PreDraw, ExampleMod's ExampleAdvancedAnimatedProjectile). The frame comes straight from the user's sheet (the
        /// cut's rectangle), as in the previewer, instead of the exported vertical strip. False when there is nothing to
        /// draw (no readable sprite): Terraria then draws the placeholder texture.
        /// </summary>
        public bool TryDraw(Color lightColor)
        {
            if (_texture == null)
                return false;

            Rectangle source = CurrentFrame;
            Vector2 origin = CenterOfMassFraction * new Vector2(source.Width, source.Height);
            Main.EntitySpriteDraw(_texture, _projectile.Center - Main.screenPosition + new Vector2(0f, _projectile.gfxOffY),
                source, _projectile.GetAlpha(lightColor), _projectile.rotation, origin, _projectile.scale, SpriteEffects.None, 0);
            return true;
        }

        /// <summary>
        /// Debug view ("Show hitboxes"): the real collision box (Projectile.width/height around Center, without the
        /// visual-only gfxOffY), drawn from PreDraw like the sprite (screen = world - Main.screenPosition).
        /// </summary>
        public void DrawHitbox()
        {
            HitboxOverlay.Draw(Main.spriteBatch,
                HitboxOverlay.CenteredOn(_projectile.Center - Main.screenPosition, _projectile.width, _projectile.height));
        }

        /// <summary>"Show damage area": the splash circle around the projectile's centre (DamageAreaOverlay), drawn from PreDraw.</summary>
        public void DrawDamageArea()
        {
            DamageAreaOverlay.Draw(Main.spriteBatch, _projectile.Center - Main.screenPosition, SplashRadius);
        }

        /// <summary>The part of the image to draw: the current frame of the animated cut, or the whole image.</summary>
        private Rectangle CurrentFrame =>
            _activeCut != null ? _activeCut.Frames[_frameIndex % _activeCut.FrameCount] : new Rectangle(0, 0, _texture.Width, _texture.Height);

        /// <summary>
        /// Loads a sprite's image (cached per file version), cut and shape, restarts its animation and resizes the hitbox
        /// around the same center (ProjectileHitbox.ForFrame: the sprite's custom box clamped to the drawn frame, else the
        /// automatic square; Default without a readable image). The box is a snapshot like the image and cut.
        /// </summary>
        private void ApplySprite(ProjectileSprite sprite)
        {
            // A dedicated server has no graphics device: no texture there. Multiplayer: the server also needs the
            // user's image file (they are only on one player's disk today, TODOS.md "Future plan").
            _texture = Main.dedServ ? null : PreviewTextureCache.Get(sprite.TexturePath);
            _activeCut = _texture != null ? sprite.AnimatedCutFor(_texture.Width, _texture.Height) : null;
            _frameIndex = 0;
            _frameTickCounter = 0;
            _silhouette = SpriteSilhouette.Get(sprite.TexturePath, sprite.Cut);

            ProjectileHitbox hitbox = ProjectileHitbox.Default;
            if (_texture != null)
            {
                Rectangle frame = CurrentFrame;
                hitbox = sprite.HitboxForFrame(frame.Width, frame.Height);
            }
            else if (Main.dedServ && ProjectileHitbox.TryGetFrameSize(sprite, out int frameWidth, out int frameHeight))
            {
                hitbox = sprite.HitboxForFrame(frameWidth, frameHeight);
            }
            _projectile.Resize(hitbox.Width, hitbox.Height);
        }
    }
}
