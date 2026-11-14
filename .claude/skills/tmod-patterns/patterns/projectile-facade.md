# Pattern: Projectile facade (IBehaviorProjectile): what blocks and conditions act on

Status: DRAFT
Verified on: not yet tested in-game. Introduced in Phase 1 step 5 (2026-10-23), compiles on tModLoader TML_2026_08;
the 8 existing blocks use it and a headless previewer trace is identical to the pre-facade build. Second implementation
(2026-11-08, in-world spike): `RealProjectileFacade` over a real `Projectile`, traced headless against the previewer in
9 scenarios (in-world-interpreter.md), not run in-game yet.

## Use when
- Writing a block's previewer logic (`ActionBlock.ExecuteBehavior(IBehaviorProjectile projectile)`).
- Writing a condition that reads the projectile (`BehaviorCondition.Evaluate(IBehaviorProjectile)`, conditions.md).
- The shared `BehaviorRunner` (behavior-runner.md) also reads the projectile only through this facade (state slots,
  `ElapsedTicks`, `RotationFollowsMotion`, `ImpactOldVelocity`), plus `IMotionBody` for the physics.
- A block needs something the facade doesn't have yet: add the member here (see "Adding a member").

## Don't use when
- Drawing, collision bounds, spawning, lifetime bookkeeping: those are the previewer's own business
  (`SimulatorProjectile` / `PlayerPreviewer`, previewer-simulation.md), not part of the facade.
- The physics of the motion stages (default forces, rotation step): `Behavior.Motion.IMotionBody`, called only by the
  runner (behavior-runner.md). Kept off the facade so blocks can't apply gravity/drag themselves.
- Node highlighting and other display-only hooks: `IBehaviorRunListener` (behavior-runner.md), never the facade.
- Defining per-projectile state: declare a `StateSlot` on the owner (state-slots.md); the facade only reads and
  writes it (`GetState` / `SetState`), it gets no member per piece of state.

## Code
```csharp
// Content/Behavior/IBehaviorProjectile.cs (namespace ZensLiveWorkshop.Content.Behavior)
public interface IBehaviorProjectile
{
    Vector2 Velocity { get; set; }          // Projectile.velocity (px/tick, Y down)
    Vector2 Center { get; }                 // Projectile.Center (hitbox center; previewer: from the spawn point)
    Vector2 OwnerCenter { get; }            // Main.player[Projectile.owner].Center, same space as Center
    IBehaviorWorld World { get; }           // what is AROUND the projectile: dust, camera shake (behavior-world.md)
    Vector2 ImpactOldVelocity { get; }      // OnTileCollide's oldVelocity (only while impact actions run)
    int ElapsedTicks { get; }               // generated elapsedTicks = LifeTime - Projectile.timeLeft (0 on the first AI tick)
    int LifetimeTicks { get; }              // Projectile.timeLeft at spawn (the generated LifeTime): with ElapsedTicks, the automation clock
    float ElapsedSeconds { get; }           // ElapsedTicks / 60 (derived)
    bool RotationFollowsMotion { get; set; }// false = keep the rotation this tick (Freeze)
    int Damage { get; }                     // Projectile.damage (menu: the Stats panel's Damage)
    float Knockback { get; }                // Projectile.knockBack (menu: the Stats panel's Knockback; 2026-11-14, Wave Block)
    void MoveBy(Vector2 offset);            // Projectile.position += offset (+ netUpdate in a real wrapper)
    void SwitchSprite(ProjectileSprite sprite); // the generated SetSprite(index)
    void Kill();                            // Projectile.Kill() -> Death event (OnKill)
    T GetState<T>(IStateOwner owner, StateSlot<T> slot) where T : struct;          // per-projectile state (state-slots.md)
    void SetState<T>(IStateOwner owner, StateSlot<T> slot, T value) where T : struct;
}

// A block (previewer side) reads like the Terraria code it generates (RecallBlock):
public override void ExecuteBehavior(IBehaviorProjectile projectile)
{
    Vector2 toOwner = projectile.OwnerCenter - projectile.Center;   // generated: Main.player[Projectile.owner].Center - Projectile.Center
    float distance = toOwner.Length();
    if (CatchOnReturn && distance <= CatchRadius) { projectile.Kill(); return; }   // generated: Projectile.Kill()
    if (distance <= MinSteerDistance) return;
    projectile.Velocity = Vector2.Lerp(projectile.Velocity, toOwner / distance * ReturnSpeed, TurnAmount); // <BEHAVIOUR>
}
```

