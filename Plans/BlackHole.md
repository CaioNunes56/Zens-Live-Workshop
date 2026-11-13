# Black hole weapon (splash area, damage pulses, growing values)

Status: the user's idea, 2026-11-13. Step 1 built 2026-11-13, not tested in-game; steps 2 and 3 not designed yet.

The user's whole idea, in their order:
1. **Splash area stat** (built): a "Splash radius" in the Stats panel's Projectile group, so a hit also hurts the enemies
   around it.
2. **A block that triggers the splash area** (damage pulses): the same splash rule on demand, from the timeline or any
   event; with a Repeat in front of it, a black hole that hurts everything around it every second.
3. **Automation tracks that grow values**: the black hole growing while it flies (its splash radius, its size...).

## Step 1: Splash area (built 2026-11-13)

- **Stats > Projectile:** "Splash radius (px)" (0..400, 0 = no splash, the default: projectiles behave as before);
  "Splash damage": Full / Part of the hit / Falls off (shown when the radius is above 0); "Splash (% of the hit)"
  (1..100, default 50; shown for Part of the hit and Falls off). Hover hints explain them.
- **Area:** a circle of the radius around the projectile's centre. An enemy is inside when the nearest point of its
  hitbox rectangle is within the radius (`Vector2.Clamp(center, npc.position, npc.position + npc.Size)`).
- **Trigger:** only when the projectile's own hitbox hits an enemy (OnHitNPC). The hit enemy takes its normal hit; every
  OTHER enemy in the circle takes splash damage. Not on tiles or on death.
- **Who:** active, not friendly (town NPCs are friendly), `lifeMax > 5` (no critters), not `dontTakeDamage`, not the
  enemy hit: EnemyScope's rule. Immortal NPCs are not skipped: they show the damage numbers like a target dummy (the
  arena's stage dummies are not immortal and refill their life).
- **Damage (decisions):** from OnHitNPC's `hit.SourceDamage` (the hit's damage before the target's defense; tModLoader's
  docs recommend it for "effects which scale based on damage dealt, and also deal damage", so a crit or the target's
  defense isn't counted twice). Full = that; Part of the hit = `max(1, damage * % / 100)`; Falls off = full at the centre
  down to the % at the edge, linear on the distance to the enemy's hitbox. Each splashed enemy's own defense then applies.
  No crit. Knockback = the projectile's (`Projectile.knockBack`, the weapon's), pushed away from the projectile's centre
  (hit direction = the side of the projectile the enemy is on). Damage class = the projectile's.
- **How (tModLoader):** `NPC.SimpleStrikeNPC(damage, hitDirection, false, Projectile.knockBack, Projectile.DamageType)`:
  CalculateHitInfo + StrikeNPC, then `NetMessage.SendStrikeNPC` when not singleplayer (IL and NPC.cs.patch docs), run on
  the owner's machine (OnHitNPC only runs there). Strikes ignore the NPC's immunity frames, like any direct strike.
- **One rule:** `Behavior.Targets.SplashDamage`: `Strike(projectile, style, percent, hitEnemy, hitDamage)` for the
  in-world interpreter (called by `InterpreterProjectile.OnHitNPC` before the On hit NPC actions) and `Helper(style,
  percent)`, the generated `SplashAround(NPC hitTarget, int hitDamage)` method (the generated OnHitNPC starts with it).
- **The radius is the projectile's own:** `IBehaviorProjectile.SplashRadius`, initialised from the stat at spawn
  (SimulatorProjectile, RealProjectileFacade; generated: the `splashRadius` field), and read by the rule on every hit.
- **Show damage area:** a toggle next to "Show hitboxes" in the previewer controls (menu column and arena strip) draws
  each projectile's circle (`Utilities.DamageAreaOverlay`: translucent disc + outline, its own orange). The menu has no
  NPCs: there the area is only drawn.

## Step 2 (later): a "Splash" / damage pulse block

- An instant block, all events, calling `SplashDamage.Strike` with its own style / percent / damage and no excluded enemy
  (hitEnemy -1) outside On hit NPC; the generated code calls `SplashAround(null-safe, damage)` (the helper then needs a
  "no hit target" form and to be written whenever the block is connected, not only when the stat is above 0).
- Damage outside a hit: there is no `hit.SourceDamage`; use the projectile's damage (`Projectile.damage`) or the block's
  own number. Decide with the user.
- With a Repeat in front of it: a pulse every N seconds (a black hole).

## Step 3 (later): automation tracks / "Set splash radius"

- Because the radius is a per-projectile value (`IBehaviorProjectile.SplashRadius`, generated field `splashRadius`), a
  "Set splash radius" block or an automation track only has to write it: `projectile.SplashRadius = value` in the runner,
  `splashRadius = value;` in the generated code. The generator must then write the field and the helper whenever such a
  block or track is connected (today: only when the stat is above 0). The drawing already follows the value.
- The same mechanism (a per-projectile value with a stat as its start) is a candidate for other "growing" values
  (sprite scale, hitbox size); ties in with the Tween / automation-track plan (Plans/NewBlocks.md 3.2).

## Deferred / uncertain (step 1)

- Damage numbers and kills from splash strikes were checked headless (life lost per enemy, the interpreter and the
  compiled export agree) but not in-game; the stage dummies must show the numbers: check.
- Splash strikes ignore immunity frames (every hit splashes again, even an enemy just splashed); with Pierce and many
  enemies close together this can hurt a lot. Decide whether a splashed enemy should get immunity.
- `ModNPC.CanBeHitByProjectile` / `GlobalNPC` hit hooks are not asked for splashed enemies (SimpleStrikeNPC skips them);
  `OnHitByProjectile` of the splashed enemies doesn't run.
- No crit (decided); copying the hit's crit is one argument if wanted.
- Knockback uses `Projectile.knockBack` (the weapon's at shot time); the interpreter's projectile gets it from the
  shot like the export's.
- The Stats panel in the menu is a fixed 200 px tall: its groups now scroll when the splash settings appear; in the arena
  the Projectile group is fitted again (next frame) when they appear or hide. Check both.
- The disc texture is made once on the first draw (FNA `new Texture2D` + `SetData`, 256 x 256).
