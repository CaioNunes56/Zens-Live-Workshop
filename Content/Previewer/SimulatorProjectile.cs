using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using System;
using System.Collections.Generic;
using System.Linq;
using ZensLiveWorkshop.Content.ActionBlocks;
using ZensLiveWorkshop.Content.CodeGeneration;
using ZensLiveWorkshop.Content.Workshop;
using ZensLiveWorkshop.Content.Behavior;
using ZensLiveWorkshop.Content.Behavior.Motion;
using ZensLiveWorkshop.Content.State;

namespace ZensLiveWorkshop.Content.Previewer
{
    /// <summary>
    /// The "fake" projectile spawned in the previewer: re-simulates a Terraria projectile in the main menu, in
    /// Terraria's conventions (pixels, Y down, px/tick, one <see cref="AI"/> call per 1/60 s tick). Blocks only see it
    /// through <see cref="IBehaviorProjectile"/>; the previewer (PlayerPreviewer) also gives it the box and the owner,
    /// and reads what it needs to draw it.
    /// </summary>
    public class SimulatorProjectile : IBehaviorProjectile
    {
        /// <inheritdoc/>
        public bool RotationFollowsMotion { get; set; } = true;

        /// <summary>
        /// THIS projectile's per-projectile state, keyed by (owner, slot): trigger-limit counters (owner: the link), Delay
        /// timers, conditions' state (Branch "first N" counter; owner: the branch's condition) and any block's own slots.
        /// The generated code keeps one field per (owner, slot) (CodeGeneration.GeneratedStateFields). A new projectile
        /// starts with a new, empty store.
        /// </summary>
        private readonly StateStore _state = new();
        /// <summary>Whether the flow nodes linked straight from the Spawn event already ran (once, on the first tick).</summary>
        private bool _spawnFlowRan;
        /// <summary>
        /// This tick only: an instant action that replaces the default forces (Speed) ran, so the motion pipeline skips
        /// the default forces and the steering (MotionPipeline.ClaimsVelocity; generated: the velocitySet local). Reset at
        /// the start of every AI tick and read once, when the pipeline starts.
        /// </summary>
        private bool _velocityClaimed;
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
        private int _frameIndex;
        private int _frameTickCounter;
        /// <summary>Shape of the current sprite (null = no readable sprite, rigid-body physics falls back to Simple).</summary>
        private SpriteSilhouette _silhouette;
        /// <summary>Rigid body: angular velocity in radians per tick (screen space, positive = clockwise).</summary>
        private float _spin;
        /// <summary>Side of the square collision hitbox, centered on the projectile's position (see ProjectileHitbox).</summary>
        private int _hitboxSize;

        /// <summary>
        /// Draw rotation, in screen space. In Simple mode it follows the velocity (facing side first) while
        /// <see cref="RotationFollowsVelocity"/>, and keeps its last angle otherwise; with rigid-body physics it is the
        /// body's own angle, set in <see cref="AI"/>.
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

        /// <summary>
        /// The motion pipeline's rotation rule (stage 4): the rotation follows the motion only while the projectile
        /// moves and no block (Freeze) cleared <see cref="RotationFollowsMotion"/> this tick. The generated code tests
        /// <c>Projectile.velocity != Vector2.Zero</c> alone, which is the same rule: Freeze is an override, the last word
        /// on the velocity, so a frozen projectile always ends its stages at zero velocity.
        /// </summary>
        private bool RotationFollowsVelocity => RotationFollowsMotion && Velocity != Vector2.Zero;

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

        public SimulatorProjectile(Vector2 initialVelocity, float lifeTime)
        {
            Velocity = initialVelocity;
            LifeTime = lifeTime;
            LifetimeTicks = WeaponCompiler.LifetimeTicks(lifeTime);
            ApplySprite(WorkshopValues.RuntimeProjectileTexturePath, WorkshopValues.ProjectileSpriteCut);
            BehaviorActivity.Report(WorkshopValues.Behavior.Event(GraphEventType.Spawn));

            // Launched facing side first, with the chosen spin.
            _currentRotation = VelocityScreenAngle - Facing;
            _spin = WorkshopValues.LaunchSpin;
        }