### Adding a member
1. Only when a block or condition needs it now (no speculative members). Name it after the Terraria member and give
   it that member's meaning and units (Y down, px/tick, radians clockwise) in its `<summary>`.
2. Implement it in `SimulatorProjectile` (public, `/// <inheritdoc/>` or a summary saying how the previewer gets it).
3. Implement it in `RealProjectileFacade` (Content/Projectiles, in-world-interpreter.md) with the Terraria member, and
   write both in the table below. If it can't be done with a real
   projectile, it doesn't belong in the facade.
4. Update this file's table and the block's generated code to use the same Terraria member.

| Member | SimulatorProjectile | RealProjectileFacade (in world, DRAFT: headless-traced, not run in-game) | Used by |
|---|---|---|---|
| `Velocity` | `_currentVelocity` | `Projectile.velocity` | Speed, Freeze, Recall, Bounce, Teleport (blink), SpeedAtLeastCondition |
| `Center` | `_center`, offset from the spawn point | `Projectile.Center` (world coordinates) | Recall, Teleport (to owner) |
| `OwnerCenter` | set each frame by `PlayerPreviewer` (`SetOwnerCenter`) | `Main.player[Projectile.owner].Center` | Recall, Teleport (to owner) |
| `ImpactOldVelocity` | velocity before `HandleImpact` cut it, set before `BehaviorRunner.OnTileCollide()` | the `oldVelocity` passed to `OnTileCollide` (HandleMovement's velocity after AI), set by `InterpreterProjectile.OnTileCollide` before `BehaviorRunner.OnTileCollide()` | Bounce |
| `ElapsedTicks` | integer counter, +1 after each `AI()` (after movement and collision, like `timeLeft--`) | `LifeTime - Projectile.timeLeft` (LifeTime = timeLeft set in SetDefaults); after `Projectile.Kill` (which zeroes timeLeft before OnKill) `LifeTime - <OnKill's timeLeft>` (`MarkKilled`) | ElapsedAtLeastCondition (`ThresholdTicks`); the runner (timeline, waits) |
| `ElapsedSeconds` | `ElapsedTicks / 60f` | same | display |
| `GetState` / `SetState` | the projectile's `StateStore`, keyed (owner, slot) | a `StateStore` in the facade (one per projectile: one ModProjectile instance per projectile); `SetState` of a Synced slot also sets `Projectile.netUpdate = true`; `InterpreterProjectile.SendExtraAI` / `ReceiveExtraAI` send the Synced slots in `BehaviorStateOwners.SyncedSlots` order (2026-11-13), the generated order | FirstTimesCondition, any block or condition declaring slots; the runner (Delay/Repeat ticks, trigger counts, `GravityOnSlot`) |
| `RotationFollowsMotion` | reset to true by `BehaviorRunner.AI()` at the start of every tick; the rotation stage follows the motion while `RotationFollowsMotion && Velocity != Vector2.Zero` (motion-pipeline.md) | a property the facade's `ApplyRotation` reads through `MotionPipeline.RotationFollowsVelocity` (generated code: `velocity != Vector2.Zero` alone, the same rule since Freeze is an override and ends at zero velocity) | Freeze; the runner (reset), `MotionPipeline.RotationFollowsVelocity` |
| `MoveBy` | `_center += offset`, then clamp into the box | `Projectile.position += offset; Projectile.netUpdate = true;` (no clamp: can land in tiles) | Teleport |
| `SwitchSprite` | `ApplySprite` + clamp | the generated `SetSprite` (frame 0, `Projectile.Resize(hitbox, hitbox)`) + new texture, cut, silhouette, facing; nothing without a readable file | Transform |
| `StopDealingDamage` (2026-11-13) | nothing (the menu never deals damage) | `Projectile.damage = 0; penetrate = -1; tileCollide = false;` (IL of `Projectile.Damage`: NPC hits only while `damage > 0`; ExampleJavelinProjectile) | Stick to enemy (saves the damage first in `MotionPipeline.HeldDamageSlot`, for `MotionPipeline.StrikeDamage`) |
| `SplashRadius` (2026-11-13) | started from `WorkshopValues.ProjectileSettings.SplashRadius` | started from `ProjectileDefinition.SplashRadius` (generated: the `splashRadius` field) | SplashDamage (read on every hit), "Show damage area"; a later block / automation track writes it (Plans/BlackHole.md) |
| `Damage` (2026-11-13) | the Stats panel's Damage (`WorkshopValues.CurrentWeapon.Damage`; the menu strikes nothing) | `Projectile.damage` | Splash Burst (the splash's base) |
| `Spin` (2026-11-13) | `_spin` (rigid body angular velocity, radians per tick, + = clockwise) | `_spin` (the generated `_spin` field, `ProjectileMotionCodeGenerator.SpinField`) | Spin Block (adds, clamped to `RigidBodyPhysics.MaxSpin`); meaningless in Simple physics |
| `Kill` | `Active = false`, then `BehaviorRunner.OnKill()` (Death event), once | `Projectile.Kill()` (returns early when inactive; its `OnKill` calls `BehaviorRunner.OnKill()`) | Recall (catch) |
| `World` | `PreviewWorld` given by `PlayerPreviewer` (3-argument constructor; `PreviewWorld.Detached` with 2 arguments): the previewer's approximate particles and shake | `RealWorld`: `Dust.NewDustPerfect`, `PunchCameraModifier` (arena: `StageCamera.AddShake`) | Particles, Screen shake (behavior-world.md: its members have their own table) |

