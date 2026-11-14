# Pattern: The world around the projectile (IBehaviorWorld): effects a block causes outside the projectile

Status: DRAFT
Verified on: not yet tested in-game. Introduced 2026-11-12 (Plans/NewBlocks.md step 3, M1's effects half), compiles on
tModLoader 2026.9. Every Terraria member below was read from tModLoader.dll metadata / IL (scratchpad `nb/refl`,
Mono.Cecil `ildump`) or ExampleMod. Headless (scratchpad `nb/wh`): a graph with Particles and Screen shake blocks on the
timeline, a Repeat, On impact and On death runs without exceptions in the previewer (counts of particles / shakes
traced), in the in-world interpreter (`RealWorld` on a headless world with `Main.dust` filled) and as compiled generated
code, and the projectile's motion is bit-identical to the same graph without the effect blocks.

## Use when
- A block does something to the world rather than to the projectile: particles, screen shake (step 3); later the cursor,
  the nearest enemy, buffs on enemies, healing the owner (steps 4-6 add those members here).
- You need the menu previewer and the arena to do the same thing through one call.

## Don't use when
- The effect is on the projectile itself (velocity, position, sprite, state): that is `IBehaviorProjectile`
  (projectile-facade.md).
- Drawing that only the previewer needs (hitboxes, highlights): previewer-simulation.md.

## Code
```csharp
// Content/Behavior/IBehaviorWorld.cs: one member per Terraria call, named after it, positions in Center's space
public interface IBehaviorWorld
{
    void SpawnDust(Vector2 position, int dustType, Vector2 velocity, float scale, bool noGravity);
    void ShakeScreen(Vector2 from, Vector2 direction, float strength, float vibrationsPerSecond, int frames, float range);
    bool IsOwnerMachine { get; }                                                   // step 4: targets (targets.md)
    Vector2 CursorWorld { get; }
    int FindNearestEnemy(Vector2 from, float maxDistance, bool needsLineOfSight);   // index into Main.npc, -1 = none
    bool TryGetEnemyCenter(int enemy, out Vector2 center);
    int HitEnemy { get; } int HitDamage { get; }                                   // step 5: hits and enemies (enemy-effects.md)
    IEnumerable<int> EnemiesWithin(Vector2 from, float radius);
    void AddBuff(int enemy, int buffType, int ticks);
    void HealOwner(int amount);
    void SetEnemyVelocity(int enemy, Vector2 velocity, bool scaledByKnockbackResist);   // step 6: Push
}
// IBehaviorProjectile.World { get; } reaches it: SimulatorProjectile.World (PreviewWorld), RealProjectileFacade.World (RealWorld)

// A block (ParticlesBlock) uses it, and writes the same call in its generated code:
public override void ExecuteBehavior(IBehaviorProjectile projectile) =>
    projectile.World.SpawnDust(projectile.Center, DustID.Torch, velocity, Scale, Floats);
protected override string ActionStatements() =>   // "if (!Main.dedServ) { ... Dust particleDust = Dust.NewDustPerfect(Projectile.Center, DustID.Torch, v, 0, default, 1f); particleDust.noGravity = true; }"

// Arena (Content/Projectiles/RealWorld.cs): exactly the generated calls
if (Main.dedServ) return;
Dust dust = Dust.NewDustPerfect(position, dustType, velocity, 0, default, scale);   // returns Main.dust[i]
dust.noGravity = noGravity;
var modifier = new PunchCameraModifier(from, direction, strength, vibrationsPerSecond, frames, range, identity);
if (WorkshopArena.IsPlayerInside) StageCamera.AddShake(modifier);   // the arena camera's own stack (stage-lock-camera.md)
else Main.instance.CameraModifiers.Add(modifier);

// Menu (Content/Previewer/PreviewWorld.cs): into the previewer's PreviewEffects (preview-effects.md)
new SimulatorProjectile(velocity, lifetime, _world);   // PlayerPreviewer; the 2-argument constructor = PreviewWorld.Detached
```

| Member | Terraria (arena `RealWorld`, generated code) | Menu `PreviewWorld` | Used by |
|---|---|---|---|
| `SpawnDust` | `Dust.NewDustPerfect(Vector2 Position, int Type, Vector2? Velocity = null, int Alpha = 0, Color newColor = default, float Scale = 1f)` + `dust.noGravity`; skipped when `Main.dedServ` | `PreviewEffects.AddParticle` (approximate dust) | ParticlesBlock |
| `IsOwnerMachine` | `Projectile.owner == Main.myPlayer` (RealWorld holds its `Projectile`) | true | TargetSelector (Cursor) |
| `CursorWorld` | `Main.MouseWorld` (MouseScreen + screenPosition; only meaningful on the owner's machine) | `PreviewWorld.Cursor`: the mouse in simulation space, set by PlayerPreviewer every frame | TargetSelector (Cursor) |
| `OwnerControlUseItem` (2026-11-13) | `Main.player[Projectile.owner].controlUseItem` (only meaningful on the owner's machine) | `PreviewWorld.UseButtonHeld`: `Main.mouseLeft` over the previewer box, set by PlayerPreviewer every frame | TargetSelector.ResolveHolding (Follow Cursor) |
| `FindNearestEnemy` | the generated `FindNearestEnemy` helper line for line (`Main.ActiveNPCs`, `npc.CanBeChasedBy()`, `Collision.CanHit(from, 1, 1, npc.position, npc.width, npc.height)`, `Vector2.DistanceSquared`), returns `npc.whoAmI` | -1 (no NPCs) | TargetSelector (NearestEnemy) |
| `TryGetEnemyCenter` | `Main.npc[i].Center` while `active` | false | TargetSelector (NearestEnemy) |
| `HitEnemy` / `HitDamage` | OnHitNPC's `target.whoAmI` / `damageDone`, set by `InterpreterProjectile.OnHitNPC` (`RealWorld.BeginHit` / `EndHit`) around the runner; -1 / 0 elsewhere | -1 / 0 | EnemyScope, LifestealBlock |
| `EnemiesWithin` | the generated "Enemies nearby" loop: `Main.ActiveNPCs`, not friendly, `lifeMax > 5`, not `dontTakeDamage`, `DistanceSquared` within the radius | empty | EnemyScope |
| `AddBuff` | `NPC.AddBuff(int type, int time, bool quiet = false)` | nothing | DebuffBlock |
| `HealOwner` | `Main.player[Projectile.owner].Heal(amount)` on the owner's machine | nothing | LifestealBlock |
| `HitSourceDamage` | OnHitNPC's `hit.SourceDamage`, set with HitEnemy / HitDamage (`RealWorld.BeginHit`) | 0 | SplashDamage (via the host) |
| `EnemiesTouchingCircle` | the generated `SplashAround` filter: `Main.ActiveNPCs`, not friendly, `lifeMax > 5`, not `dontTakeDamage`, nearest hitbox point (`Vector2.Clamp(center, npc.position, npc.position + npc.Size)`) within the radius | empty | SplashDamage |
| `DistanceToEnemyHitbox` | the distance to that nearest point (`MathF.Sqrt(DistanceSquared)`) | 0 | SplashDamage (Falls off) |
| `StrikeEnemy` | `npc.SimpleStrikeNPC(damage, hitDirection, false, Projectile.knockBack, Projectile.DamageType)` (synced by SimpleStrikeNPC) | nothing | SplashDamage |
| `FlashDamageArea` (step 2) | `DamageAreaFlashes.InWorld.Add` (not on a server); aged by `DamageAreaFlashSystem.PostUpdateEverything`, drawn by the first StageDummy's PreDraw with "Show damage area" | `PreviewEffects.Flashes.Add` (stepped and drawn by the previewer) | SplashDamage.Strike (visual only; no generated code) |
| `SetEnemyVelocity` | `npc.velocity = velocity * npc.knockBackResist` (or `= velocity`); singleplayer / host only (the server owns NPCs) | nothing | PushBlock |
| `ShakeScreen` | `new PunchCameraModifier(Vector2 startPosition, Vector2 direction, float strength, float vibrationCyclesPerSecond, int frames, float distanceFalloff = -1f, string uniqueIdentity = null)` added to `Main.instance.CameraModifiers` (`CameraModifierStack`), in the arena to `StageCamera`'s stack; skipped when `Main.dedServ` | `PreviewEffects.AddShake` (the previewer's drawing shakes) | ScreenShakeBlock |

## Why it works / undocumented details
- **One member instead of ten:** blocks only see `IBehaviorProjectile`; everything outside the projectile is behind
  `World`, so the facade doesn't grow per effect and the menu/arena split is two small classes. Add a member only when a
  block needs it now, named after its Terraria member, implemented in both worlds, and written in this table.
- **Enemies are indexes** (`NPC.whoAmI`, step 4 onwards), never `NPC` objects: `Content/Behavior` keeps no
  Terraria entity types in its interfaces and a state slot can store one.
- **Random is allowed only for visuals:** particle angles/speeds and the shake direction come from `Main.rand` on every
  side (as in ExampleMod), so the three sides differ there and only there; the projectile's own motion never reads
  random numbers. Headless check: the same graph with and without the effect blocks gives identical motion traces.
- **PunchCameraModifier** (IL of `Update`): offset = direction * cos(framesLasted / 60 * vibrations * 2 pi) * strength
  * (1 - framesLasted / frames) * (1 - distance(startPosition, view centre) / falloff), clamped factors; falloff -1 =
  no distance fade. It ages one frame per `CameraModifierStack.ApplyTo` call (one per draw frame). `CameraModifierStack.Add`
  first removes modifiers with the same `UniqueIdentity` (`RemoveIdenticalModifiers`): the generated code passes
  `FullName`, RealWorld a constant, so a new shake from that projectile type replaces the running one.
- **Dust frames** (IL of `Dust.NewDust`): frame.X = 10 * type, frame.Y = 10 * rand(3); while type >= 100: type -= 100,
  X -= 1000, Y += 30; 8 x 8. The menu's approximation uses it (preview-effects.md).
- **Dedicated server:** no graphics, no camera: both calls are skipped there (`Main.dedServ`, a static field) in the
  arena and wrapped in `if (!Main.dedServ)` in the generated code. Whether vanilla dust is safe on a server without the
  guard is UNVERIFIED; the guard costs nothing.
- **Multiplayer:** dust and camera modifiers are local to each machine. AI, OnTileCollide and OnKill run everywhere, so
  everyone sees them; from OnHitNPC (owner only) only the owner does (noted, not solved).
- `SoundBlock` calls `ExecuteBehavior(null)` for its edit-time preview: a block that uses `World` must never be
  previewed that way.
- **Child projectiles (2026-11-14, Plans/EffectBlocks.md, child-projectiles.md):** `SpawnChild(ChildSpawn)` =
  `Projectile.NewProjectile(source, center, velocity, type, damage, knockback, owner, ai0, ai1, ai2)`. Call it only where
  `IsOwnerMachine` (WaveBlock does; RealWorld checks again). Menu: `PreviewWorld` (constructed with the previewer's
  `PreviewChildren`) adds a `PreviewChild`; `Detached` discards it. World: `RealWorld` spawns a `ChildProjectile` with a
  `ChildSpawnSource` (an EntitySource_Parent carrying the spawner).

## Common mistakes (compile but fail in-game)
- Calling `Dust.NewDust*` or `Main.instance.CameraModifiers` from a block's `ExecuteBehavior`: works in the arena,
  breaks the menu previewer (no dust update, no camera) and hides the effect from it. Go through `projectile.World`.
- Adding the shake to `Main.instance.CameraModifiers` while in the workshop arena: `StageCamera.ModifyScreenPosition`
  runs after vanilla applies it and overwrites the screen position, so nothing shakes. Use `StageCamera.AddShake` there.
- Headless harnesses: `Main.dust` is filled and `Main.instance` exists only in a running game; fill/fake them before
  running `RealWorld` (scratchpad `nb/wh`), or the effect blocks throw a NullReferenceException there (not in-game).
- A random value in the projectile's motion (e.g. a random speed for the projectile): the previewer and the export
  then disagree. Random only in visuals.

## Real examples in this repo
- Content/Behavior/IBehaviorWorld.cs, Content/Behavior/IBehaviorProjectile.cs (`World`)
- Content/Previewer/PreviewWorld.cs, PreviewEffects.cs, SimulatorProjectile.cs (3-argument constructor), PlayerPreviewer.cs
- Content/Projectiles/RealWorld.cs (constructed with its `Projectile`), RealProjectileFacade.cs (`World`)
- Content/Behavior/Targets/TargetSelector.cs (the target members' user: targets.md), Content/World/StageCamera.cs (`AddShake`)
- Content/ActionBlocks/Blocks/ParticlesBlock.cs, ScreenShakeBlock.cs; Content/CodeGeneration/GeneratedCodeConstants.cs
  (world effects section)
- Content/ActionBlocks/Blocks/WaveBlock.cs (`SpawnChild`), Content/Previewer/PreviewChildren.cs, Content/Projectiles/ChildProjectile.cs
