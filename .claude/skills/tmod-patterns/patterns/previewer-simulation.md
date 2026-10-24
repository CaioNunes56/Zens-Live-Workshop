# Pattern: Previewer simulation (SimulatorProjectile, timing, drawing)

Status: DRAFT
Verified on: not yet tested in-game as a pattern. Written from the code after Phase 1 step 5 (Y-down simulation +
`IBehaviorProjectile`), 2026-10-23; compiles on tModLoader TML_2026_08. Behaviour checked headless: a per-tick trace
of 6 scenarios is identical before and after the Y-down switch (see behavior-graph.md "Checking previewer behaviour").
Steps 3-4 re-written for the motion pipeline (Phase 1 step 9, 2026-10-24, motion-pipeline.md): previewer and compiled
generated code match tick by tick (position, velocity, rotation, spin) in 15 motion scenarios (scratchpad `motioncheck`).

## Use when
Changing how the menu previewer moves, collides, rotates, animates or draws its projectiles: `SimulatorProjectile`
(the simulated projectile) and `PlayerPreviewer.DrawProjectile` (spawning, fixed timestep, collision box, drawing).
Anything changed here needs its twin in the generated code (code-generation.md).

## Don't use when
- Writing what a block does: use `ExecuteBehavior(IBehaviorProjectile)` (action-blocks.md, projectile-facade.md).
  Blocks never touch `SimulatorProjectile` or `PlayerPreviewer`.
- Changing the order events/actions/flow nodes run in: that is the graph walk (behavior-graph.md), mirrored by
  `BehaviorCodeGenerator`.

## Code
```csharp
// PlayerPreviewer.DrawProjectile (every UI frame)
if (_uiAnimationTimer == 0)                                    // one projectile per swing
{
    // The shooting angle is set Y up (counter-clockwise on screen); the simulation is Y down.
    SimulatorProjectile proj = new(UserDirection.ToScreen(WorkshopValues.PreviewerShootingAngle), WorkshopValues.Lifetime);
    proj.Velocity *= WorkshopValues.SpeedMultiplier;           // px/tick (exported as Item.shootSpeed)
    _displayProjectiles.Add(proj);
}

// The box and the owner are re-read EVERY frame (the previewer can move, resize, zoom): simulation units.
ToSimulationBounds(_previewerArea, out Vector2 collisionMin, out Vector2 collisionMax);   // top-left, bottom-right
Vector2 ownerCenter = _previewPlayer.Size * new Vector2(0.5f, 0.5f);                    // spawn point = player top-left
foreach (SimulatorProjectile p in _displayProjectiles) { p.SetCollisionBounds(collisionMin, collisionMax); p.SetOwnerCenter(ownerCenter); }

// Fixed timestep: one AI() per 1/60 s, like one Terraria tick.
_accumulatedTime += deltaTime;                                 // MenuTimeTracker.GetDeltaTime()
while (_accumulatedTime >= FixedTimeStep) { foreach (var p in _displayProjectiles) p.AI(); _accumulatedTime -= FixedTimeStep; }

// Draw: simulation offset -> screen, no Y flip (both Y down).
spriteBatch.Draw(proj.Texture, _projectileSpawnPoint + proj.Center * _zoom, proj.SourceRectangle, Color.Azure,
                 proj.CurrentAdjustedRotation, proj.DrawOrigin, _zoom, SpriteEffects.None, 0f);
```

`SimulatorProjectile.AI()` (one tick; `PlayerPreviewer` calls it at a fixed 1/60 s step), in this order (the
generated `AI()` has the same order). `ElapsedTicks` is the generated `elapsedTicks` (`LifeTime - Projectile.timeLeft`):
0 during the first call.
1. Advance the animation frame. Reset the tick's flags: no velocity claim yet, `RotationFollowsMotion = true`.
2. First tick only: flow nodes straight on Spawn. Then the delays and repeats due this tick (`RunDueWaits`, in
   `BehaviorGraph.LinksInRunOrder()` order; each stores the tick it fires on, `TickRule`: reached on tick T, a wait of
   N fires on T + N; a repeat re-arms and runs its chain).
3. Timeline pass (`RunTimeline`, stateless, in timeline order): each Spawn action in
   `MotionPipeline.TimelinePassActions` (instant actions, and timed actions outside the Steering/Override stages) with
   `RunsOnTimelineTick(ElapsedTicks)` runs (instant: `ElapsedTicks == StartTick`, then its chain; timed:
   `StartTick..EndTick`). These are the numbers the generated guards write (`ActionBlock.StartTick` /
   `TimedActionBlock.EndTick`). Every action run in AI goes through `RunAction`, which also records a velocity claim
   (`MotionPipeline.ClaimsVelocity`: an instant override such as Speed).
4. Motion pipeline (`RunMotionPipeline`, motion-pipeline.md): 1. default forces unless the tick is claimed or a timed
   action that `ReplacesDefaultForces` runs this tick (`MotionPipeline.DefaultForcesApply`): Simple mode
   (`velocity.X`-only drag: `v *= AirDrag` but `v.Y` keeps its pre-drag value, then `v.Y += Gravity` if the
   `GravityOnSlot` is on) or `RigidBodyPhysics.Step(applyLinear: true)` (gravity 0 when off); 2. timed Steering actions
   (not on a claimed tick); 3. timed Override actions; 4. a rigid body that got no default forces still turns in the
   airflow (`Step(applyLinear: false)`) while `RotationFollowsVelocity`.