## Why it works / undocumented details
- Blocks are shared, stateless templates run on every projectile; the facade is the only projectile they see, so the
  in-world interpreter (ARCHITECTURE_REVIEW.md section 6, Path B: `InterpreterProjectile`) runs the same `ExecuteBehavior` on a real
  projectile through `RealProjectileFacade`. Nothing in Content/ActionBlocks references Content/Previewer any more.
- The facade lives in Content/Behavior (the graph's namespace), which depends only on Content/Workshop domain types
  (`ProjectileSprite`), not on the previewer or UI.
- Everything is Terraria's convention because the simulation itself is (previewer-simulation.md). A wrapper needs no
  conversion; only user-entered counter-clockwise directions are converted, by the block, with `UserDirection`.
- `MoveBy` instead of a `Center` setter: the previewer must clamp after a move, a real projectile must set
  `netUpdate`; a method makes that side effect explicit. Teleport-to-owner uses `MoveBy(OwnerCenter - Center)`.
- `SoundBlock` calls `ExecuteBehavior(null)` from its config menu to preview the sound: a block that doesn't read the
  projectile must tolerate null.
- Multiplayer (ARCHITECTURE_REVIEW.md decision 3): the facade makes no promise about sync; a real wrapper decides
  where `netUpdate` is needed (MoveBy today). State sync belongs to state slots (`StateSync.Synced`, state-slots.md).
- Owner of a block's state is the block itself (`projectile.GetState(this, MySlot)`): the store keys per projectile,
  so the shared block holds nothing. Editing a block in the config menu replaces the instance, so projectiles already
  in flight start that block's slots fresh (previewer only).

## Common mistakes (compile but fail in-game)
- Casting `IBehaviorProjectile` to `SimulatorProjectile` in a block: works in the menu, breaks with a real projectile.
- Adding a previewer-only member (screen position, zoom, texture) to the facade: a wrapper can't implement it.
- Reading `ImpactOldVelocity` outside an impact action: it holds the last impact's value.
- Giving a member a non-Terraria convention (Y up, seconds where Terraria uses ticks without saying so): blocks then
  need flips again. State the unit in the summary.

Everything outside the projectile (particles, the camera, later enemies and the cursor) is NOT a facade member of its
own: it goes behind `World` (`IBehaviorWorld`, behavior-world.md), added 2026-11-12 (Plans/NewBlocks.md M1).

## Real examples in this repo
- Content/Behavior/IBehaviorProjectile.cs
- Content/Previewer/SimulatorProjectile.cs (implementation, previewer)
- Content/Projectiles/RealProjectileFacade.cs (implementation over a real Projectile, in world)
- Content/Behavior/BehaviorRunner.cs (passes the facade to `ExecuteBehavior` and `Condition.Evaluate`; behavior-runner.md)
- Content/Behavior/Conditions/*.cs (conditions reading the facade)
- Content/ActionBlocks/ActionBlock.cs (ExecuteBehavior signature), every block in Content/ActionBlocks/Blocks/