        /// <summary>One tick of the simulation (the previewer calls it at a fixed 1/60 s step).</summary>
        public void AI()
        {
            // A dead projectile stays in the list until the previewer removes it; it no longer moves.
            if (!Active)
                return;

            AdvanceAnimation();

            // A new tick: nothing has claimed the velocity yet, and the rotation follows the motion unless a block (Freeze)
            // says otherwise during this tick.
            _velocityClaimed = false;
            RotationFollowsMotion = true;

            // Same order as the generated AI(): the graph walk (spawn-time flow nodes on the first tick, the delays and
            // repeats due this tick, the timeline pass), then the motion pipeline's stages.
            if (!_spawnFlowRan)
            {
                _spawnFlowRan = true;
                RunSpawnFlowNodes();
            }
            RunDueWaits();
            RunTimeline();
            RunMotionPipeline();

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
        /// impact blocks run (oldVelocity = <see cref="ImpactOldVelocity"/>, the cut velocity in
        /// <see cref="Velocity"/>) and the projectile dies if any of them returns true. Without impact blocks it
        /// dies, as with tModLoader's default OnTileCollide.
        /// </summary>
        private void HandleImpact()
        {
            if (!HasCollisionBounds)
                return;

            // The hitbox is centered on the draw position: its center can get this close to an edge.
            float halfHitbox = _hitboxSize / 2f;
            Vector2 contactMin = CollisionMin + new Vector2(halfHitbox);
            Vector2 contactMax = CollisionMax - new Vector2(halfHitbox);

            Vector2 oldVelocity = _currentVelocity;
            _currentVelocity.X = ClipToWalls(_center.X, _currentVelocity.X, contactMin.X, contactMax.X);
            _currentVelocity.Y = ClipToWalls(_center.Y, _currentVelocity.Y, contactMin.Y, contactMax.Y);

            if (_currentVelocity == oldVelocity)
                return;

            ImpactOldVelocity = oldVelocity;
            BehaviorActivity.Report(WorkshopValues.Behavior.Event(GraphEventType.TileImpact));

            // Same rule as the generated OnTileCollide: only impact blocks (Bounce) can keep the projectile alive.
            // It dies if an action that ran voted to kill, or if no impact block ran (none placed, all used up their
            // triggers, or only other actions such as a sound): then tModLoader's default applies.
            ImpactVotes votes = new ImpactVotes();
            EventNode impactEvent = WorkshopValues.Behavior.Event(GraphEventType.TileImpact);
            foreach (GraphLink link in WorkshopValues.Behavior.LinksFrom(impactEvent, GraphNode.ThenPin).ToList())
            {
                if (link.Limit != null)
                {
                    int triggerCount = _state.Get(link, TriggerLimit.TriggerCountSlot);
                    if (!link.Limit.TryTrigger(ref triggerCount, out bool despawnNow))
                        continue;
                    _state.Set(link, TriggerLimit.TriggerCountSlot, triggerCount);
                    votes.Kill |= despawnNow;
                }

                RunNode(link.To, votes);
            }

            bool anyBlockRan = votes.KeepAlive;
            bool killsProjectile = votes.Kill;
            if (killsProjectile || !anyBlockRan)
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
        /// The motion pipeline's stages for this tick, after the graph walk (MotionPipeline; the generated AI() writes the
        /// same stages, CodeGeneration.MotionPipelineCodeGenerator): 1. default forces, unless the tick is claimed or a
        /// timed action replacing them runs; 2. steering timed actions (not on a claimed tick); 3. override timed actions;
        /// 4. rotation: a rigid body that got no default forces still turns in the airflow while
        /// <see cref="RotationFollowsVelocity"/> (Simple mode's rotation follows the velocity in
        /// <see cref="CurrentAdjustedRotation"/>, same rule). Then the caller collides and moves.
        /// </summary>
        private void RunMotionPipeline()
        {
            BehaviorGraph graph = WorkshopValues.Behavior;
            bool velocityClaimed = _velocityClaimed;
            bool applyDefaultForces = MotionPipeline.DefaultForcesApply(graph, _elapsedTicks, velocityClaimed);

            if (applyDefaultForces)
            {
                ApplyDefaultForces();
            }

            if (!velocityClaimed)
            {
                RunMotionStage(graph, MotionStage.Steering);
            }
            RunMotionStage(graph, MotionStage.Override);

            if (!applyDefaultForces && UsesRigidBody && RotationFollowsVelocity)
            {
                StepRigidBody(applyLinear: false, gravityOn: false);
            }
        }

        /// <summary>
        /// Stage 1: gravity (when this projectile's <see cref="MotionPipeline.GravityOnSlot"/> is on) and drag. Simple mode
        /// drags only X (the falling speed is kept out of the drag) and then adds gravity, as the generated
        /// <c>velocity.X *= AirDrag; velocity.Y += Gravity;</c>; rigid body runs the full step (drag, torque, gravity).
        /// </summary>
        private void ApplyDefaultForces()
        {
            bool gravityOn = _state.Get(MotionPipeline.DefaultForces, MotionPipeline.GravityOnSlot);
            if (UsesRigidBody)
            {
                StepRigidBody(applyLinear: true, gravityOn);
                return;
            }

            float currentFallingSpeed = Velocity.Y;

            Velocity *= WorkshopValues.AirDrag;

            _currentVelocity.Y = gravityOn ? currentFallingSpeed + WorkshopValues.Gravity : currentFallingSpeed;
        }

        /// <summary>Stage 2 or 3: the stage's timed timeline actions that run this tick, in timeline order.</summary>
        private void RunMotionStage(BehaviorGraph graph, MotionStage stage)
        {
            foreach (TimedActionBlock block in MotionPipeline.StageActions(graph, stage).ToList())
            {
                if (!block.RunsOnTimelineTick(_elapsedTicks))
                    continue;

                RunAction(block);
                BehaviorActivity.Report(graph.NodeOf(block));
            }
        }

        /// <summary>Runs one action's previewer behaviour; an instant override (Speed) also claims this tick's velocity.</summary>
        private void RunAction(ActionBlock action)
        {
            action.ExecuteBehavior(this);
            if (MotionPipeline.ClaimsVelocity(action))
            {
                _velocityClaimed = true;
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

        /// <summary>The projectile dies (once): the Death event's actions run, as in the generated OnKill.</summary>
        public void Kill()
        {
            if (!Active)
                return;

            Active = false;
            EventNode deathEvent = WorkshopValues.Behavior.Event(GraphEventType.Death);
            BehaviorActivity.Report(deathEvent);
            RunChildren(deathEvent, GraphNode.ThenPin, null);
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
            ApplySprite(sprite.TexturePath, sprite.Cut);
            KeepHitboxInsideBounds();
        }

        /// <summary>Loads the image, cut, shape and hitbox of a sprite, and restarts its animation.</summary>
        private void ApplySprite(string texturePath, SpriteSheetCut cut)
        {
            Texture = PreviewTextureCache.Get(texturePath);
            _hasTexture = Texture != null;
            _spriteCut = cut;
            _frameIndex = 0;
            _frameTickCounter = 0;
            _silhouette = SpriteSilhouette.Get(texturePath, cut);

            // Same rule as the generated Projectile.width/height (ProjectileHitbox): from the drawn frame.
            Rectangle frame = SourceRectangle;
            _hitboxSize = _hasTexture ? ProjectileHitbox.SizeForFrame(frame.Width, frame.Height) : ProjectileHitbox.DefaultSize;
        }

        /// <summary>
        /// After the hitbox grew, a projectile close to an edge would overlap it, and the collision (which never
        /// reverses a move) could no longer separate them, so it is moved back inside. Previewer only: see the
        /// code-generation pattern for what happens in-game.
        /// </summary>
        private void KeepHitboxInsideBounds()
        {
            if (!HasCollisionBounds)
                return;

            float halfHitbox = _hitboxSize / 2f;
            Vector2 contactMin = CollisionMin + new Vector2(halfHitbox);
            Vector2 contactMax = CollisionMax - new Vector2(halfHitbox);
            if (contactMin.X > contactMax.X || contactMin.Y > contactMax.Y)
                return;

            _center = Vector2.Clamp(_center, contactMin, contactMax);
        }

        /// <summary>
        /// What an impact's actions decided, as in the generated OnTileCollide: an impact block that ran keeps the
        /// projectile alive (impactBlockRan) unless it kills it; a used-up limit with despawn kills it.
        /// </summary>
        private sealed class ImpactVotes
        {
            public bool KeepAlive;
            public bool Kill;
        }

        /// <summary>Runs what is linked from <paramref name="node"/>'s <paramref name="pin"/>, in order (the generated code nests the same way).</summary>
        private void RunChildren(GraphNode node, int pin, ImpactVotes votes)
        {
            if (node == null)
                return;

            foreach (GraphLink link in WorkshopValues.Behavior.LinksFrom(node, pin).ToList())
            {
                RunNode(link.To, votes);
            }
        }

        /// <summary>
        /// One node reached through a link: an action runs and then what follows it; a delay starts (or restarts) its
        /// wait; a repeat runs what follows it now and starts (or restarts) its timer and count; a branch continues on
        /// its true or false output. <paramref name="votes"/> is set while handling an
        /// impact (impact blocks need it), null otherwise.
        /// </summary>
        private void RunNode(GraphNode node, ImpactVotes votes)
        {
            BehaviorActivity.Report(node);
            switch (node)
            {
                case ActionNode actionNode:
                    ActionBlock action = actionNode.Action;
                    RunAction(action);
                    if (votes != null && action is ImpactActionBlock impactAction)
                    {
                        votes.KeepAlive = true;
                        votes.Kill |= impactAction.KillsProjectile;
                    }
                    RunChildren(actionNode, GraphNode.ThenPin, votes);
                    break;

                case DelayNode delayNode:
                    _state.Set(delayNode, DelayNode.FireTickSlot, TickRule.FireTick(_elapsedTicks, delayNode.DelayTicks));
                    break;

                case RepeatNode repeatNode:
                    StartRepeat(repeatNode);
                    RunChildren(repeatNode, GraphNode.ThenPin, votes);
                    break;

                case BranchNode branchNode:
                    // The condition reads this projectile only through IBehaviorProjectile, like its generated expression.
                    RunChildren(branchNode, branchNode.Condition.Evaluate(this) ? BranchNode.TruePin : BranchNode.FalsePin, votes);
                    break;
            }
        }

        /// <summary>The flow nodes (delays, branches, repeats) linked straight from the Spawn event: they run when the projectile spawns.</summary>
        private void RunSpawnFlowNodes()
        {
            EventNode spawnEvent = WorkshopValues.Behavior.Event(GraphEventType.Spawn);
            foreach (GraphLink link in WorkshopValues.Behavior.LinksFrom(spawnEvent, GraphNode.ThenPin).ToList())
            {
                if (link.To is FlowNode)
                {
                    RunNode(link.To, null);
                }
            }
        }

        /// <summary>
        /// Runs what follows every delay and repeat whose fire tick is this tick (<see cref="TickRule.IsDue"/>), in the
        /// graph's run order (BehaviorGraph.LinksInRunOrder, the order of the generated checks). Each wait stores the
        /// tick it fires on, so a wait started earlier in this tick (by the spawn-time flow, or by a delay or repeat
        /// that fired before it in that order) is never shortened: reached on tick T, it fires on T + N.
        /// </summary>
        private void RunDueWaits()
        {
            foreach (GraphLink link in WorkshopValues.Behavior.LinksInRunOrder())
            {
                switch (link.To)
                {
                    case DelayNode delay:
                        RunDelayIfDue(delay);
                        break;
                    case RepeatNode repeat:
                        RunRepeatIfDue(repeat);
                        break;
                }
            }
        }

        /// <summary>Generated: <c>if (delay0FireTick == elapsedTicks) { ... }</c>.</summary>
        private void RunDelayIfDue(DelayNode delay)
        {
            if (TickRule.IsDue(_state.Get(delay, DelayNode.FireTickSlot), _elapsedTicks))
            {
                RunChildren(delay, GraphNode.ThenPin, null);
            }
        }

        /// <summary>
        /// Reaching a repeat (again) restarts it: the caller runs what follows it now, and the next run (and the runs
        /// left, with a count) start over from this tick. Same as the generated statements written where the repeat is reached.
        /// </summary>
        private void StartRepeat(RepeatNode repeat)
        {
            if (!repeat.HasLaterRuns)
                return;

            if (!repeat.UntilDeath)
                _state.Set(repeat, RepeatNode.RunsLeftSlot, repeat.Times - 1);
            _state.Set(repeat, RepeatNode.NextRunTickSlot, TickRule.FireTick(_elapsedTicks, repeat.IntervalTicks));
        }

        /// <summary>
        /// A later run of a running repeat, when it is due. Generated:
        /// <c>if (repeat0NextRunTick == elapsedTicks) { if (--repeat0RunsLeft &gt; 0) { repeat0NextRunTick = elapsedTicks + N; } ... }</c>
        /// (until death: <c>repeat0NextRunTick = elapsedTicks + N;</c> unconditionally), then what follows it.
        /// </summary>
        private void RunRepeatIfDue(RepeatNode repeat)
        {
            if (!repeat.HasLaterRuns || !TickRule.IsDue(_state.Get(repeat, RepeatNode.NextRunTickSlot), _elapsedTicks))
                return;

            bool runsAgain = repeat.UntilDeath;
            if (!repeat.UntilDeath)
            {
                int runsLeft = _state.Get(repeat, RepeatNode.RunsLeftSlot) - 1;
                _state.Set(repeat, RepeatNode.RunsLeftSlot, runsLeft);
                runsAgain = runsLeft > 0;
            }
            if (runsAgain)
                _state.Set(repeat, RepeatNode.NextRunTickSlot, TickRule.FireTick(_elapsedTicks, repeat.IntervalTicks));

            BehaviorActivity.Report(repeat);
            RunChildren(repeat, GraphNode.ThenPin, null);
        }

        /// <inheritdoc/>
        public T GetState<T>(IStateOwner owner, StateSlot<T> slot) where T : struct => _state.Get(owner, slot);

        /// <inheritdoc/>
        public void SetState<T>(IStateOwner owner, StateSlot<T> slot, T value) where T : struct => _state.Set(owner, slot, value);

        /// <summary>
        /// The timeline pass: the timeline (Spawn event) actions outside the motion stages for this tick, in timeline
        /// order, exactly as the generated AI() checks them against elapsedTicks (MotionPipeline.TimelinePassActions): an
        /// instant action runs on its <see cref="ActionBlock.StartTick"/> (with what is chained after it), a timed one on
        /// every tick of its window. Timed Steering / Override actions run later, in <see cref="RunMotionPipeline"/>.
        /// Stateless: the tick alone decides, so nothing is remembered between ticks.
        /// </summary>
        private void RunTimeline()
        {
            BehaviorGraph graph = WorkshopValues.Behavior;
            foreach (ActionBlock block in MotionPipeline.TimelinePassActions(graph).ToList())
            {
                if (!block.RunsOnTimelineTick(_elapsedTicks))
                    continue;

                RunAction(block);
                ActionNode node = graph.NodeOf(block);
                BehaviorActivity.Report(node);

                // What is chained after an instant action runs once, right after it (same tick).
                if (block is InstantActionBlock)
                    RunChildren(node, GraphNode.ThenPin, null);
            }
        }
    }
}
