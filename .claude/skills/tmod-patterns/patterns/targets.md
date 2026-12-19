# Pattern: A block's target point (owner, nearest enemy, cursor): TargetSelector + generated helpers

Status: DRAFT
Verified on: not yet tested in-game. Introduced 2026-11-13 (Plans/NewBlocks.md step 4, M2 + M4), compiles on tModLoader
2026.9. Every Terraria member was read in tModLoader.dll (scratchpad `nb/refl`, `nb/ildump`) or ExampleMod
(`ExampleHomingProjectile`). Headless (scratchpad `nb/wh`, enemies put straight into `Main.npc`, the cursor through
`Main.mouseX/mouseY` + `Main.screenPosition`): Homing (nearest enemy with and without line of sight, cursor moving),
Magnet (owner + cursor repel, nearest enemy + a Speed claim) and Orbit's Cursor centre give bit-identical traces in the
in-world interpreter and the compiled generated code; the previewer matches them to float rounding where it can
(owner, cursor; it has no enemies). Graphs without these blocks generate byte-identical code.

## Use when
- A block steers, pulls or circles around "something": the owner, the nearest enemy, the owner's cursor (Homing:
  nearest enemy only since 2026-11-13; Magnet; Orbit's Cursor centre; Follow Cursor; later Recall / Teleport "to owner", Push targets).
- A block's generated code needs a method that must exist once per file however many blocks call it (a
  `GeneratedHelper`, e.g. `FindNearestEnemy`).

## Don't use when
- The block acts on the enemy it HIT (On hit NPC): that is the hit context (enemy-effects.md, step 5).
- Effects on the world (dust, shake): behavior-world.md.

## Code
```csharp
// Content/Behavior/Targets/TargetSelector.cs (TargetKind: Owner / NearestEnemy / Cursor)
// Runner side (previewer + in-world interpreter), owner = the block (its aim slots):
if (!TargetSelector.TryResolve(projectile, this, kind, Range, NeedsLineOfSight, out Vector2 targetPoint))
    return;                                       // no enemy in range / no aim yet: leave the velocity alone

// Generated side: statements declaring `Vector2 targetPoint; bool hasTarget;` inside the block's own { } scope
builder.Append(GeneratedCodeFormat.Indent(TargetSelector.Statements(this, kind, Range, NeedsLineOfSight)));
builder.Append($"\t\t\t\tif ({TargetSelector.HasTargetVariable} && ...)\n");

// The block declares what the kind needs (both may depend on the settings):
public override IReadOnlyList<StateSlot> StateSlots => TargetSelector.SlotsFor(Kind);          // Cursor: HasAim + Aim (Synced)
public override IEnumerable<GeneratedHelper> RequiredHelpers => TargetSelector.HelpersFor(Kind); // NearestEnemy: FindNearestEnemy

// Its own option enum with the kinds it offers; member names = TargetKind's (stored values):
public enum MagnetTarget { Owner, NearestEnemy, Cursor }
```
What the three kinds generate (3-tab base indent, inside the block's window `{ }`):
```csharp
// Owner
Vector2 targetPoint = Main.player[Projectile.owner].Center;
bool hasTarget = true;
// NearestEnemy (+ the FindNearestEnemy helper, written once after the motion helpers)
NPC targetNpc = FindNearestEnemy(Projectile.Center, 400f, true);
bool hasTarget = targetNpc != null;
Vector2 targetPoint = hasTarget ? targetNpc.Center : Vector2.Zero;
// Cursor (fields homingBlock0HasAim / homingBlock0Aim, Synced: SendExtraAI / ReceiveExtraAI are generated)
if (Projectile.owner == Main.myPlayer && (!homingBlock0HasAim || Vector2.DistanceSquared(homingBlock0Aim, Main.MouseWorld) > 256f))
{
    homingBlock0Aim = Main.MouseWorld;
    Projectile.netUpdate = true;
    homingBlock0HasAim = true;
    Projectile.netUpdate = true;
}
Vector2 targetPoint = homingBlock0Aim;
bool hasTarget = homingBlock0HasAim;
```
The helper (ExampleHomingProjectile.FindClosestNPC with parameters; `Projectiles.RealWorld.FindNearestEnemy` runs the
same code and returns `npc.whoAmI`):
```csharp
private static NPC FindNearestEnemy(Vector2 from, float maxDistance, bool needsLineOfSight)
{
    NPC nearest = null;
    float nearestDistanceSquared = maxDistance * maxDistance;
    foreach (NPC npc in Main.ActiveNPCs)
    {
        if (!npc.CanBeChasedBy()) continue;
        if (needsLineOfSight && !Collision.CanHit(from, 1, 1, npc.position, npc.width, npc.height)) continue;
        float distanceSquared = Vector2.DistanceSquared(npc.Center, from);
        if (distanceSquared < nearestDistanceSquared) { nearestDistanceSquared = distanceSquared; nearest = npc; }
    }
    return nearest;
}
```

**Aim sync distance** (2026-11-13): `TryResolve(..., aimSyncDistance)` / `Statements(..., aimSyncDistance)`, default
`AimSyncDistance` (16 px). Follow Cursor passes 0 (re-sent whenever the mouse moves, like vanilla Magic Missile's
ai[0]/ai[1]): it must rest exactly on the cursor.

**The owner's use button** (2026-11-13, Follow Cursor's "Only while holding the button"): `IBehaviorWorld.OwnerControlUseItem`
(`Main.player[Projectile.owner].controlUseItem`; menu: `Main.mouseLeft` over the previewer box) through
`TargetSelector.ResolveHolding(projectile, owner)` / `HoldingStatements(block)`: the owner's machine writes the Synced
`HoldingSlot` only when it changes; every machine reads the slot. In the arena auto-swing presses use every tick (held);
without it, vanilla's own click is kept by StagePlayer.SetControls.

