# Pattern: Effects on enemies and the owner (hit context, "The enemy hit" / "Enemies nearby" scope, buffs, healing)

Status: DRAFT
Verified on: not yet tested in-game (and not in multiplayer). Introduced 2026-11-13 (Plans/NewBlocks.md step 5, M3),
compiles on tModLoader 2026.9. `NPC.AddBuff(int, int, bool quiet = false)`, `Player.Heal(int)` (IL: statLife +=,
HealEffect, cap at statLifeMax2), `BuffID` field names, `Main.ActiveNPCs`, `NPC.friendly` / `lifeMax` /
`dontTakeDamage` read in tModLoader.dll (scratchpad `nb/refl`, `nb/ildump`). Headless (scratchpad `nb/wh`, OnHitNPC
called by hand with a default `NPC.HitInfo`): Debuff on the enemy hit, Lifesteal (share of the damage), "Enemies
nearby" on death (one enemy in, one out, a critter skipped), "The enemy hit" / "Part of the damage" on the timeline
(nothing): the in-world interpreter and the compiled generated code leave the same buffs, life and netUpdate.

## Use when
- A block does something to enemies (debuff, push (2026-11-13: PushBlock, `SetEnemyVelocity`), later heal target, area damage) or to the owner (heal) from an
  event, including On hit NPC.
- A block's generated code depends on the hook it is written into (`target` / `damageDone` exist only in OnHitNPC).

## Don't use when
- Finding a target to fly to (nearest enemy, cursor): targets.md.
- Effects without an enemy (dust, shake): behavior-world.md.

## Code
```csharp
// A block offering the scope: its own settings + EnemyScope's shared descriptors (same keys and texts everywhere)
private static readonly Parameter[] Declared =
    new Parameter[] { DebuffParameter, DurationSecondsParameter }.Concat(EnemyScope.Parameters).ToArray();
public EnemyScopeKind Affects { get => Settings.Get(EnemyScope.AffectsParameter); set => Settings.Set(EnemyScope.AffectsParameter, value); }
public float Radius { get => Settings.Get(EnemyScope.RadiusParameter); set => Settings.Set(EnemyScope.RadiusParameter, value); }
// On hit NPC first = its DefaultEvent; the others work in "Enemies nearby" scope
private static readonly GraphEventType[] Events = { GraphEventType.HitNPC, GraphEventType.Spawn, GraphEventType.TileImpact, GraphEventType.Death };

// Runner (previewer + interpreter): the world gives the enemies as Main.npc indexes
public override void ExecuteBehavior(IBehaviorProjectile projectile) =>
    EnemyScope.ForEach(projectile, Affects, Radius, enemy => projectile.World.AddBuff(enemy, buffType, ticks));

// Generated: the statements use `npc`; EnemyScope.Wrap puts them in the scope for this hook
protected override string ActionStatements() => ActionStatements(GraphEventType.Spawn);
protected override string ActionStatements(GraphEventType eventType) =>                     // InstantActionBlock, new overload
    EnemyScope.Wrap(eventType, Affects, Radius, "\t\t\tnpc.AddBuff(BuffID.OnFire, 180);\n", BlockName);
```
What `Wrap` writes:
```csharp
// The enemy hit, in OnHitNPC:
{
    NPC npc = target; // Debuff Block: the enemy hit
    npc.AddBuff(BuffID.OnFire, 180);
}
// The enemy hit, in any other hook: a comment only ("only exists in OnHitNPC: nothing to do here")
// Enemies nearby (any hook):
if (Projectile.owner == Main.myPlayer)
{
    foreach (NPC npc in Main.ActiveNPCs)
    {
        if (npc.friendly || npc.lifeMax <= 5 || npc.dontTakeDamage)
            continue;
        if (Vector2.DistanceSquared(npc.Center, Projectile.Center) > 14400f)
            continue;
        npc.AddBuff(BuffID.OnFire, 180);
    }
}
```
Host side (the hit context), `InterpreterProjectile.OnHitNPC`:
```csharp
_facade.BeginHit(target.whoAmI, damageDone);   // RealWorld.HitEnemy / HitDamage
try { _runner.OnHitNPC(); } finally { _facade.EndHit(); }   // -1 / 0 in every other hook
if (MotionPipeline.ChangesMotionOn(graph, GraphEventType.HitNPC)) Projectile.netUpdate = true;
```

