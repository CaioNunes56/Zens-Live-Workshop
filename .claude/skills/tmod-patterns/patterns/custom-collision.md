# Pattern: Custom collision shape (Colliding), hit direction, once per NPC, no damage / no tile cutting

Status: DRAFT
Verified on: NOT tested in-game. Built 2026-11-14 for the Wave Block's ring (Plans/EffectBlocks.md), compiles on
tModLoader TML_2026_09. Headless: the generated Colliding and the runner's `WaveRing.Touches` agree on every tick for
549 enemy hitboxes (scratchpad `wavecheck`), and the rule's meaning is checked (inside the start radius, a ring growing
300 px per tick, a closing ring, beyond the end radius).

## Use when
- A projectile hits by a shape that isn't its hitbox rectangle: a ring's edge band, a cone, a line.
- It must hit each NPC once (per projectile), push away from a point, deal no damage at all, or leave grass and pots alone.

## Don't use when
- A plain rectangle hit: the default (no Colliding override).
- Striking enemies without a projectile touching them (splash, pulses): `NPC.SimpleStrikeNPC` (enemy-effects.md).

## Code
```csharp
// ModProjectile (generated: CodeGeneration.ChildCodeGenerator; interpreter: Projectiles.ChildProjectile -> ChildBehavior)
public override void SetDefaults()
{
    Projectile.penetrate = -1;                   // never used up
    Projectile.usesLocalNPCImmunity = true;      // each NPC once per projectile
    Projectile.localNPCHitCooldown = -1;         // -1 = only once (Projectile.cs.patch:364 docs)
    Projectile.tileCollide = false;
}

// Hit when the enemy's hitbox reaches into the band the ring's edge swept since the last tick (WaveRing.Band / Touches)
public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox)
{
    float now = RadiusAt(Age), before = RadiusAt(Math.Max(0, Age - 1));
    float inner = Math.Max(0f, Math.Min(now, before) - EdgeWidth / 2f);
    float outer = Math.Max(now, before) + EdgeWidth / 2f;
    Vector2 center = Projectile.Center;
    Vector2 nearest = Vector2.Clamp(center, new Vector2(targetHitbox.Left, targetHitbox.Top), new Vector2(targetHitbox.Right, targetHitbox.Bottom));
    if (Vector2.DistanceSquared(nearest, center) > outer * outer) return false;
    float farX = Math.Max(Math.Abs(targetHitbox.Left - center.X), Math.Abs(targetHitbox.Right - center.X));
    float farY = Math.Max(Math.Abs(targetHitbox.Top - center.Y), Math.Abs(targetHitbox.Bottom - center.Y));
    return farX * farX + farY * farY >= inner * inner;
}

public override void ModifyHitNPC(NPC target, ref NPC.HitModifiers modifiers) =>
    modifiers.HitDirectionOverride = target.Hitbox.Center.X < Projectile.Center.X ? -1 : 1;   // away from the centre

public override bool? CanDamage() => false;      // only for a visual-only projectile (null = vanilla rules)
public override bool? CanCutTiles() => false;    // no grass, vines or pots broken
```

## Why it works / undocumented details
- **No rectangle pre-filter** (tModLoader.dll IL of `Projectile.Damage`): for each NPC that passes the friendly / immunity
  / CanHitNPC checks, it calls `Colliding(Damage_GetHitbox(), npc.getRect())` directly (NPC 414 gets its rect inflated by
  8 first); no `Intersects` comes before it. `Projectile.Colliding` asks `ProjectileLoader.Colliding` (the ModProjectile
  hook) before vanilla's `myRect.Intersects` (Projectile.cs.patch:1253). So the projectile's own hitbox can stay tiny.
- `ModProjectile.Colliding(Rectangle projHitbox, Rectangle targetHitbox)` returns `bool?` (ModProjectile.cs:316; ExampleMod
  ExampleSwingingEnergySwordProjectile:118). `CanDamage()` (ModProjectile.cs:224), `CanCutTiles()` (186),
  `ModifyHitNPC(NPC, ref NPC.HitModifiers)` (259) and `HitModifiers.HitDirectionOverride` (NPC.TML.Hit.cs:177, "intended
  for flails...": ExampleAdvancedFlailProjectile:423).
- **Damage runs after AI** in the same update (in-world-interpreter.md), so Colliding sees the radius AI computed that
  tick (`Age = Duration - timeLeft`, timeLeft-- comes after Damage).
- **Swept band:** the band covers the last tick's edge too, so a ring growing faster than its edge width per tick skips
  no enemy; an enemy wholly inside the start radius is never touched (its farthest corner is inside the inner circle).
- **Once per NPC** is per projectile: a new wave (a new projectile) hits again. Damage is vanilla's projectile hit
  (crit rolled from the projectile's CritChance; the NPC's defense, its OnHitByProjectile hooks run).
- Hit direction uses `target.Hitbox.Center.X` (int) in both the interpreter and the generated code, so a hit exactly on
  the centre line goes the same way on both sides.

## Common mistakes (compile but fail in-game)
- `localNPCHitCooldown` left at its default (-2) with `usesLocalNPCImmunity = true`: the docs say it has no effect.
- `penetrate` left at 1: the first hit uses it up and kills the projectile.
- Returning `true` from Colliding for an NPC already hit: immunity still stops the hit (fine), but don't rely on
  Colliding for "once": that is the immunity's job.
- `CanDamage() => true` to "make it hit": it overrides vanilla's blacklist; return null unless it must never hit.

## Real examples in this repo
- Content/Behavior/Children/WaveRing.cs (Band, Touches, HitDirection), RingWave.cs
- Content/Projectiles/ChildProjectile.cs (Colliding, CanDamage, ModifyHitNPC, CanCutTiles)
- Content/CodeGeneration/ChildCodeGenerator.cs (the generated twin)