## Why it works / undocumented details
- **World members** (behavior-world.md): `IsOwnerMachine` (`Projectile.owner == Main.myPlayer`; menu: true),
  `CursorWorld` (`Main.MouseWorld`; menu: `PreviewWorld.Cursor`, the mouse in simulation space set by `PlayerPreviewer`
  every frame: `(Main.MouseScreen - spawnPoint) / zoom`), `FindNearestEnemy` (-1 in the menu), `TryGetEnemyCenter`.
- **`NPC.CanBeChasedBy(object attacker = null, bool ignoreDontTakeDamage = false)`** (IL): `active && chaseable &&
  lifeMax > 5 && (!dontTakeDamage || ignoreDontTakeDamage) && !friendly && !immortal`. Immortal NPCs (vanilla's target
  dummy) are never chased: the arena's `StageDummy` is no longer immortal for this (stage-dummy-npc.md).
- **`Main.MouseWorld`** (IL): `MouseScreen + screenPosition`, Y mirrored when the local player's `gravDir == -1`. It
  is this machine's mouse: only the owner's is meaningful, so the owner stores it in Synced slots and every machine
  reads the slots. Re-sent only after it moved more than `TargetSelector.AimSyncDistance` (16 px).
- **`Utils`**: `Vector2.AngleTo(Vector2)` (= Atan2 of the difference), `float.AngleTowards(target, maxChange)`,
  `float.ToRotationVector2()`, `Vector2.ToRotation()`: extension methods in namespace `Terraria`, called the same way
  by the block and written as is in the generated code, so both sides compute the same floats.
- **Per-tick constants** from settings (Homing's turn in radians, Magnet's signed strength) are one float computed in
  the block and written as a literal.
- **Helpers** (`Content/CodeGeneration/GeneratedHelper.cs`): `ActionBlock.RequiredHelpers` (key + source);
  `BehaviorCodeGenerator.RequiredHelpers()` collects them from connected actions, de-duplicated by key, and
  `AppendHelperMethods` writes them after `ProjectileMotionCodeGenerator.AppendHelperMethods`. The key is also the
  method name and a reserved name (`BehaviorCodeGenerator.ReservedNames`). Written into the user's file until the shared
  runtime exists (ARCHITECTURE decision 2, Plans/NewBlocks.md Q12).
- `ActionBlock.StateField(slot)` / `StateAssignment(slot, value)` are `protected internal`, so the shared generator
  (`TargetSelector.Statements`) writes the block's slots.
- **Nearest enemy is looked up again every tick** (no locked target: O(200) per projectile per tick, as in ExampleMod
  without its ai[0] lock). A locked target is a later option.

## Common mistakes (compile but fail in-game)
- Reading `Main.MouseWorld` on every machine and steering with it: each client steers towards its own mouse. Store it
  on the owner's machine in a Synced slot (TargetSelector does).
- Declaring the aim slots in every mode: an unused Synced slot still adds SendExtraAI bytes. Declare them only in the
  Cursor mode (`TargetSelector.SlotsFor`).
- Writing the helper's source in the block's `ToString()`: two blocks give two copies (compile error). Use
  `RequiredHelpers`.
- Homing that uses `CanBeChasedBy` on the arena's dummies while they are `immortal`: nothing is ever found.
- The interpreter sends the aim slots since step 8 (`InterpreterProjectile.SendExtraAI`); multiplayer is still untested.

## Real examples in this repo
- Content/Behavior/Targets/TargetKind.cs, TargetSelector.cs
- Content/ActionBlocks/Blocks/FollowCursorBlock.cs (cursor with aim sync distance 0, the use button)
- Content/ActionBlocks/Blocks/HomingBlock.cs (Steering, `ReplacesDefaultForces` from a setting), MagnetBlock.cs
  (Steering, additive), OrbitBlock.cs (Cursor centre, resolved once per tick)
- Content/Behavior/IBehaviorWorld.cs, Content/Projectiles/RealWorld.cs, Content/Previewer/PreviewWorld.cs (`Cursor`),
  PlayerPreviewer.cs (sets it)
- Content/CodeGeneration/GeneratedHelper.cs, BehaviorCodeGenerator.cs (`RequiredHelpers`, `AppendHelperMethods`),
  WeaponCompiler.cs, GeneratedCodeConstants.cs (targets section)