## Splash area (2026-11-13, Plans/BlackHole.md step 1; DRAFT, not tested in-game)
A stat, not a block: when the projectile hits an enemy, every OTHER enemy whose hitbox reaches into the circle of the
projectile's `SplashRadius` takes splash damage. One rule, `Behavior.Targets.SplashDamage`:
```csharp
// Host (InterpreterProjectile.OnHitNPC), before the On hit NPC actions; owner's machine only:
SplashDamage.Strike(_facade, definition.SplashStyle, definition.SplashPercent, target.whoAmI, hit.SourceDamage);
// Generated: OnHitNPC starts with  SplashAround(target, hit.SourceDamage);  + the SplashDamage.Helper(style, percent) method
// and a  private float splashRadius = <stat>;  field (only when the stat is above 0: other projectiles are unchanged).
// Each enemy: Vector2.Clamp(center, npc.position, npc.position + npc.Size) within the radius (nearest hitbox point),
// skip friendly / lifeMax <= 5 / dontTakeDamage / the enemy hit, then
npc.SimpleStrikeNPC(damage, hitDirection, false, Projectile.knockBack, Projectile.DamageType);
```
- `NPC.SimpleStrikeNPC(int damage, int hitDirection, bool crit = false, float knockBack = 0f, DamageClass damageType =
  null, bool damageVariation = false, float luck = 0, bool noPlayerInteraction = false)` (IL + NPC.cs.patch docs):
  `CalculateHitInfo` (the NPC's incoming modifiers, defense) + `StrikeNPC(hit)` + `NetMessage.SendStrikeNPC` when not
  singleplayer: the strike is synced from the owner's client. It ignores immunity frames and doesn't run the NPC's
  `CanBeHitByProjectile` / `OnHitByProjectile` hooks.
- Damage = `hit.SourceDamage` (NPC.HitInfo, "the damage dealt before incoming multipliers, armor, critical strikes...;
  use this to trigger effects which ... also deal damage"), styled by `SplashDamage.DamageAt` (Full, Part of the hit,
  Falls off: int / float arithmetic written the same in the helper). No crit; hit direction = the projectile's side.
- World members: `EnemiesTouchingCircle`, `DistanceToEnemyHitbox`, `StrikeEnemy`, `HitSourceDamage` (behavior-world.md).
- **Splash on demand (step 2):** `SplashBurstBlock` (instant, all events; repeating on the timeline = pulses: it replaced
  the Damage Pulse Block, timeline-repeat.md) calls `SplashBurstBlock.Burst`: the same `Strike`
  with the projectile's damage (`IBehaviorProjectile.Damage` = `Projectile.damage`) and `World.HitEnemy` as the excluded
  enemy (-1 outside On hit NPC); generated `SplashAround(target | null, Projectile.damage)`. Blocks list the helper in
  `RequiredHelpers` (`SplashBurstBlock.SplashHelpers()`), so WeaponCompiler writes the field and the helper with them.
- **Flash:** every strike calls `World.FlashDamageArea` (a visual only, behavior-world.md).

## Why it works / undocumented details
- **World members** (behavior-world.md): `HitEnemy` / `HitDamage` (OnHitNPC's `target.whoAmI` / `damageDone`, set by
  the host around the runner's OnHitNPC; -1 / 0 elsewhere and always in the menu), `EnemiesWithin(from, radius)`
  (active, not friendly, `lifeMax > 5`, not `dontTakeDamage`; NOT `CanBeChasedBy`, so a debuff reaches a target dummy),
  `AddBuff(enemy, type, ticks)` (`NPC.AddBuff`, quiet false: vanilla sends it in multiplayer), `HealOwner(amount)`
  (`Main.player[owner].Heal` on the owner's machine).
- **"The enemy hit" outside On hit NPC** does nothing on both sides (the runner sees `HitEnemy == -1`; the generator
  writes a comment). The option's description line says so; cheaper than making `SupportedEvents` depend on a setting.
  Lifesteal's "Part of the damage" works the same way.
- **"Enemies nearby" runs on the owner's machine only** (`IsOwnerMachine` / `Projectile.owner == Main.myPlayer`): AI,
  OnTileCollide and OnKill run on every machine, and the owner's AddBuff is the one vanilla sends.
- **Push** (`World.SetEnemyVelocity(enemy, velocity, scaledByKnockbackResist)` = `npc.velocity = velocity *
  npc.knockBackResist` or `= velocity`): the direction is a unit vector from `Vector2.SafeNormalize(Vector2 default)`
  (`Utils`, falls back to up when the vector has no length) times the strength, computed per enemy from its centre
  (`TryGetEnemyCenter` / `npc.Center`). "Along its flight" uses `Projectile.velocity` in every hook (in OnTileCollide
  that is the velocity after the collision cut it, not `oldVelocity`). The server owns NPCs: a client's velocity is
  overwritten at the next NPC sync, so it is singleplayer / host only. The arena's dummies are pinned unless "Dummies
  can be pushed" is on (stage-dummy-npc.md).
- **Stick to enemy** (step 8): On hit NPC only; stores the enemy (`target.whoAmI + 1`), the offset
  (`Center - target.Center + velocity.SafeNormalize(Vector2.Zero) * depth`) and the duration in the Synced enemy-hold
  slots, then `StopDealingDamage()` (damage 0: `Projectile.Damage` only hits NPCs while `damage > 0`, IL; penetrate -1 so
  running out of pierce can't kill it; tileCollide false). The motion pipeline carries it (motion-pipeline.md, "Enemy
  hold"). It first saves the damage in the Local `MotionPipeline.HeldDamageSlot`: a deliberate strike while stuck
  (Splash Burst) uses `MotionPipeline.StrikeDamage` = damage, or the held damage when it is 0 (generated:
  `(Projectile.damage > 0 ? Projectile.damage : motionEnemyHold0Damage)`, only when the enemy-hold fields exist).
  Before 2026-11-14 the splash read the zeroed damage and every stuck splash did 1.
- **Int arithmetic** for a share of the damage: `Math.Max(1, damageDone * percent / 100)` with an int percent, the same
  on both sides (no float rounding to disagree on).
- **netUpdate after On hit NPC** (TODOS bug fixed 2026-11-13): OnHitNPC runs on the owner only, so when an action
  reached from it changes the motion (`MotionStage != None`, `MotionPipeline.ChangesMotionOn`) the generated OnHitNPC
  ends with `Projectile.netUpdate = true;` and the interpreter sets it too. Blocks that move the projectile set it
  themselves (Teleport).
- **On hit NPC repeats with pierce:** the texts (`GraphEventInfo.Description`) say "every time it hits an NPC". Trigger
  limits and Delay / Repeat after it are still not offered (Plans/NewBlocks.md section 6).
- `ActionStatements(GraphEventType)` (protected virtual on `InstantActionBlock`, default = `ActionStatements()`): the
  sealed `GenerateStatements(eventType)` calls it; the timeline code passes `Spawn`. Existing blocks are unchanged.

## Common mistakes (compile but fail in-game)
- Writing `target` or `damageDone` in statements that can land in AI / OnTileCollide / OnKill: compile error in the
  user's mod. Branch on the event type (`EnemyScope.Wrap`, Lifesteal).
- Applying a nearby effect on every machine: each client and the server add it again (double sends). Owner only.
- Keeping `NPC` objects in `Content/Behavior` interfaces or state: use `whoAmI` indexes.
- Headless harnesses: `Player.Heal` draws a green number (`CombatText.NewText` needs fonts: mark every
  `Main.combatText` slot active so it returns early), and `NPC.AddBuff` on an NPC that already has the buff calls
  `BuffLoader.ReApply` (needs loaded content): give every scenario fresh `NPC` objects.

## Real examples in this repo
- Content/Behavior/Targets/SplashDamage.cs (the splash rule: `Strike`, `DamageAt`, the generated `SplashAround` helper),
  Content/Workshop/ProjectileStats.cs (the splash stats), Content/Utilities/DamageAreaOverlay.cs ("Show damage area")
- Content/Behavior/Targets/EnemyScope.cs (`EnemyScopeKind`, the shared parameters, `ForEach`, `Wrap`)
- Content/ActionBlocks/Blocks/DebuffBlock.cs (Dropdown of `BuffID` names, scope), PushBlock.cs (per-enemy direction,
  `SafeNormalize`, knockBackResist), LifestealBlock.cs (fixed / share of
  the damage, hook-dependent code)
- Content/ActionBlocks/ActionBlock.cs (`InstantActionBlock.ActionStatements(GraphEventType)`)
- Content/Behavior/IBehaviorWorld.cs, Content/Projectiles/RealWorld.cs (`BeginHit` / `EndHit`), RealProjectileFacade.cs,
  InterpreterProjectile.cs (OnHitNPC), Content/Previewer/PreviewWorld.cs
- Content/Behavior/Motion/MotionPipeline.cs (`ChangesMotionOn`), Content/CodeGeneration/BehaviorCodeGenerator.cs
  (`GenerateEventMethod`: netUpdate at the end of OnHitNPC), GeneratedCodeConstants.cs (hits and enemies section)
