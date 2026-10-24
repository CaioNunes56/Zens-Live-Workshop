# Pattern: Previewer simulation (SimulatorProjectile, timing, drawing)

Status: DRAFT
Verified on: not yet tested in-game as a pattern. Written from the code after Phase 1 step 5 (Y-down simulation +
`IBehaviorProjectile`), 2026-10-23; compiles on tModLoader TML_2026_08. Behaviour checked headless: a per-tick trace
of 6 scenarios is identical before and after the Y-down switch (see behavior-graph.md "Checking previewer behaviour").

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
while (_accumulatedTime >= FixedTimeStep) { foreach (var p in _displayProjectiles) p.AI(FixedTimeStep); _accumulatedTime -= FixedTimeStep; }

// Draw: simulation offset -> screen, no Y flip (both Y down).
spriteBatch.Draw(proj.Texture, _projectileSpawnPoint + proj.Center * _zoom, proj.SourceRectangle, Color.Azure,
                 proj.CurrentAdjustedRotation, proj.DrawOrigin, _zoom, SpriteEffects.None, 0f);
```

`SimulatorProjectile.AI(deltaTime)`, in this order (the generated `AI()` has the same order):
1. `ElapsedSeconds += deltaTime`; advance the animation frame.
2. First tick only: flow nodes straight on Spawn. Then count the delays down (`TickDelays`).
3. Timeline: every Spawn action with `ElapsedSeconds >= StartTime` that isn't used up runs `ExecuteBehavior(this)`
   (instant: once, then its chain; timed: every tick until `StartTime + Duration`).
4. While a timeline block is active it owns the velocity (rigid body still turns the body unless
   `RotationFollowsMotion` is false). Otherwise: `RotationFollowsMotion = true`, then Simple mode
   (`velocity.X`-only drag: `v *= AirDrag` but `v.Y` keeps its pre-drag value, then `v.Y += Gravity`) or
   `RigidBodyPhysics.Step(ref velocity, ...)`.
5. `HandleImpact`: per-axis clip against the box (`ClipToWalls`), impact actions on a change (action-blocks-impact.md).
6. `Center += Velocity`; lifetime over: `Kill()` (Death event).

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
  `RotationFollowsMotion`); rigid body uses the body angle that `RigidBodyPhysics.Step` integrates (`_spin`,
  radians/tick, positive = clockwise). Both start at `atan2 - Facing` in the constructor; rigid body adds `LaunchSpin`.
- **Rigid body needs a readable sprite:** `UsesRigidBody` is false when `SpriteSilhouette.Get` returned null (no
  file), and the projectile falls back to Simple.
- **Sprite and hitbox:** `ApplySprite` loads texture, cut, silhouette and the square hitbox
  (`ProjectileHitbox.SizeForFrame`). `SwitchSprite` (Transform Block) re-applies and then keeps the hitbox inside the
  box. `Facing` and center of mass of the own sprite are read live from `WorkshopValues`; the image/cut are a
  snapshot from spawn.
- **Previewer-only corrections:** `MoveBy` and `SwitchSprite` clamp the hitbox back inside the box
  (`KeepHitboxInsideBounds`), because the per-axis clip never reverses a move. In-game a teleport can land in tiles.
- **Removal:** `PlayerPreviewer` drops a projectile when it is dead, its lifetime is over, or its screen position is
  outside the box (safety net for a box that shrank or a bounce that overshot).
- **Per-projectile state** (trigger counts, delay timers, branch counts, consumed blocks) lives on
  `SimulatorProjectile` keyed by graph object, never on the shared block instances.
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
- Content/Previewer/SimulatorProjectile.cs (AI, HandleImpact, ClipToWalls, StepRigidBody, SwitchSprite, RunNode)
- Content/Previewer/PlayerPreviewer.cs (DrawProjectile, ToScreenPosition, ToSimulationBounds, DrawPlayerSwinging: spawn point)
- Content/Previewer/MenuTimeTracker.cs, Content/Previewer/PlayerPreviewerBox.cs (resizeable wrapper)
- Content/Workshop/RigidBodyPhysics.cs, SpriteSilhouette.cs, ProjectileHitbox.cs, UserDirection.cs
- Content/Behavior/IBehaviorProjectile.cs (what blocks see)