5. `HandleImpact`: per-axis clip against the box (`ClipToWalls`), impact actions on a change (action-blocks-impact.md).
6. `Center += Velocity`; then `ElapsedTicks++` (Terraria's `Projectile.Update` runs `AI()`, then `HandleMovement`
   with the tile collision / `OnTileCollide`, then `timeLeft--`: decompiled tModLoader.dll, `Projectile.Update`);
   `ElapsedTicks >= LifetimeTicks` (`WeaponCompiler.LifetimeTicks`, the generated `timeLeft`): `Kill()` (Death event).

## Why it works / undocumented details
- **Conventions (Terraria's):** pixels, **Y down**, velocities in px/tick, angles clockwise (SpriteBatch rotation,
  `Projectile.rotation`). `Center` is the hitbox center measured from the spawn point (the player's top-left corner,
  `_projectileSpawnPoint`) in **unzoomed** pixels. It is not a screen position: `ToScreenPosition` converts it every
  frame with the current spawn point and zoom, so projectiles in flight follow the previewer when it moves, resizes or
  zooms. `ToSimulationBounds` is its inverse for the box. Keep this "offset from spawn" origin: a screen- or
  world-anchored position would break that.
- **User-facing directions** are counter-clockwise, Y up (CircularSlider, `WorkshopValues.PreviewerShootingAngle`).
  They are converted once with `UserDirection.ToScreen`: at launch here, and in the block that computes the vector
  (`DirectionParameter.ToScreenVector`, used by SpeedBlock.GetVelocity and TeleportBlock.GetOffset). `TransformBlock`
  facing negates the slider angle (facing is already a Y-down angle).
- **Rotation:** Simple mode draws `atan2(v.Y, v.X) - Facing` (recomputed in `CurrentAdjustedRotation` while
  `RotationFollowsVelocity` = `RotationFollowsMotion && Velocity != Vector2.Zero`, otherwise the last angle is kept;
  the generated code tests `velocity != Vector2.Zero` alone, the same rule since Freeze is an override and always ends
  at zero velocity); rigid body uses the body angle that `RigidBodyPhysics.Step` integrates (`_spin`,
  radians/tick, positive = clockwise). Both start at `atan2 - Facing` in the constructor; rigid body adds `LaunchSpin`.
- **Rigid body needs a readable sprite:** `UsesRigidBody` is false when `SpriteSilhouette.Get` returned null (no
  file), and the projectile falls back to Simple.
- **Sprite and hitbox:** `ApplySprite` loads texture, cut, silhouette and the square hitbox
  (`ProjectileHitbox.SizeForFrame`). `SwitchSprite` (Transform Block) re-applies and then keeps the hitbox inside the
  box. `Facing` and center of mass of the own sprite are read live from `WorkshopValues`; the image/cut are a
  snapshot from spawn.
- **Previewer-only corrections:** `MoveBy` and `SwitchSprite` clamp the hitbox back inside the box
  (`KeepHitboxInsideBounds`), because the per-axis clip never reverses a move. In-game a teleport can land in tiles.
- **Removal:** `PlayerPreviewer` drops a projectile when it is dead (the lifetime kills it) or its screen position is
  outside the box (safety net for a box that shrank or a bounce that overshot).
- **Time is an integer tick count**, never accumulated seconds (adding 1/60f drifts: 66 additions stay below 1.1, so
  a block at 1.1 s ran a tick late). `ElapsedSeconds` is derived (`ElapsedTicks / 60f`). Compare ticks with the tick
  numbers the generator writes, not seconds.
- **Per-projectile state** (trigger counts, delay and repeat timers, conditions' counters, blocks' own slots) lives in the projectile's
  `StateStore`, keyed by (owner, slot), never on the shared block instances (state-slots.md). `_spawnFlowRan` is the
  one plain flag left (see behavior-graph.md).
- `MenuTimeTracker.GetDeltaTime` is a Stopwatch delta, clamped to 1/60 s after a hitch (> 0.1 s), so a pause doesn't
  make the accumulator run hundreds of ticks.

## Common mistakes (compile but fail in-game)
- Flipping Y anywhere in the simulation, a block, or the drawing: everything is already Y down. Only user-entered
  counter-clockwise directions are converted, once, with `UserDirection.ToScreen`.
- Caching the collision box or owner center at spawn: the previewer can move/resize/zoom while projectiles fly.
- Storing a screen position on the projectile: it stops following the previewer and zoom changes its speed.
- Changing the AI order or a formula without the generated twin (ProjectileMotionCodeGenerator, WeaponCompiler,
  BehaviorCodeGenerator): the exported weapon flies differently.
- Adding something a block needs as a `SimulatorProjectile`-only member: add it to `IBehaviorProjectile` instead
  (projectile-facade.md).

## Real examples in this repo
- Content/Previewer/SimulatorProjectile.cs (AI, RunTimeline, RunAction, RunMotionPipeline/ApplyDefaultForces/RunMotionStage, RunDueWaits/RunRepeatIfDue, HandleImpact, ClipToWalls, StepRigidBody, SwitchSprite, RunNode)
- Content/ActionBlocks/ActionBlock.cs (StartTick, EndTick, RunsOnTimelineTick, MotionStage, ReplacesDefaultForces)
- Content/Behavior/Motion/MotionPipeline.cs, MotionStage.cs (the stage rules both sides share; motion-pipeline.md)
- Content/Previewer/PlayerPreviewer.cs (DrawProjectile, ToScreenPosition, ToSimulationBounds, DrawPlayerSwinging: spawn point)
- Content/Previewer/MenuTimeTracker.cs, Content/Previewer/PlayerPreviewerBox.cs (resizeable wrapper)
- Content/Workshop/RigidBodyPhysics.cs, SpriteSilhouette.cs, ProjectileHitbox.cs, UserDirection.cs
- Content/Behavior/IBehaviorProjectile.cs (what blocks see)
