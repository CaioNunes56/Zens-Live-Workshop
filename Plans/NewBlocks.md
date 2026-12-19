# New action blocks (the batch before the final UI pass)

Status: DECIDED 2026-11-12: the user chose the recommended answer to every question in section 9 ("all recommended
is fine for now; if anything isn't good we can revert or change it after") and asked for steps 1 to 8 in one batch on
`feature/new-blocks`, one commit per step, uncertain points deferred (listed in section 10, not asked).
Progress: step 1 (groups + Gravity), step 2 (Orbit) and step 3 (IBehaviorWorld effects half, preview effects,
arena shake stack, Particles, Screen shake, dropdowns in block menus) built 2026-11-12; step 3 tested in-game
by the user 2026-11-13 (good); the Gravity Block (step 1) is not tested in-game yet. Step 4 (targets: Homing,
Magnet, Orbit's Cursor centre, generated helpers, chaseable stage dummy) built 2026-11-13, not tested in-game. Step 5
(hit context, enemy scope, Debuff, Lifesteal, On hit NPC texts + netUpdate) built 2026-11-13, not tested in-game. Step 6
(Push, pushable dummies) built 2026-11-13, not tested in-game. Step 7 (motion hold, Stick) built 2026-11-13, not
tested in-game. Step 8 (Stick to enemy, enemy hold, Synced slots in the interpreter) built 2026-11-13, not tested in-game.
Step 9 (Spin Block, added to the batch by the user on 2026-11-13) built 2026-11-13, not tested in-game. Step 10 (Follow
Cursor, after the user's in-game test of Homing's Cursor mode) built 2026-11-13, not tested in-game. Written by a
`tmod-expert` (Fable) pass that read the code, the patterns and tModLoader's source (`ModSources/TmodRepo`: ExampleMod
and the patches).
Source list: TODOS.md "# New action blocks", plus "Conditions for other nodes", "Add particles support", the release
decisions on automation tracks / Tween, and ARCHITECTURE_REVIEW.md 4.3, 5.3, 5.4 and section 10.

Words used here: **menu previewer** = `SimulatorProjectile` in the main-menu box (no NPCs, no Dust, box edges as
tiles); **arena** = the real world with `InterpreterProjectile` / `RealProjectileFacade` and the stage dummies;
**generated** = what `WeaponCompiler` exports. All three must do the same thing on the same tick.

## 0. Summary

| # | Block (class) | Group | Use type | Events | Motion stage | Needs | Step |
|---|---|---|---|---|---|---|---|
| 1 | Gravity (`GravityBlock`) | Motion | instant | Timeline, On impact | DefaultForces | nothing new | 1 |
| 2 | Orbit (`OrbitBlock`) | Motion | timed | Timeline | Override | state slots only (cursor centre: M2) | 2 |
| 3 | Particles (`ParticlesBlock`) | Effects (new) | instant | all four | None | M1, M6 | 3 |
| 4 | Screen shake (`ScreenShakeBlock`) | Effects (new) | instant | all four | None | M1, M6 | 3 |
| 5 | Homing (`HomingBlock`): nearest enemy or cursor | Motion | timed | Timeline | Steering | M1, M2, M4, M7 | 4 |
| 6 | Magnet (`MagnetBlock`) | Motion | timed | Timeline | Steering | M1, M2, M4 | 4 |
| 7 | Debuff (`DebuffBlock`) | Combat (new) | instant | On hit NPC first, all four | None | M1, M3 | 5 |
| 8 | Lifesteal (`LifestealBlock`): heal the owner | Combat (new) | instant | On hit NPC first, all four | None | M1, M3 | 5 |
| 9 | Push (`PushBlock`): push / pull enemies, replaces "Knockback override" | Combat (new) | instant | On hit NPC first, all four | None | M1, M3, M7 | 6 |
| 10 | Stick (`StickBlock`): stick in tiles | Collision | impact | On impact | Collision | M5 | 7 |
| 11 | Stick to enemy (`StickToEnemyBlock`) | Collision | instant | On hit NPC | None | M1, M3, M5 | 8 |
| 12 | Spin (`SpinBlock`): adds rigid-body spin | Motion | instant | Timeline, On hit NPC (as Speed) | None | facade `Spin` | 9 |
| 13 | Follow Cursor (`FollowCursorBlock`): Magic Missile's feel, Follow / Circle around | Motion | timed | Timeline | Override | M2 cursor, world `OwnerControlUseItem`, window end moment | 10 |
| - | Area | - | - | - | - | not a block: the "Enemies nearby" scope of blocks 7-9 (M3), Q9 | 5 |
| - | Effect ("change an entity property") | Appearance / Combat | instant | - | - | proposed scope in 3.1, recommend after this batch (Q10) | later |
| - | Tween | - | - | - | - | recommend its own plan after this batch (3.2, Q11) | later |

New groups (`BlockGroup`, appended so the numbering stays 0..): `Combat` ("Combat": "Blocks that affect enemies or
the player when the projectile hits") and `Effects` ("Effects": "Blocks that add particles or shake the screen").
Existing groups keep their members; Stick goes under Collision, Gravity / Orbit / Homing / Magnet under Motion.

Icons: 11 new 16 x 16 `.png` files, one next to each `.cs` (a missing one silently shows `DefaultIcon`, so every
block would look the same in the picker): Q13.

## 1. The blocks

Conventions for every block below (patterns `action-blocks.md`, `parameters.md`, `state-slots.md`): settings are
`static readonly` parameters with `StoredDecimals`, read through properties; constants are named `private const`s in
the block (none inline); per-projectile state is a `StateSlot`; generated numbers go through
`GeneratedCodeFormat.Float`; a seconds setting becomes ticks through `TickRule`. "Menu / Arena / Generated" say how
each side does it. `World` is the new facade part of M1.

### 1.1 Gravity Block (step 1)

- **User terms:** "Turns gravity off, on, or flips it from this moment." A dart that flies straight for 1 s and then
  drops; a projectile that floats after its first bounce.
- **Type / events:** instant; Timeline and On impact (and chains, Delay, Repeat after them). Not On hit NPC (see
  multiplayer) and not On death (pointless).
- **Stage:** `MotionStage.DefaultForces`, `ReplacesDefaultForces` false: it runs in the graph walk, before stage 1, so
  it applies on its own tick (motion-pipeline.md already documents and headless-tested exactly this block).
- **Parameters:** `Mode` ("Gravity", `OptionParameter<GravityMode>`: Off / On / Toggle, default Off).
- **State:** none of its own; writes the shared `MotionPipeline.GravityOnSlot` (owner `MotionPipeline.DefaultForces`).
- **Menu / Arena:** `projectile.SetState(MotionPipeline.DefaultForces, MotionPipeline.GravityOnSlot, value)`; Toggle
  reads it first. No new facade member.
- **Generated:** `StateAssignment(MotionPipeline.DefaultForces, MotionPipeline.GravityOnSlot, "false" | "true" |
  "!" + StateField(...))`. The field (`defaultForces0GravityOn`) and its tests already appear only when a connected
  block is in this stage.
- **Can't show:** nothing; works in the menu previewer and the arena. Rigid body: gravity 0 while off (already wired).
- **Multiplayer:** the slot is Local, right for AI and OnTileCollide (every machine). From OnHitNPC (owner only) it
  would need Synced, and a Synced slot that every machine also writes is set back by late packets (state-slots.md):
  so the block doesn't offer On hit NPC.

### 1.2 Orbit Block (step 2)

- **User terms:** "Circles around you (or around the spot where it was) for a while."
- **Type / events:** timed; Timeline only (timed blocks can't follow other events today).
- **Stage:** `Override` (an exact circle; Freeze placed later on the timeline still wins), `ReplacesDefaultForces`
  true (the default for overrides).
- **Parameters:**

  | Key | Label | Default | Range |
  |---|---|---|---|
  | `Center` | "Circles around" (`OptionParameter<OrbitCenter>`) | Owner | Owner / Where it started / Cursor (Cursor added in step 4, with M2) |
  | `Radius` | "Radius (pixels)" | 80 | 16..400, 0 decimals |
  | `TurnsPerSecond` | "Turns per second" | 1 | 0.1..5, 1 decimal |
  | `Clockwise` | "Clockwise" (bool) | true | - |
  | `CatchUpSpeed` | "Catch-up speed" (px/tick: the most it moves per tick to get onto the circle) | 12 | 1..40, 0 decimals |

- **State (first block with its own slots):** `AngleSlot` (float, radians, Y down), `StartedSlot` (bool),
  `AnchorSlot` (Vector2, only read in "Where it started" mode). All Local: computed in AI on every machine from
  positions every machine has (Cursor mode uses M2's synced aim point instead).
- **Rule (one static helper both sides share, ARCHITECTURE 4.5 step 2):** first tick of the window: `Started = true`,
  `Anchor = Center`, `Angle = atan2(Center - centre)`; in "Where it started" mode the anchor is the centre and the
  projectile spirals out to the radius. Every tick: `Angle += direction * TurnsPerSecond * 2pi / 60`;
  `wanted = centre + (cos Angle, sin Angle) * Radius`; `Velocity = wanted - Center`, its length cut to
  `CatchUpSpeed`. Velocity, not `MoveBy`, so Terraria's tile collision still applies and On impact still fires.
- **Menu / Arena:** facade `Center`, `OwnerCenter`, `Velocity`, `GetState` / `SetState`. No new member.
- **Generated:** `ToString()` = `TimelineWindowGuard` + the same statements with `StateField` / `StateAssignment`,
  `Main.player[Projectile.owner].Center`, `MathF.Cos` / `MathF.Sin` (the generated header has `using System;`).
- **Can't show:** nothing in Owner / start modes. In the arena the owner is pinned, so "follows a moving owner" is
  only seen in a normal world ("Test in world").
- **Multiplayer:** nothing to sync in Owner / start modes.

### 1.3 Particles Block (step 3)

- **User terms:** "A burst of particles." Continuous = a Repeat node in front of it (already built).
- **Type / events:** instant; all four events (widens `SupportedEvents` like SoundBlock). Stage None.
- **Parameters:**

  | Key | Label | Default | Range |
  |---|---|---|---|
  | `Dust` | "Particle" (`OptionParameter<ParticleKind>`, `Presentation = Dropdown`) | Torch | curated list, member names = `DustID` field names: Torch, Smoke, Stone, Electric, MagicMirror, Pixie, BlueFlare, Snow, Glass, Firework_Red (all used in ExampleMod); more names only after a check against tModLoader.dll |
  | `Count` | "Amount" (`IntParameter`) | 10 | 1..50 |
  | `Speed` | "Speed" (px/tick) | 3 | 0..12, 1 decimal |
  | `SpreadDegrees` | "Spread (degrees)" | 360 | 0..360, 0 decimals |
  | `Direction` | "Aim" (`OptionParameter<ParticleAim>`; hidden at 360) | Along its flight | Along its flight / Against its flight / Up |
  | `Scale` | "Size" | 1 | 0.5..3, 1 decimal |
  | `Floats` | "No gravity" (bool) | false | - |

- **Menu / Arena:** `Count` times `projectile.World.SpawnDust(projectile.Center, dustType, velocity, Scale, Floats)`
  (NEW facade member, M1); angle and speed per particle from `Main.rand` (random on both sides: visuals only, the
  only place this plan allows the three sides to differ).
- **Generated:** a `for` loop of `Dust dust = Dust.NewDustPerfect(Projectile.Center, DustID.<Name>, velocity, 0,
  default, <scale>); dust.noGravity = true;` (signature in `Dust.cs.patch`: `NewDustPerfect(Vector2 Position, int
  Type, Vector2? Velocity = null, int Alpha = 0, Color newColor = default, float Scale = 1f)`; `noGravity` as in
  ExampleJavelinProjectile). `RequiredUsings`: `Terraria.ID`.
- **Can't show:** the menu has no Dust simulation (vanilla only updates `Main.dust` in a world; the old
  `_localDustClone` attempt in `PlayerPreviewer` is commented out). The menu draws an approximation (M6: own particle
  list, dust sheet cells); each vanilla dust type has its own update code, so only the arena shows the real look.
- **Multiplayer:** dust is local to each machine; AI / OnTileCollide / OnKill run everywhere, so everyone sees it.
  From On hit NPC only the owner sees it (same class of problem as TODOS "Bugs": OnHitNPC actions): noted, not solved.

### 1.4 Screen Shake Block (step 3)

- **User terms:** "Shakes the screen of players near the projectile."
- **Type / events:** instant; all four events. Stage None.
- **Parameters:**

  | Key | Label | Default | Range |
  |---|---|---|---|
  | `Strength` | "Strength (pixels)" | 8 | 1..30, 0 decimals |
  | `DurationSeconds` | "Duration (seconds)" | 0.3 | 0.1..2, 1 decimal (ticks: `TickRule.WaitTicks`) |
  | `VibrationsPerSecond` | "Shakes per second" | 6 | 1..20, 0 decimals |
  | `Range` | "Felt within (pixels)" | 1000 | 200..3000, 0 decimals |

- **Menu / Arena:** `projectile.World.ShakeScreen(projectile.Center, direction, Strength, VibrationsPerSecond, frames,
  Range)` (NEW, M1), direction = a random unit vector.
- **Generated:** `Main.instance.CameraModifiers.Add(new PunchCameraModifier(Projectile.Center, (Main.rand.NextFloat()
  * MathHelper.TwoPi).ToRotationVector2(), <strength>, <vibrations>, <frames>, <range>, FullName));` exactly
  ExampleMod's `MinionBossBody` call (argument order from that call; the parameter NAMES are from memory).
  `RequiredUsings`: `Terraria.Graphics.CameraModifiers`.
- **Can't show / catch:** in the arena `StageCamera.ModifyScreenPosition` sets `Main.screenPosition` outright, and
  tModLoader calls it AFTER `CameraModifiers.ApplyTo` (`Main.cs.patch`: `instance.CameraModifiers.ApplyTo(ref
  screenPosition); PlayerLoader.ModifyScreenPosition(...); SystemLoader.ModifyScreenPosition();`), so today the
  arena would swallow every shake. M6 fixes it. The menu box shakes its own drawing (approximation).
- **Multiplayer:** each machine adds its own modifier; the falloff uses that machine's player. Nothing to sync. A
  dedicated server has no camera: the generated call is wrapped in `if (!Main.dedServ)`.

### 1.5 Homing Block (step 4): "nearest enemy" and "cursor" in one class

- **User terms:** "Turns towards the nearest enemy (or your cursor) while it flies."
- **Type / events:** timed; Timeline only.
- **Stage:** `Steering` (after gravity and drag, so a homing arrow still drops). `ReplacesDefaultForces` = the
  `IgnoreGravity` setting (the property may read a setting: `MotionPipeline.DefaultForcesReplacers` asks the block on
  every use, and the generator asks once per export).
- **Parameters:**

  | Key | Label | Default | Range |
  |---|---|---|---|
  | `Target` | "Homes on" (`OptionParameter<HomingTarget>`) | Nearest enemy | Nearest enemy / Cursor |
  | `TurnDegrees` | "Turn speed (degrees per tick)" | 3 | 0.5..30, 1 decimal |
  | `Range` | "Sees enemies within (pixels)" (`VisibleWhen` Nearest enemy) | 400 | 50..2000, 0 decimals |
  | `NeedsLineOfSight` | "Not through walls" (bool, `VisibleWhen` Nearest enemy) | true | - |
  | `IgnoreGravity` | "Flies on its own (no gravity or drag)" (bool) | false | - |

- **Rule (ExampleHomingProjectile's):** find the target point (M2); none = leave the velocity alone. `speed =
  Velocity.Length()` (0 = nothing to turn); `Velocity = Velocity.ToRotation().AngleTowards(angleToTarget,
  radians(TurnDegrees)).ToRotationVector2() * speed`. `ToRotation` / `AngleTowards` / `ToRotationVector2` are
  Terraria `Utils` extensions (used that way in ExampleMod), callable from the block and written as is.
- **State:** none for "Nearest enemy": the nearest valid enemy is looked up again every tick (O(200) per projectile).
  A locked target (ExampleMod keeps it in `ai[0]`) is a later option, not in this batch. Cursor: the aim point slot
  of M2.
- **Menu / Arena:** `projectile.World.FindNearestEnemy(...)`, `TryGetEnemyCenter`, `CursorWorld` (NEW, M1).
- **Generated:** `ToString()` = window guard + M2's target statements + the rotation line; the file gets the
  `FindNearestEnemy` helper once (M4).
- **Can't show:** "Nearest enemy" in the menu previewer (no NPCs: the block's config menu and lane say "Needs an
  enemy: test it in the arena", same wording mechanism as On hit NPC's hint). Cursor works in both. In the arena the
  stage dummies are the enemies (M7: `NPC.CanBeChasedBy` is false for an immortal NPC, so they need a rule: Q5).
- **Multiplayer:** nearest enemy: every machine computes it from the NPCs it sees (as ExampleMod does). Cursor: only
  the owner knows it (M2: Synced aim point, owner writes).

### 1.6 Magnet Block (step 4)

- **User terms:** "Pulls the projectile towards a target (or pushes it away) while it flies. Several pulls and
  gravity add up."
- **Type / events:** timed; Timeline only. **Stage:** `Steering`, `ReplacesDefaultForces` false (always additive).
- **Parameters:**

  | Key | Label | Default | Range |
  |---|---|---|---|
  | `Target` | "Pulled towards" (`OptionParameter<MagnetTarget>`) | Owner | Owner / Nearest enemy / Cursor |
  | `Strength` | "Pull (pixels per tick, each tick)" | 0.5 | 0.1..3, 1 decimal |
  | `Repel` | "Push away instead" (bool) | false | - |
  | `Range` | "Works within (pixels)" | 300 | 50..2000, 0 decimals |

- **Rule:** target point from M2; when it exists and `0 < distance <= Range`: `Velocity += direction * Strength`
  (minus when `Repel`). Difference from Homing, in the InfoTags: Homing turns and keeps the speed, Magnet accelerates.
- **State / Menu / Arena / Generated / Can't show / Multiplayer:** as Homing (M1, M2, M4); Owner mode needs nothing new.

### 1.7 Debuff Block (step 5)

- **User terms:** "Sets enemies on fire, poisons them... for a few seconds."
- **Type / events:** instant; On hit NPC (its `DefaultEvent`, listed first), plus Timeline, On impact and On death in
  "Enemies nearby" scope (an explosion that burns everything around it). Stage None.
- **Parameters:** `Debuff` ("Debuff", `OptionParameter<DebuffKind>`, Dropdown; member names = `BuffID` field names:
  OnFire, Poisoned, Frostburn, Venom, Ichor, Confused, BetsysCurse are used on NPCs or named in ExampleMod; CursedInferno,
  ShadowFlame, Daybreak, Midas, Oiled are names from memory: UNVERIFIED until checked in tModLoader.dll; default
  OnFire); `DurationSeconds` ("Lasts (seconds)", 3, 0.5..30, 1 decimal; ticks through `TickRule.RoundedTicks`); the
  two scope parameters of M3 (`Affects`, `Radius`).
- **Menu / Arena:** M3's `EnemyScope.ForEach(projectile, Affects, Radius, enemy => projectile.World.AddBuff(enemy,
  buffType, ticks))` (NEW, M1/M3).
- **Generated:** M3's scope wrapper around `npc.AddBuff(BuffID.<Name>, <ticks>);` (`NPC.AddBuff(int type, int time,
  bool quiet = false)` in `NPC.cs.patch`; ExampleJavelinProjectile calls `target.AddBuff(...)` in OnHitNPC).
  `RequiredUsings`: `Terraria.ID`.
- **Can't show:** nothing in the menu (no NPCs). Arena: the dummy gets the debuff's own visuals; whether a damage-over-
  time debuff shows numbers on an `immortal` NPC is unproven (section 7).
- **Multiplayer:** `AddBuff` with `quiet = false` sends the buff from a client itself (vanilla behaviour, from memory:
  UNVERIFIED). In "Enemies nearby" scope from AI / OnTileCollide / OnKill the statements run on every machine, so M3
  wraps them in `if (Projectile.owner == Main.myPlayer)`.

### 1.8 Lifesteal Block (step 5): "Heal the owner"

- **User terms:** "Heals you when the projectile hits."
- **Type / events:** instant; On hit NPC first, plus Timeline, On impact, On death (fixed amount only). Stage None.
- **Parameters:** `Mode` ("Heals", `OptionParameter<HealMode>`: Fixed amount / Part of the damage dealt; default Fixed
  amount; "Part of the damage" does nothing outside On hit NPC and its description line says so); `Amount` ("Life",
  `IntParameter`, 5, 1..200, `VisibleWhen` Fixed); `DamagePercent` ("Of the damage (%)", 10, 1..100, 0 decimals,
  `VisibleWhen` Part of the damage; at least 1 life per hit).
- **Menu / Arena:** `projectile.World.HealOwner(amount)`; damage mode reads `projectile.World.HitDamage` (NEW, M1/M3).
- **Generated:** `if (Projectile.owner == Main.myPlayer) { Main.player[Projectile.owner].Heal(<amount or
  Math.Max(1, damageDone * P / 100)>); }` (`Player.Heal(int amount)` in `Player.cs.patch`: adds to `statLife`, capped
  at `statLifeMax2`; its green number is vanilla's own code, from memory).
- **Can't show:** nothing in the menu. Arena: works on the real player, but only visible when they are hurt
  (section 7: a way to test at less than full life).
- **Multiplayer:** owner only by the guard; whether `Player.Heal` alone syncs the life to others (vanilla lifesteal
  sends `MessageID.PlayerHeal` / `SpiritHeal`) is UNVERIFIED.
- **"Heal the target"** (TODOS): left out, Q8.

### 1.9 Push Block (step 6): "Pull enemies in or push them away" + "Knockback override"

- **User terms:** "Throws enemies away from the projectile, pulls them in, or launches them up."
- **Type / events:** instant; On hit NPC first, plus Timeline, On impact, On death in "Enemies nearby" scope. Stage
  None (it moves NPCs, not the projectile).
- **Parameters:** `Direction` ("Pushes", `OptionParameter<PushDirection>`: Away from the projectile / Towards the
  projectile / Along its flight / Away from you / Up; default Away from the projectile); `Strength` ("Speed (pixels
  per tick)", 8, 1..20, 1 decimal); `HeavyResist` ("Heavy enemies resist", bool, true: multiplied by
  `NPC.knockBackResist`, so bosses don't move); M3's `Affects`, `Radius`.
- **Menu / Arena:** `EnemyScope.ForEach(..., enemy => projectile.World.SetEnemyVelocity(enemy, velocity,
  HeavyResist))` (NEW).
- **Generated:** scope wrapper around `npc.velocity = <direction expression> * <strength> * npc.knockBackResist;`
  (`knockBackResist` is a public field, `NPC.cs.patch`; "Along its flight" in OnHitNPC uses `Projectile.velocity`,
  in OnTileCollide `oldVelocity`: the block asks M3 which hook it is in).
- **Why not a separate "Knockback override":** the weapon's knockback is already a stat (Stats tab). Changing one
  hit's knockback properly is `ModProjectile.ModifyHitNPC(NPC target, ref NPC.HitModifiers modifiers)`
  (`modifiers.Knockback`, `HitDirectionOverride`, both in `NPC.TML.Hit.cs` and ExampleMod), a hook the graph has no
  event for. A push applied in OnHitNPC gives the user the same thing (direction + strength) with no new event: Q7.
- **Can't show:** nothing in the menu. Arena: the stage dummy is pinned (`knockBackResist = 0`, `AI` zeroes its
  velocity, `StageDummySystem` re-places it every tick), so M7 adds a pushable dummy mode.
- **Multiplayer:** the server owns NPCs: a velocity set on a client's copy is overwritten at the next NPC sync.
  Singleplayer / host only for now, written in the block's doc and the pattern; not solved here.

### 1.10 Stick Block (step 7): sticks in tiles

- **User terms:** "Sticks where it lands instead of breaking." (an arrow in a wall, a mine on the floor)
- **Type / events:** impact (`ImpactActionBlock`, `KillsProjectile` false); On impact; trigger limits work as for Bounce.
- **Parameters:** `Forever` ("Until it runs out of time", bool, default true); `StickSeconds` ("Stays stuck
  (seconds)", 2, 0.1..30, 1 decimal, `VisibleWhen` not Forever; ticks through `TickRule.WaitTicks`); `Then` ("Then",
  `OptionParameter<StickEnd>`: Falls / Disappears, `VisibleWhen` not Forever).
- **State:** none of its own: it writes the motion hold (M5): `MotionPipeline.HoldUntilTickSlot` (fire tick through
  `TickRule.FireTick`, or `MotionPipeline.HoldForever`), `HoldKillsSlot`.
- **Menu / Arena / Generated:** `ExecuteBehavior`: `Velocity = Vector2.Zero` + the two `SetState`s; `ToString()`: the
  same with `StateAssignment(MotionPipeline.Hold, ...)`. The holding itself is the pipeline's (M5), in both.
- **Can't show:** nothing; the menu box's edges are the tiles. In a world a tile under a stuck projectile can be
  mined away: it then hangs in the air until the hold ends (vanilla's stuck arrows fall; not handled, noted).
- **"Sticky until" (TODOS "Conditions for other nodes"):** the duration covers the common case; a condition
  ("until an enemy is near") is `ActiveCondition` on the hold, later.
- **Multiplayer:** OnTileCollide runs on every machine: Local slots.

### 1.11 Stick To Enemy Block (step 8)

- **User terms:** "Sticks in the enemy it hits and rides along" (the javelin).
- **Type / events:** instant; On hit NPC only (`SupportedEvents` = HitNPC). Stage None (the hold does the motion).
- **Parameters:** `StickSeconds` ("Stays stuck (seconds)", 5, 0.5..30, 1 decimal); `Depth` ("Sinks in (pixels)", 0,
  0..16, 0 decimals: moved along its flight direction once, when it sticks).
- **State (M5's hold, enemy mode):** `HoldEnemySlot` (int, enemy index + 1, 0 = none), `HoldOffsetSlot` (Vector2,
  from the enemy's centre), `HoldUntilTickSlot`; `HoldKillsSlot` = true. Enemy and offset are Synced (the owner
  decides them in OnHitNPC, exactly ExampleJavelin's `ai[0]` / `ai[1]` + `netUpdate`); the until-tick is sent as
  "ticks left", never as a tick (each machine counts its own `elapsedTicks`, state-slots.md).
- **Menu / Arena:** `World.HitEnemy`, `TryGetEnemyCenter`, `projectile.StopDealingDamage()` (NEW facade member:
  `Projectile.damage = 0; Projectile.penetrate = -1; Projectile.tileCollide = false;`, so the hit that sticks is its
  last and it isn't killed when pierce runs out; ExampleJavelin sets `damage = 0` and `tileCollide = false` the same
  way; `OnHitNPCWithProj` is called before the `if (penetrate > 0)` decrement in `Projectile.Damage`,
  `Projectile.cs.patch`).
- **Generated:** the same statements with `target.whoAmI`, `target.Center`, then the hold stage's enemy branch (M5).
- **Can't show:** nothing in the menu. Arena: on the stage dummy (still) and the pushable dummy (rides along).
- **Multiplayer:** the first Synced slots: the interpreter needs `SendExtraAI` / `ReceiveExtraAI` (in-world-
  interpreter.md lists it as missing), the generator already writes them.

### 1.12 Spin Block (step 9, added 2026-11-13)

- **User terms (the user):** "a spin block that acts like the speed block but only adds spin to it".
- **Choices made for the user (main session, change freely):** `InstantActionBlock`, Motion group, the same events as
  SpeedBlock (its default: Timeline and On hit NPC); one effect only: ADD to the rigid body's angular velocity; no Set
  mode (could be added later as an option, like Speed's modes).
- **Parameters:** `Spin` ("Spin added (radians per tick, + = clockwise)", 0.2, -0.5..0.5 = the Launch Spin slider's range,
  2 decimals).
- **Rule (all sides):** `spin = Clamp(spin + Spin, -RigidBodyPhysics.MaxSpin, RigidBodyPhysics.MaxSpin)` (the clamp
  RigidBodyPhysics.Step uses). Stage None: it doesn't touch the velocity.
- **Menu / Arena:** new facade member `float Spin { get; set; }` (SimulatorProjectile and RealProjectileFacade `_spin`).
- **Generated:** `_spin = MathHelper.Clamp(_spin + 0.2f, -MaxSpin, MaxSpin);` (the field and constant
  ProjectileMotionCodeGenerator writes in rigid-body mode); in Simple physics a comment only (no `_spin` field exists).
- **Can't show:** nothing in Simple physics (the rotation follows the velocity): the description says "Rigid body physics
  only". The kick fades: Stability damps the spin and the drag torque turns the sprite into the airflow (TODOS "REWORK
  physics"; RigidBodyPhysics unchanged).
- **Multiplayer:** from the timeline every machine adds it; from On hit NPC only the owner (the spin isn't synced:
  a small visual difference on other clients).

### 1.13 Follow Cursor Block (step 10, 2026-11-13)

- **Why:** the user tested the Homing Block's Cursor target in-game: a fixed turn rate makes the projectile orbit the
  cursor. They want vanilla Magic Missile's feel (`Projectile.AI_009_MagicMissiles`, IL read: on the owner's machine, while
  channeling, the target is `Main.MouseWorld` limited to the player's reach, stored in ai[0]/ai[1] with netUpdate when it
  changes; beyond 64 px `velocity = SafeNormalize(target - Center) * min(32, distance)` with a 45 degree kick of 4 below
  speed 4; within 64 px `velocity = velocity * 0.3 + (target - Center) * 0.3`). Homing loses its Cursor target (nearest
  enemy only); Orbit and Magnet keep theirs.
- **Type / events:** timed, Motion group, Timeline (as Orbit); stage Override, no gravity or drag while it runs.
- **Parameters (the user's answers, defaults decided here):** `Mode` (Follow / Circle around, first); `Radius` (80,
  16..400), `TurnsPerSecond` (1, 0.1..5), `Clockwise` (true): Circle around only, Orbit's parameters; `MaxSpeed` (32 =
  vanilla, 1..64); `FollowSpeed` (4 px/tick each tick: from rest to 32 in 8 ticks; 0.5..20, 20 = instant = vanilla's
  clipped feel); `WhenEnds` (Restores its old speed / Keeps its current velocity; default Restores); `OnlyWhileHolding`
  (default off: works without holding, in the menu too); `WhenReleased` (Stops for good = vanilla / Follows again when
  held; default Stops for good).
- **Rule (one for both modes):** the chased point is the cursor (Follow) or `cursor + radius * (cos a, sin a)` with `a`
  advancing by `OrbitBlock.AngleStep` every tick, starting at the angle from the cursor to the projectile (Circle around).
  Wanted speed = min(max, distance, `sqrt(f*f/4 + 2*f*d) - f/2`) (the speed it can stop from in that distance when it slows
  by f each tick), towards the point; Circle around adds the point's own move this tick (the circle tangent, feed-forward)
  and caps the sum at the max. The velocity moves towards the wanted one by at most f (instant at the top). It ends (the
  tick after its window, or when the button is released) with "When it ends".
- **Sides:** runner = `FollowCursorBlock.ExecuteBehavior` / `OnWindowEnd`; generated = the same statements (window code +
  the end moment's guard); cursor and button through TargetSelector's Synced slots.

## 2. Shared mechanisms (each built once, with its pattern)

### M1. The world around the projectile: `IBehaviorWorld` (pattern `behavior-world.md`, DRAFT; updates `projectile-facade.md`)

Blocks only see `IBehaviorProjectile`; everything "outside the projectile" goes behind ONE new facade member,
`IBehaviorWorld World { get; }`, so the projectile facade doesn't grow by ten members and the menu / arena split is two
small classes. Members are added by the step that first needs them (facade rule: no speculative members), each named
after its Terraria member:

| Member | Terraria meaning (arena `RealWorld`, generated code) | Menu `PreviewWorld` | First used |
|---|---|---|---|
| `void SpawnDust(Vector2 position, int dustType, Vector2 velocity, float scale, bool noGravity)` | `Dust.NewDustPerfect` + `noGravity` | adds to the preview particle list (M6) | step 3 |
| `void ShakeScreen(Vector2 from, Vector2 direction, float strength, float vibrationsPerSecond, int frames, float range)` | `Main.instance.CameraModifiers.Add(new PunchCameraModifier(...))`; in the arena through `StageCamera` (M6) | shakes the previewer's drawing (M6) | step 3 |
| `bool IsOwnerMachine` | `Projectile.owner == Main.myPlayer` | true | step 4 |
| `Vector2 CursorWorld` | `Main.MouseWorld` (`Main.cs.patch`), only meaningful where `IsOwnerMachine` | the mouse in simulation space (inverse of `PlayerPreviewer.ToScreenPosition`, like `ToSimulationBounds`) | step 4 |
| `int FindNearestEnemy(Vector2 from, float maxDistance, bool needsLineOfSight)` (-1 = none) | the generated `FindNearestEnemy` helper: `foreach (NPC npc in Main.ActiveNPCs)`, `npc.CanBeChasedBy()`, `Vector2.DistanceSquared`, `Collision.CanHit(from, 1, 1, npc.position, npc.width, npc.height)` (ExampleHomingProjectile, line for line) | -1 (no NPCs; Q4 for a preview target) | step 4 |
| `bool TryGetEnemyCenter(int enemy, out Vector2 center)` | `Main.npc[enemy]`: `active`, `Center` | false | step 4 |
| `int HitEnemy` / `int HitDamage` | OnHitNPC's `target.whoAmI` / `damageDone`, set by the host before `BehaviorRunner.OnHitNPC()` and cleared after (like `ImpactOldVelocity`); -1 / 0 elsewhere | -1 / 0 | step 5 |
| `IEnumerable<int> EnemiesWithin(Vector2 from, float radius)` | active, not `friendly`, `lifeMax > 5`, not `dontTakeDamage`, centre within the radius (NOT `CanBeChasedBy`: a debuff should reach a target dummy) | empty | step 5 |
| `void AddBuff(int enemy, int buffType, int ticks)` | `NPC.AddBuff` | - | step 5 |
| `void HealOwner(int amount)` | `Main.player[Projectile.owner].Heal(amount)` on the owner's machine | nothing | step 5 |
| `void SetEnemyVelocity(int enemy, Vector2 velocity, bool scaledByKnockbackResist)` | `npc.velocity = velocity * (scaled ? npc.knockBackResist : 1f)` | - | step 6 |

Enemies are `int` indexes into `Main.npc` (`NPC.whoAmI`), never `NPC` objects, so `Content/Behavior` keeps no Terraria
entity types in its interfaces and a slot can store one. `SimulatorProjectile.World` = one `PreviewWorld` owned by
`PlayerPreviewer`; `RealProjectileFacade.World` = a `RealWorld` over its `Projectile`. `SoundBlock` calls
`ExecuteBehavior(null)`: blocks that use `World` are never previewed that way (only Sound has an "on edit" preview).

### M2. Target selector (pattern `targets.md`, DRAFT). Used by: Homing, Magnet, Orbit (cursor centre); later Recall / Teleport's "to owner", "Homing only within range"

`Content/Behavior/Targets/TargetSelector.cs`, one rule for "where is the target point", in two dialects:

- `TargetKind` (Owner / NearestEnemy / Cursor); each block declares its own `OptionParameter` with the subset it
  offers (enum member names are stored values: keep them equal across blocks).
- Runner side: `static bool TryResolve(IBehaviorProjectile projectile, IStateOwner owner, TargetKind kind, float range,
  bool needsLineOfSight, out Vector2 point)`. Owner: `OwnerCenter`. NearestEnemy: `World.FindNearestEnemy` +
  `TryGetEnemyCenter`. Cursor: on the owner's machine it writes `World.CursorWorld` into the block's `AimSlot`
  (`TargetSelector.AimSlot`, Vector2, Synced) when it moved more than `TargetSelector.AimSyncDistance` (a named
  constant, 16 px) and every machine returns the slot's value.
- Generator side: `static string Statements(ActionBlock block, TargetKind kind, ...)` returns the statements that
  declare `Vector2 targetPoint; bool hasTarget;` for the block's code: Owner: `Main.player[Projectile.owner].Center`;
  NearestEnemy: `NPC homingNpc = FindNearestEnemy(<range>f, <los>);` (helper from M4); Cursor: `if (Projectile.owner
  == Main.myPlayer && Vector2.DistanceSquared(<aim>, Main.MouseWorld) > 256f) { <StateAssignment: aim =
  Main.MouseWorld + netUpdate> }` then `targetPoint = <aim>`.
- A block using the Cursor kind declares `TargetSelector.AimSlot` in its `StateSlots` only in that mode (slots may
  depend on settings, as RepeatNode's do).
- Multiplayer: the aim slot is the first slot written every few ticks by the owner. `netUpdate` is rate-limited by
  vanilla's `netSpam`; other machines see the cursor a little late. Unproven (section 7).

### M3. Hit context and enemy scope (pattern `enemy-effects.md`, DRAFT). Used by: Debuff, Lifesteal, Push, Stick to enemy; later Heal target, Area visuals, "hit an enemy" condition

ARCHITECTURE_REVIEW 5.3: an effect, and WHO it applies to. "Area" is the second half, not a block.

- **Hit context:** `InterpreterProjectile.OnHitNPC(target, hit, damageDone)` sets `RealWorld.HitEnemy` / `HitDamage`,
  calls the runner, clears them. Generated code simply has `target` and `damageDone` in scope inside OnHitNPC.
- **The block must know its hook to write code:** `InstantActionBlock` gets `protected virtual string
  ActionStatements(GraphEventType eventType) => ActionStatements();`; the sealed `GenerateStatements(eventType)` calls
  it (the timeline `ToString()` passes Spawn). Existing blocks don't change. The runner side needs nothing: the
  block reads `World.HitEnemy`.
- **Scope parameters,** declared once in `EnemyScope` and reused by each block (like `TriggerLimit`'s public static
  descriptors): `Affects` ("Affects", `OptionParameter<EnemyScopeKind>`: The enemy hit / Enemies nearby; default The
  enemy hit) and `Radius` ("Within (pixels)", 120, 16..800, 0 decimals, `VisibleWhen` Enemies nearby).
- **Rule:** `EnemyScope.ForEach(projectile, kind, radius, Action<int> effect)`: "The enemy hit" = `World.HitEnemy` when
  there is one, else nothing; "Enemies nearby" = `World.EnemiesWithin(projectile.Center, radius)`, only where
  `World.IsOwnerMachine`. Generated twin `EnemyScope.Wrap(eventType, kind, radius, npcStatements)`: "The enemy hit" in
  OnHitNPC = `{ NPC npc = target; ... }`, in another hook = a comment line saying it only works on hit; "Enemies
  nearby" = `if (Projectile.owner == Main.myPlayer) { foreach (NPC npc in Main.ActiveNPCs) { if (!npc.active ||
  npc.friendly || npc.lifeMax <= 5 || npc.dontTakeDamage) continue; if (Vector2.DistanceSquared(npc.Center,
  Projectile.Center) > <r * r>f) continue; ... } }` (`Main.ActiveNPCs`: `Main.TML.cs`).
- **"The enemy hit" outside On hit NPC** can be built (the block supports all four events so "Enemies nearby" works
  there): the config menu shows a wrapped warning line under the option when the chosen event has no hit enemy, and
  the block does nothing (both sides). Cheaper than making `SupportedEvents` depend on a setting.
- **On hit NPC texts are stale:** `GraphEventInfo.Description` / `CanRepeat` / `AllowsDelay` and
  `BehaviorRunner.OnHitNPC`'s comment still say "pierces 1 NPC, so it then dies"; since the pierce stat the event
  can fire several times. Step 5 fixes the texts; trigger limits and Delay after On hit NPC stay as they are
  (out of scope, noted in section 6).
- **TODOS bug "OnHitNPC actions don't set netUpdate":** fixed in the same step, in one place: the generated OnHitNPC
  ends with `Projectile.netUpdate = true;` when any action reached from it has a `MotionStage` other than None or
  moves the projectile, and `InterpreterProjectile.OnHitNPC` does the same.

### M4. Generated helper methods (updates `code-generation.md`, `action-blocks.md`). Used by: Homing, Magnet (and Orbit's shared math if it is written as a helper)

"`FindNearestEnemy` is written once per file": `ActionBlock` gets `public virtual IEnumerable<GeneratedHelper>
RequiredHelpers` (key + method source, like `RequiredUsings`); `BehaviorCodeGenerator.RequiredHelpers()` collects them
from connected actions, de-duplicated by key, and `WeaponCompiler.GenerateProjectileCode` writes them next to
`motion.AppendHelperMethods`. Helper names join `BehaviorCodeGenerator`'s reserved names so a state field can't clash.
ARCHITECTURE decision 2 (generated mods call a shared runtime) isn't built: helpers are written into the file, as
`StepRigidBody` is; they move to the runtime when it exists (Q12).

### M5. Motion hold (updates `motion-pipeline.md`, `state-slots.md`, `behavior-runner.md`). Used by: Stick, Stick to enemy; later "Sticky until", Freeze from an event

Sticking is not a timeline window: it starts in an event hook and lasts across ticks, and timed blocks can't follow
events. Instead of a general "latched block" framework (no third user yet: the 3-users guardrail), the pipeline gets
one more piece of shared state, exactly like `GravityOnSlot`:

- `MotionPipeline.Hold` (shared `IStateOwner`) with `HoldUntilTickSlot` (int, `TickRule.NotScheduled` = not held,
  `MotionPipeline.HoldForever` = until death), `HoldKillsSlot` (bool), and for the enemy mode `HoldEnemySlot` (int),
  `HoldOffsetSlot` (Vector2).
- Rule in `MotionPipeline` (both sides call it): `IsHeld(projectile)` = the until-tick is scheduled and
  `ElapsedTicks < untilTick`. On a held tick: stage 1 and stage 2 are skipped; after stage 3: enemy mode = if the
  enemy is still there `MoveBy(enemyCentre + offset - Center)`, else the hold ends; `Velocity = Vector2.Zero`;
  `RotationFollowsMotion = false`. On the tick the hold ends: slot back to not scheduled, `Kill()` when `HoldKills`.
- Generated: `MotionPipelineCodeGenerator` writes `bool held = ...` after the graph walk, adds `&& !held` to
  `applyDefaultForces` and the steering stage, and a "hold" block after the overrides. The fields
  (`motionHold0UntilTick`...) exist only when a connected block writes the hold (`MotionPipeline.UsesHold(graph)`,
  like `ChangesDefaultForces`), so every existing projectile generates byte-identical code.
- A held projectile has zero velocity, so tile collision doesn't fire again (no change in velocity) and the
  generated rotation rule (`velocity != Vector2.Zero`) keeps its angle.

### M6. Preview effects layer (pattern `preview-effects.md`, DRAFT; updates `previewer-simulation.md`, `stage-lock-camera.md`). Used by: Particles, Screen shake; later Area visuals, trails

- **Menu:** `Content/Previewer/PreviewEffects.cs`, owned by `PlayerPreviewer`, stepped at the fixed 1/60 s with the
  projectiles: a particle list (position, velocity, scale, source rectangle, `noGravity`; named constants for the
  approximate gravity, drag and shrink the commented-out `DrawDust` used) drawn from `TextureAssets.Dust` (sheet
  layout: 10 px cells, column = dust type, 3 rows: from memory of vanilla, UNVERIFIED, checked in step 3), and a
  shake offset (strength decaying over the frames, a sine at the vibration rate) added in `ToScreenPosition`.
- **Arena:** dust is the real `Dust`. Shake: `StageCamera` owns its own camera-modifier stack
  (`Terraria.Graphics.CameraModifiers.CameraModifierStack`, the type of `Main.instance.CameraModifiers`: class name
  from memory, UNVERIFIED) and applies it AFTER setting its fixed position; `RealWorld.ShakeScreen` adds the
  `PunchCameraModifier` there when `WorkshopArena.IsPlayerInside`, else to `Main.instance.CameraModifiers`.

### M7. Arena test targets (updates `stage-dummy-npc.md`; texts in `GraphEventInfo`). Used by: Homing, Magnet, Push, Stick to enemy

- **Homing needs a target it is allowed to chase:** vanilla's `NPC.CanBeChasedBy` returns false for an `immortal` NPC,
  so neither the generated code nor the interpreter would ever home on a stage dummy. Recommended (Q5): the dummy
  stops being `immortal` and instead refills its life every tick in its `AI` (`NPC.life = NPC.lifeMax`), with a
  `lifeMax` high enough that one hit can't kill it; then `CanBeChasedBy` is true and all three sides keep ONE rule.
  `stage-dummy-npc.md` is VERIFIED with `immortal`, so this is a change to a verified pattern and must be re-tested.
- **Push needs a target that moves:** a previewer setting "Dummies can be pushed" (`WorkshopValues` +
  `StageDefinition`, a checkbox in `PreviewerControlPanel`): while on, the dummies get `knockBackResist = 1`, gravity
  and tile collision, `StageDummy.AI` stops zeroing the velocity, and `StageDummySystem` only puts a dummy back on its
  spot after `ArenaLayout.DummyReturnTicks` without being hit (a named constant).
- **On hit NPC can repeat:** texts only (M3).

## 3. Underspecified blocks: proposed scope

### 3.1 Effect ("change an entity property from a list of options")

Proposed concrete scope, if wanted: a **Property Block** (instant, all events): `Property` (Size / Opacity / Damage /
Passes through tiles) + a value. Each property costs a facade member and a previewer / interpreter / generated triple:
`Projectile.scale` (drawn size; the hitbox doesn't follow), `Projectile.Opacity` / `alpha` (the PreDraw already uses
`GetAlpha`), `Projectile.damage` (invisible in the menu), `Projectile.tileCollide` (the menu box must honour it).
Recommendation: **after this batch**: it is four small features in one block, none on the TODOS combat / movement
lists, and it is the natural partner of Tween (a size or opacity that changes over time). Q10.

### 3.2 Tween ("change any slider value over time")

What it really needs: a setting's value becomes a function of the projectile's age instead of one number. Parameters
make the UI side easy (pick any `FloatParameter` of any block by key), but every block's generated code prints its
settings as literals (`GeneratedCodeFormat.Float(Strength)`); a tweened setting has to print an expression
(`MathHelper.Lerp(a, b, t)`) and the runner has to read the same value per projectile. That is a cross-cutting
"value source" mechanism touching every block and both generators, and the release notes list it as undecided (the
automation-track alternative). Recommendation: **its own plan after this batch**; nothing here blocks it (all new
settings are parameters read through properties). Q11.

### 3.3 Area ("configure a sprite and an effect over an area")

Two halves. The effect over an area = the "Enemies nearby" scope of Debuff / Push (M3), built in step 5. The sprite
over an area = a drawn layer (a texture scaled to the radius, exported with the mod): that is ARCHITECTURE 5.4's
visual layer, which also carries multi-layer sprites (TODOS "Next features") and should be designed once.
Recommendation: no Area block; until the visual layer exists, a Particles block chained after the effect shows the
blast. Q9.

### 3.4 Sticky ("until")

Split into Stick (tiles, step 7) and Stick to enemy (step 8), both with a duration or "until it runs out of time".
"Until a condition" waits for conditions on other nodes (TODOS). Q6 asks whether step 8 is in this batch.

## 4. Build order (each step ends with an in-game test; S = about one file + docs, M = 4 to 8 files, L = more)

| Step | What | Size | Depends on | In-game test at the end |
|---|---|---|---|---|
| 1 | `BlockGroup.Combat` / `Effects` (texts), **Gravity Block** (BUILT 2026-11-12, not tested in-game) | S | - | 6.1 |
| 2 | **Orbit Block** (Owner / Where it started): the first block with its own state slots (BUILT 2026-11-12, not tested in-game) | S-M | - | 6.2 |
| 3 | M1 (`IBehaviorWorld`, effects half) + M6 + **Particles** + **Screen shake**; `ActionBlock`'s default config section passes the popup host so Dropdown options open (today the block menu falls back to a row of buttons) (BUILT 2026-11-12, not tested in-game) | M-L | - | 6.3 |
| 4 | M1 (targets half) + M2 + M4 + M7 (chaseable dummy) + **Homing** + **Magnet** + Orbit's Cursor centre (BUILT 2026-11-13, not tested in-game) | L | 3 | 6.4 |
| 5 | M3 (hit context, enemy scope, `ActionStatements(eventType)`, OnHitNPC texts + netUpdate) + **Debuff** + **Lifesteal** (BUILT 2026-11-13, not tested in-game) | M-L | 3 | 6.5 |
| 6 | **Push** + M7 (pushable dummies) (BUILT 2026-11-13, not tested in-game) | M | 5 | 6.6 |
| 7 | M5 (motion hold) + **Stick** (BUILT 2026-11-13, not tested in-game) | M | - (can move earlier) | 6.7 |
| 8 | **Stick to enemy** + Synced slots in the interpreter (`SendExtraAI` / `ReceiveExtraAI`) (BUILT 2026-11-13, not tested in-game) | M | 5, 7 | 6.8 |
| 9 | **Spin** (facade `Spin`) (added by the user 2026-11-13; BUILT 2026-11-13, not tested in-game) | S | - | 8.9 below |
| 10 | **Follow Cursor** + window end moment + world `OwnerControlUseItem`; Homing loses Cursor (BUILT 2026-11-13, not tested in-game) | M | 4 | 8.10 below |
| later | Property (Effect) block, Tween, Area visuals, Heal target, locked homing target, conditions on the hold | - | own plans | - |

Steps 1, 2 and 7 touch no NPC and no new facade part: they can be done in any order or first. Every step that adds
or changes generated code also runs the headless harnesses (behavior-graph.md "Checking": previewer vs compiled
generated code, tick by tick; a graph without the new blocks must generate byte-identical code).

## 5. Files and patterns per step

- **Step 1.** Added: `Content/ActionBlocks/Blocks/GravityBlock.cs` + `.png`. Changed: `BlockGroup.cs` (two members,
  `Label` / `Description`). Docs: CLAUDE.md (ActionBlocks, groups), TODOS.md. Patterns: `motion-pipeline.md` (the
  table's "future" row, real example), `action-blocks.md` (groups list, example list).
- **Step 2.** Added: `Blocks/OrbitBlock.cs` + `.png`. Patterns: `action-blocks.md` (the "block with state" snippet
  gets a real example), `state-slots.md` (real example), `motion-pipeline.md` (table row).
- **Step 3.** Added: `Content/Behavior/IBehaviorWorld.cs`; `Content/Previewer/PreviewWorld.cs`, `PreviewEffects.cs`;
  `Content/Projectiles/RealWorld.cs`; `Blocks/ParticlesBlock.cs`, `ScreenShakeBlock.cs` + `.png`s. Changed:
  `IBehaviorProjectile.cs` (`World`), `SimulatorProjectile.cs`, `PlayerPreviewer.cs` (owns the world and effects,
  shake offset, draws particles; the dead `_localDustClone` code goes), `RealProjectileFacade.cs`,
  `World/StageCamera.cs` (own modifier stack), `ActionBlock.cs` (popup host to `ParameterEditor`),
  `GeneratedCodeConstants.cs` (the new member names). Patterns: NEW `behavior-world.md`, `preview-effects.md` (DRAFT
  + SKILL.md rows); `projectile-facade.md`, `previewer-simulation.md`, `stage-lock-camera.md` (VERIFIED: the camera
  change must be re-tested), `in-world-interpreter.md`, `parameters.md` (dropdowns in block menus).
- **Step 4.** Added: `Content/Behavior/Targets/TargetKind.cs`, `TargetSelector.cs`; `Content/CodeGeneration/
  GeneratedHelper.cs`; `Blocks/HomingBlock.cs`, `MagnetBlock.cs` + `.png`s. Changed: `IBehaviorWorld.cs` + both
  worlds, `ActionBlock.cs` (`RequiredHelpers`), `BehaviorCodeGenerator.cs`, `WeaponCompiler.cs`, `OrbitBlock.cs`
  (Cursor), `World/StageDummy.cs` (Q5), the config menu / lane hint for "needs an enemy"
  (`ActionBlockConfigMenu.cs`, a `virtual bool NeedsEnemies` on the block). Patterns: NEW `targets.md`;
  `behavior-world.md`, `code-generation.md`, `action-blocks.md`, `motion-pipeline.md`, `state-slots.md` (the first
  Synced slot), `stage-dummy-npc.md` (VERIFIED: re-test).
- **Step 5.** Added: `Content/Behavior/Targets/EnemyScope.cs`; `Blocks/DebuffBlock.cs`, `LifestealBlock.cs` +
  `.png`s. Changed: `ActionBlock.cs` (`ActionStatements(eventType)`), `IBehaviorWorld.cs` + both worlds,
  `InterpreterProjectile.cs` (hit context, netUpdate), `BehaviorCodeGenerator.cs` (netUpdate at the end of OnHitNPC),
  `GraphEventInfo.cs` + `BehaviorRunner.cs` (texts), `ActionBlockConfigMenu.cs` (scope warning line). Patterns: NEW
  `enemy-effects.md`; `behavior-graph.md` (On hit NPC facts), `action-blocks.md`, `behavior-world.md`,
  `in-world-interpreter.md`, `behavior-runner.md` (VERIFIED: the host sets the hit context). TODOS: the OnHitNPC
  netUpdate bug.
- **Step 6.** Added: `Blocks/PushBlock.cs` + `.png`. Changed: `IBehaviorWorld.cs` + worlds, `StageDummy.cs`,
  `StageDummySystem.cs`, `ArenaLayout.cs`, `WorkshopValues` + `StageDefinition.cs`, `PreviewerControlPanel.cs`.
  Patterns: `enemy-effects.md`, `stage-dummy-npc.md`.
- **Step 7.** Added: `Blocks/StickBlock.cs` + `.png`. Changed: `MotionPipeline.cs`, `BehaviorRunner.cs`,
  `MotionPipelineCodeGenerator.cs`, `BehaviorCodeGenerator.cs` (hold fields), `ProjectileMotionCodeGenerator.cs` if
  the rigid-body step needs the held test. Patterns: `motion-pipeline.md`, `behavior-runner.md` (VERIFIED: re-test),
  `state-slots.md`, `action-blocks-impact.md`.
- **Step 8.** Added: `Blocks/StickToEnemyBlock.cs` + `.png`. Changed: `MotionPipeline.cs` + both twins (enemy mode),
  `IBehaviorProjectile.cs` (`StopDealingDamage`) + both hosts, `InterpreterProjectile.cs` (`SendExtraAI` /
  `ReceiveExtraAI` over the facade's `StateStore`, declaration order), `GeneratedStateFields.cs` only if "ticks left"
  needs a new write form. Patterns: `state-slots.md`, `in-world-interpreter.md`, `projectile-facade.md`,
  `motion-pipeline.md`, `enemy-effects.md`.

Patterns read for this plan: VERIFIED `behavior-runner.md`, `in-world-interpreter.md`, `stage-dummy-npc.md`,
`stage-lock-camera.md` (by its code); DRAFT `action-blocks.md`, `action-blocks-impact.md`, `motion-pipeline.md`,
`behavior-graph.md`, `state-slots.md`, `parameters.md`, `projectile-facade.md`, `code-generation.md`, `conditions.md`.

## 6. Out of scope (noted, not proposed here)

- Trigger limits and Delay / Repeat after On hit NPC (possible now that a projectile can pierce; `CanRepeat` /
  `AllowsDelay` stay as they are).
- Timed blocks started from an event ("on impact: home for 2 s"): needs windows relative to an event, a graph change.
- "Mirror with the player's direction" (TODOS Physics): its hook point in `MotionPipeline` also applies to Orbit's
  Clockwise and Push's directions; built with that TODO, not here.
- More Branch conditions ("hit an enemy", "enemy within range"): cheap once M1 exists, one class each (conditions.md).
- Player targets (other players as heal / buff targets, PvP), multiplayer co-creation sync of the new settings.
- Custom particle sprites (a generated `ModDust` + its texture): Q14.

## 7. Unproven in-game (to check when each step is built; nothing below is used on trust)

Verified in tModLoader source / ExampleMod (file read): `ModProjectile.ModifyHitNPC` / `OnHitNPC` signatures;
`NPC.HitModifiers.Knockback` / `HitDirectionOverride`; `NPC.AddBuff(int, int, bool)`; `Player.Heal(int)`;
`NPC.CanBeChasedBy` (false for `immortal`); `Main.ActiveNPCs`; `Main.MouseWorld`; `Dust.NewDustPerfect` /
`NewDustDirect` signatures and `dust.noGravity`; `PunchCameraModifier` + `Main.instance.CameraModifiers.Add` (ExampleMod
MinionBossBody, `using Terraria.Graphics.CameraModifiers`); camera modifiers applied before
`ModSystem.ModifyScreenPosition`; `Collision.CanHit(Vector2, int, int, Vector2, int, int)`; `OnHitNPCWithProj` called
before the penetrate decrement; `Projectile.stopsDealingDamageAfterPenetrateHits`; `Projectile.tileCollide`;
`AngleTowards` / `ToRotationVector2` / `ToRotation` (ExampleHomingProjectile).

UNVERIFIED (from memory or inferred; each is checked in tModLoader.dll or in-game in its step, never guessed around):

- `PunchCameraModifier`'s parameter names and meanings beyond ExampleMod's one call (which argument is frames vs
  falloff); the class name `CameraModifierStack` and that a second stack can be applied by hand (step 3).
- The dust sheet layout in `TextureAssets.Dust` for the menu approximation (step 3).
- `DustID` / `BuffID` names not used in ExampleMod (CursedInferno, ShadowFlame, Daybreak, Midas, Oiled; any extra
  dust): checked against tModLoader.dll before they enter an enum (steps 3, 5).
- Whether `Dust.NewDustPerfect` is safe on a dedicated server without a `Main.dedServ` guard (ExampleMod doesn't guard).
- A damage-over-time debuff on the stage dummy (immortal today, life refilled after Q5); buff immunity of a ModNPC
  (step 5).
- `Player.Heal` in multiplayer (sync), and that it shows the green number by itself (step 5).
- Setting `NPC.velocity` from a multiplayer client (step 6: documented as singleplayer / host only).
- A projectile with `damage = 0` and `penetrate = -1` really stops hitting and survives the hit that set them
  (`Projectile.Damage`'s unpatched vanilla conditions; step 8); `MoveBy` every tick while `tileCollide` is false.
- The dummy as a non-immortal NPC that refills its life: no death, no despawn, damage numbers still shown (step 4).
- A Synced slot written from AI every few ticks by the owner (`netSpam`), and `SendExtraAI` / `ReceiveExtraAI` on
  `InterpreterProjectile` (steps 4, 8). Multiplayer is untested everywhere in the project.
- `Projectile.velocity = wanted - Center` as an orbit against real tiles (slopes) and at high turn rates (step 2).
- A lifesteal test below full life: the arena player is never hurt (step 5: a debug "hurt me" button, or test in a
  normal world).

## 8. Test in-game (per step; menu = main-menu previewer, arena = stage mode, export = build the generated mod)

1. **Gravity:** the picker shows the block under Motion with its icon; Off at 0.5 s on a falling projectile: it flies
   straight from that moment (menu + arena); On later: it drops again; Toggle on impact with Bounce: gravity flips at
   every bounce; export: same path; a weapon without the block exports the same file as before.
2. **Orbit:** Owner mode for 3 s: joins a circle of the set radius around the player and leaves on its last velocity;
   "Where it started": spirals out and circles that spot; Clockwise off reverses; a Freeze inside the window stops
   it; two projectiles in flight don't share their angle; export matches.
3. **Particles / shake:** the Effects group appears; a burst on the timeline, on impact and on death in the menu
   (approximate look) and the arena (real dust); Repeat in front = a trail; the particle dropdown opens and picks;
   shake on impact moves the menu box's picture and, in the arena, the world view (and the UI half stays still);
   leaving the arena: a shake in a normal world still works; export matches.
4. **Homing / Magnet:** arena: the projectile curves onto the nearest dummy, not through the pillar with "Not
   through walls"; with gravity it still sinks, with "Flies on its own" it doesn't; Cursor: follows the mouse in the
   menu and the arena; Magnet Owner: comes back and overshoots like a spring, two Magnets add up; the menu shows the
   "needs an enemy" hint for enemy targets; the dummies still take hits, show numbers and never die; export on a
   real enemy.
5. **Debuff / Lifesteal:** On hit NPC: the dummy burns for the set time; "Enemies nearby" on death: every dummy in the
   radius burns, one outside doesn't; "The enemy hit" on the timeline shows the warning and does nothing; lifesteal
   heals a hurt player by the fixed amount / the share of the damage; pierce 3: the effect runs on each enemy hit;
   the On hit NPC texts no longer say "dies on that hit"; export matches.
6. **Push:** "Dummies can be pushed" on: a hit throws the dummy away / pulls it in / launches it up, it lands and
   walks back to its spot after the delay; off: nothing moves; "Heavy enemies resist" on a boss in a normal world.
7. **Stick:** sticks in the floor, a wall, the ceiling, a slope and a platform (arena) and the box edges (menu); for
   2 s then falls / disappears; forever: stays until the lifetime ends, On death still runs; max 1 trigger + Bounce
   second: sticks once, then bounces; export matches.
8. **Stick to enemy:** sticks in the dummy where it hit, deals no further damage, with pushable dummies it rides
   along; disappears after its time or when the enemy is gone; pierce 3 still sticks on the first hit; export matches.

10. **Follow Cursor:** Follow: flies to the cursor and rests on it, no circling or wobble; Follow speed 20 = snappy
    (vanilla), 1 = smooth; Circle around: circles the cursor at the radius and follows it when it moves; "Only while
    holding": menu = left mouse held over the previewer, arena = auto-swing or holding the click on the stage; release =
    stops for good / follows again; "When it ends" after the window; export matches.
9. **Spin:** rigid body: a Spin at 0.3 s visibly speeds up the tumbling and fades (Stability); a negative value spins the
   other way; Simple physics: no visible change; menu, arena and export look the same; Spin on hit NPC in the arena.

## 9. Open questions for the user (recommended answer first)

1. **Scope of this batch.** Recommended: the 11 blocks of section 0 in the order of section 4 (steps 1 to 8), with
   Effect, Tween and Area's sprite left for their own plans. Alternative: stop after step 6 (no Stick) to reach the
   UI pass sooner, or name the blocks you want first.
2. **New groups.** Recommended: add Combat (Debuff, Lifesteal, Push) and Effects (Particles, Screen shake); Stick and
   Stick to enemy under Collision; Gravity, Orbit, Homing, Magnet under Motion. Alternative: put Particles / Shake
   under Appearance and keep five groups.
3. **Homing: one block or two?** Recommended: one Homing Block with "Homes on: Nearest enemy / Cursor" (same rule,
   one lane, one icon). Alternative: two blocks as TODOS lists them.
4. **Enemies in the menu previewer.** Recommended: none in this batch: enemy-based blocks show "Needs an enemy: test
   it in the arena" in the menu, like On hit NPC does today, and the arena is where they are tested. Alternative: a
   draggable preview target in the menu box (homing and magnets work there, on-hit effects still don't): about one
   more M step.
5. **Homing and the stage dummies** (vanilla homing ignores immortal NPCs such as target dummies). Recommended: the
   stage dummy stops being immortal and refills its life every tick, so the exported weapon, the arena and the
   generated code all use vanilla's rule (`CanBeChasedBy`) and the dummy can be chased. Alternatives: keep it
   immortal and let only the arena's interpreter treat it as an enemy (the arena then differs from the export on
   real target dummies), or generate our own "is an enemy" rule that also chases real target dummies.
6. **Sticky.** Recommended: both, as two blocks: Stick (tiles, step 7) and Stick to enemy (step 8), each with "stays
   stuck N seconds" or until its lifetime ends. Alternative: tiles only in this batch (step 8 is the first one that
   needs multiplayer-synced state in the interpreter).
7. **Knockback override.** Recommended: no separate block: the Push Block (direction + speed, on hit or nearby)
   covers it, and the weapon's knockback stays a stat. Alternative: a real per-hit knockback change through a new
   "before hit" event (`ModifyHitNPC`), later.
8. **Heal.** Recommended: heal the owner only (Lifesteal: a fixed amount, or a share of the damage dealt). Alternative:
   also "heal the enemy hit" (rarely wanted) or other players (needs player targets: later).
9. **Area.** Recommended: not a block: Debuff and Push get "Affects: The enemy hit / Enemies nearby (radius)", and a
   Particles block shows the blast; a sprite drawn over the area waits for the visual-layer work (with multi-layer
   sprites). Alternative: an Area block now, drawing one sprite scaled to the radius.
10. **Effect block.** Recommended: after this batch, as a "Property Block" (size, opacity, damage, passes through
    tiles), designed together with Tween. Alternative: build it as step 9 with size and opacity only.
11. **Tween.** Recommended: its own plan after this batch (it changes how every block writes its settings into the
    generated code; the release notes list it as undecided). Alternative: a narrow first version now that can only
    animate the global gravity and drag.
12. **Generated helper methods.** Recommended: written into the exported file once (as `StepRigidBody` is today);
    they move to the shared runtime mod when decision 2 is built. Alternative: build the runtime dependency first.
13. **Icons.** Recommended: I add simple placeholder 16 x 16 icons (one distinct glyph and colour per block, drawn by
    a script) so the picker is usable now, and you replace them in the UI pass. Alternative: you draw the 11 icons
    first, or every new block shows the default icon until then.
14. **Particles.** Recommended: vanilla dust from a short curated list in this batch. Alternative / later: your own
    particle sprites (the export then also generates a `ModDust` class and its texture).
15. **Buff or debuff.** Recommended: debuffs on enemies only (a curated list of about 10). Alternative: also "give
    the owner a buff" (a second list and an Owner option on the same block).

## 10. Deferred during the build (to review with the user)

Filled in while steps 1 to 8 are built: anything uncertain, skipped or simplified, with the step it belongs to.

- Step 1: Gravity's Toggle option is labelled "Flip" in the menu (stored value stays `Toggle`), with one description
  line per option - check the wording.
- Step 1: the generated rigid-body path with the Gravity Block was not run headless (the harness gives the generated
  code no silhouette, so it falls back to Simple there); the previewer and the in-world interpreter agree on it, and the
  generated `StepRigidBody(applyLinear && gravityOn)` is the pre-existing, earlier-tested code - check a rigid-body
  projectile with Gravity Off in the arena and in an export.
- Step 2: "Where it started" starts its angle along the flight direction (the plan's `atan2(Center - centre)` is
  `atan2(0, 0)` there, always 0 = to the right), so it spirals out ahead of itself - check that it looks right.
- Step 2: the catch-up speed also caps the speed along the circle: when Radius x Turns per second x 2 pi / 60 is above
  it (radius 120 at 1 turn/s needs 12.6 px/tick, default cap 12) the projectile lags and circles inside the radius -
  decide whether that is fine, needs a hint in the menu, a higher default / max, or a rule that ignores the cap once on
  the circle.
- Step 2: the centre options are labelled "Owner" / "Where it started" as in the plan ("You" may read better), Option
  width 150 px - check in the config menu.
- Step 2: the Cursor centre hook is in place (`OrbitBlock.OrbitCenter` doc comment: append `Cursor`, add it to
  `CenterPoint`, `CenterExpression` and `StateSlots` (the aim slot, in that mode only) and a label) for step 4.
- Steps 1-2: checked headless (scratchpad `nb/wh`, a copy of the 2026-11-08 world harness plus a mode that compiles the
  generated projectile with tModLoader's Roslyn and runs it in `Projectile.Update` order): interpreter == compiled
  export bit for bit on every tick (no tiles), previewer equal to float rounding; the 9 older scenarios give the same
  previewer / world traces and byte-identical generated code as before. Orbit against real tiles and slopes (section 7)
  is still only an in-game check.
- Step 3: the dust sheet layout for the menu approximation was checked in the IL of `Dust.NewDust` (10 px cells,
  column = type, 3 variants, types >= 100 wrap 1000 px left / 30 px down, 8 x 8 frames); the generic motion (drag 0.98,
  gravity 0.1, shrink 0.015 per tick, max 600 particles) is invented - check the menu look against the arena.
- Step 3: `PunchCameraModifier`'s parameter names and `CameraModifierStack` were read from tModLoader.dll (not from
  memory): `(startPosition, direction, strength, vibrationCyclesPerSecond, frames, distanceFalloff = -1, uniqueIdentity)`;
  `Add` replaces a modifier with the same identity. The arena uses a constant identity, the export `FullName`, so a new
  shake from the projectile type replaces the running one instead of adding up - check that several projectiles hitting
  at once still feel right (alternative: no identity, they add up).
- Step 3: dust and shake are skipped on a dedicated server in the arena and wrapped in `if (!Main.dedServ)` in the
  export (the plan only asked it for the shake): whether vanilla dust is safe on a server unguarded is unverified, the
  guard costs nothing.
- Step 3: the menu shake is seen from the player (the menu has no camera) and also moves the player drawing; the
  previewer box itself and its UI stay still.
- Step 3: Particles' speed is random between 50% and 100% of the setting per particle (the plan said "angle and speed
  from Main.rand" without a range); "Aim" is hidden only at exactly 360 degrees; option widths (dropdown 160 px, aim
  125 px) and whether the 7 Particles options fit the 620 px config menu are unchecked - check in the menu.
- Step 3: `StageCamera` is a VERIFIED pattern that changed (its own camera-modifier stack applied after the framing):
  re-test the arena framing with and without shakes.
- Step 3: headless (scratchpad `nb/wh`, with `Main.dust` filled and a fake `Main.instance` for the camera): the effect
  blocks run on all three sides without exceptions and don't change the projectile's motion; every older scenario is
  byte-identical to step 2 (traces and generated code); the generated code compiles. The drawing (menu particles, menu
  and arena shake) is only an in-game check.
- Step 4: the "Needs an enemy: test it in the arena" hint is the Nearest enemy option's description line (shown under the
  "Homes on" / "Pulled towards" toggle while it is selected) instead of a `NeedsEnemies` member and a separate hint; the
  timeline lane shows no hint. Check that it is visible enough.
- Step 4: the Cursor target has two Synced slots, `HasAim` (bool) and `Aim` (Vector2), not one: a machine that hasn't
  received an aim yet has no target (Homing / Magnet leave the velocity alone; Orbit's Cursor centre falls back to the
  owner's centre). The generated code writes `Projectile.netUpdate = true;` after each of the two writes (harmless).
- Step 4: `InterpreterProjectile` has no SendExtraAI / ReceiveExtraAI yet (step 8 adds them), so in a multiplayer arena
  the cursor target isn't sent to the other machines; singleplayer and the export are fine.
- Step 4: `Main.MouseWorld` is `MouseScreen + screenPosition` (IL); whether it matches the drawn cursor in the arena
  (StageCamera framing, zoom drawn at 100%) is unverified - the export makes the same call. Menu: the cursor is
  `(Main.MouseScreen - spawn point) / zoom`, the previewer's own conversion.
- Step 4: the stage dummy is no longer `immortal` (Q5): life refilled every tick in `AI` and `CheckDead` returns false
  (docs + IL checked, not in-game). Re-test: it never dies (also from a hit above 1000 damage), shows damage numbers, no
  health bar; homing finds it. `stage-dummy-npc.md` (VERIFIED) is marked "changed, re-test".
- Step 4: Magnet's Nearest enemy searches within its Range without a line-of-sight test (no setting for it); Homing's
  "Not through walls" uses `Collision.CanHit` as ExampleMod does, only checked headless without tiles: check the pillar
  in the arena.
- Step 4: default timings are invented (Homing 0.2 s for 3 s, Magnet 0.3 s for 3 s), as are the option widths (150 / 130
  px); Magnet's first option is labelled "Owner" like Orbit's.
- Step 4: Homing and Magnet icons are script-drawn placeholders (a target with an arrow, a horseshoe magnet).
- Step 4: checked in tModLoader.dll (scratchpad `nb/refl`, `nb/ildump`): `NPC.CanBeChasedBy(object, bool)` (IL above),
  `Main.ActiveNPCs`, `Main.MouseWorld` (IL), `Main.myPlayer`, `Collision.CanHit(Vector2, int, int, Vector2, int, int)`,
  `Utils.AngleTo` / `AngleTowards` / `ToRotationVector2`, `ModNPC.CheckDead` (+ docs, NPC.cs.patch). Headless (scratchpad
  `nb/wh`, enemies written into `Main.npc`, cursor through `Main.mouseX/Y`): the six step 4 scenarios give bit-identical
  traces in the interpreter and the compiled generated code; the previewer matches for owner / cursor targets (no enemies
  in the menu); the 17 older scenarios give identical traces and byte-identical generated code.
- Step 5: the "does nothing outside On hit NPC" warning for "Affects: The enemy hit" and Lifesteal's "Part of the damage"
  is each option's description line (shown while it is selected), not a separate line that depends on the chosen event
  in the config menu; the block still offers every event. Check that it reads clearly.
- Step 5: Lifesteal's "Of the damage (%)" is an `IntParameter` (1..100) instead of a float with 0 decimals, so both
  sides use the same int arithmetic: `Math.Max(1, damageDone * percent / 100)`.
- Step 5: all 12 debuffs were checked in `BuffID` (tModLoader.dll), including the five the plan had from memory
  (CursedInferno, ShadowFlame, Daybreak, Midas, Oiled). Whether a damage-over-time debuff shows numbers on the stage dummy
  (now non-immortal, its life refilled every tick) is an in-game check.
- Step 5: `Player.Heal` (IL) adds the life, calls `HealEffect` (the green number, broadcast) and caps it; whether that
  alone keeps the life in sync for the other players (vanilla lifesteal sends its own messages) is unverified. The arena
  player is never hurt: no "hurt me" button was added (section 7), so test Lifesteal after taking damage in a normal
  world ("Test in world") or with a hurt player.
- Step 5: "Enemies nearby" includes the enemy just hit (in On hit NPC it gets the effect from the scope too) and skips
  friendly NPCs, critters (`lifeMax <= 5`) and `dontTakeDamage`; it runs on the owner's machine only.
- Step 5: Debuff and Lifesteal default to On hit NPC (their first event); on the timeline they start at 0.5 s.
- Step 5: Debuff and Lifesteal icons are script-drawn placeholders (a green drop with a flame, a red heart with a plus).
- Step 5: headless (scratchpad `nb/wh`, OnHitNPC called by hand with a default `NPC.HitInfo` on enemies written into
  `Main.npc`): Debuff on the enemy hit + Lifesteal 25% + Speed on two hits, and "Enemies nearby" on death (one in, one out,
  a critter) with "The enemy hit" / "Part of the damage" on the timeline: the interpreter and the compiled generated code
  leave the same buffs (type and ticks), the same life and netUpdate on every tick; older scenarios unchanged.
- Step 6: "Along its flight" uses `Projectile.velocity` in every hook, also in OnTileCollide (the velocity after the tile
  cut it, not `oldVelocity` as the plan said): the runner can't tell which hook it runs in, and both sides must agree.
  A zero direction (an enemy exactly on the projectile, a still projectile) falls back to up (`SafeNormalize`).
- Step 6: the Direction option is a dropdown (5 options, 200 px); a later Push overwrites an earlier one (a velocity is
  set, not added), on both sides.
- Step 6: pushable dummies teleport back to their spot after standing still for `ArenaLayout.DummyReturnTicks` (2 s)
  instead of walking back; on the floor they slow down by a friction of 0.9 per tick (aiStyle -1 has none) and stop
  below 0.1 px/tick (both invented, named constants in StageDummy). While pushable, a weapon's own knockback moves them
  too (full knockback). The checkbox is only in the arena's control strip (the menu previewer has no dummies).
- Step 6: the server owns NPCs, so a push from a multiplayer client is overwritten at the next NPC sync: singleplayer /
  host only (written in the block's doc and enemy-effects.md), not solved.
- Step 6: Push icon is a script-drawn placeholder (an orange burst with arrows).
- Step 6: headless: on-hit pushes (away with knockBackResist 0.5, then along the flight), a timeline push away from the
  owner and two "Enemies nearby" pushes on death (towards, then up without resistance) leave the same NPC velocities in
  the interpreter and the compiled generated code; older scenarios unchanged. The dummy's pushable mode (gravity, landing,
  return) is only an in-game check.
- Step 7: the hold's end is checked at the start of the stages (`MotionPipeline.UpdateHold`); a hold of N ticks started on
  impact tick T keeps the projectile still on T..T+N-1 and releases it on T+N (it then falls with gravity, or is killed
  there and On death runs). `HoldForever` is `int.MaxValue`.
- Step 7: impact actions run in link order, so a Bounce linked after the Stick on the same impact reflects the old velocity
  and the projectile flies on that tick before the hold freezes it (same on all sides). For "sticks once, then bounces"
  give the Stick a trigger limit of 1 and put it first; the Bounce still runs on that first impact unless it is limited
  too or placed behind a Branch (check what users expect; a "Stick wins" rule would be a new impact rule).
- Step 7: a held projectile keeps its last rigid-body spin value without stepping it (the angle is frozen), and resumes
  with it when released, on every side.
- Step 7: a tile mined away under a stuck projectile leaves it hanging until the hold ends (vanilla's stuck arrows fall);
  not handled.
- Step 7: Stick icon is a script-drawn placeholder (an arrow in the ground).
- Step 7: headless (impacts injected in the interpreter and the compiled generated code between AI and the move, the
  previewer with its box): Stick 0.5 s then falls (with a Bounce and a Speed claim), Stick 0.3 s then disappears (rigid
  body, Recall in the window, particles on death) and Stick forever (dies at the end of its lifetime) give bit-identical
  interpreter / generated traces; the previewer sticks in its box and dies at the lifetime; the 26 older scenarios give
  identical traces and byte-identical generated code (the hold code only appears with a Stick Block).
- Step 8: the enemy hold is its own shared owner (`MotionPipeline.EnemyHold`: Enemy, Offset, Duration Synced, UntilTick
  Local) instead of extra slots on the tile hold, so a Stick-only projectile gets no Synced fields (no SendExtraAI). The
  stuck time is sent as a length and each machine starts its own countdown on its first stuck tick (the owner: the tick
  after the hit; another machine: when it receives the packet, so it may release a few ticks later). A stuck projectile
  always disappears when released (time up or enemy gone): there is no "Then: falls" for enemies.
- Step 8: while stuck, the interpreter's follow goes through `MoveBy`, which sets `netUpdate` every tick (as Teleport does);
  the generated follow (`Projectile.position += ...`) doesn't, since every machine follows the enemy itself. Same motion,
  more packets from the arena's interpreter in multiplayer.
- Step 8: `Projectile.damage = 0` stopping NPC hits was checked in the IL of `Projectile.Damage` (the NPC part runs only
  while `damage > 0`); `penetrate = -1` / `tileCollide = false` follow ExampleJavelinProjectile; the hit that sticks
  still happens (OnHitNPC runs inside it). Unproven in-game (section 7).
- Step 8: `InterpreterProjectile.SendExtraAI` / `ReceiveExtraAI` read the graph from `WorkshopProject.Current` at send /
  receive time: if the user edits the graph while a projectile flies, the two sides can disagree (read underflow logged by
  tModLoader); fine for singleplayer, revisit with the synced project document.
- Step 8: the generated enemy hold indexes `Main.npc[enemy - 1]` without a range check (the index always comes from
  `target.whoAmI`); the runner's `TryGetEnemyCenter` checks the range.
- Step 8: Stick to enemy icon is a script-drawn placeholder (an arrow in a green blob).
- Step 8: headless (OnHitNPC by hand, the enemy moved by the harness): rides along with a moving enemy and dies after
  its time, dies when the enemy goes inactive, a second hit re-sticks; the interpreter and the compiled generated code
  give bit-identical traces, the same damage / penetrate / tileCollide after the hit and byte-identical SendExtraAI data
  (also with a Homing cursor's aim slots), which ReceiveExtraAI reads back exactly (round trip); older scenarios unchanged.
- Step 9: Spin follows SpeedBlock's events (InstantActionBlock's default: Timeline + On hit NPC), not On impact: "spin on
  every bounce" would need On impact added to `SupportedEvents` (one line; check whether wanted). No "Set" mode (only
  add); could become an option like Speed's modes.
- Step 9: in Simple physics the block does nothing on every side; the generated code then gets a comment instead of the
  statement (Simple exports have no `_spin` field). The previewer and the interpreter still add to their spin value,
  which nothing reads in Simple mode.
- Step 9: the spin is clamped to `RigidBodyPhysics.MaxSpin` (0.6) as soon as it is added, like Step clamps it; three
  +0.5 kicks on one tick give 0.6, not 1.5.
- Step 9: Spin from On hit NPC is not synced (owner only): other clients don't see that kick.
- Step 9: Spin icon is a script-drawn placeholder (a purple spiral).
- Step 9: headless: rigid body with +0.3, -0.4 and three +0.5 kicks (clamped) and a Gravity Off: previewer == interpreter
  (float rounding); the compiled generated code compiles and gets the same statements, but its rigid body can't be run
  headless (no silhouette in the harness, as for the older rigid-body scenarios); Simple physics: no change in motion.
- Step 10: braking is the discrete stopping speed `sqrt(f*f/4 + 2*f*d) - f/2` (the continuous `sqrt(2fd)` overshot by about
  half a tick of speed) plus "at most the distance"; headless it lands and rests exactly (follow speed 4: no overshoot).
  With a low follow speed and a fast sideways launch (0.5 against 6 px/tick) it overshoots once (about 13 px) and then
  settles: the acceleration cap can't cancel the sideways speed in time. Check the feel.
- Step 10: Circle around chases the point where it is now plus the point's move this tick (feed-forward), so it holds the
  radius exactly at normal settings (radius 80, 1 turn/s: on the circle within a pixel). It can't hold a circle that needs
  more than the Max speed (radius x turns per second x 2 pi / 60) or more turning than the Follow speed (speed^2 / radius):
  e.g. radius 150, 2 turns/s, follow 1.5 swings between 50 and 220 px. A hint in the menu could say so.
- Step 10: the circle's angle is Local: every machine starts it from its own projectile position and aim, then advances
  it by the same step; small differences are corrected by vanilla's position syncs (the owner's netUpdate on every cursor
  move). Not synced as a slot, since a late packet would set a per-tick counter back (state-slots.md).
- Step 10: the cursor is re-sent whenever it moves (aim sync distance 0, as vanilla) instead of after 16 px: more
  netUpdates while following. `LimitPointToPlayerReachableArea` (vanilla limits the target to the player's reach) is
  not applied.
- Step 10: "Only while holding" is off by default (it works without holding, also in the menu). While released ("Follows
  again") the window still replaces gravity and drag, so the projectile flies straight on with its end velocity until held
  again or the window ends.
- Step 10: "Restores its old speed" uses the velocity on the window's first tick; a projectile resting on the cursor (zero
  velocity) leaves in that first velocity's direction. The end moment only exists for timed blocks in a motion stage
  (Steering / Override), on the tick after the window, after that tick's default forces.
- Step 10: the use button: arena = `controlUseItem` of the owner (StagePlayer keeps it: auto-swing presses it every tick,
  manual keeps vanilla's click); whether it stays true while the mouse is held between two swings without auto-reuse is
  an in-game check. Menu = `Main.mouseLeft` over the previewer box (also true while dragging other UI over it).
- Step 10: not built (possible follow-ups): vanilla's "stays alive while held" (timeLeft kept at 60 or more) and "homes on
  an NPC after release".
- Step 10: Homing's Cursor target and its option are gone (Homing = nearest enemy); TargetKind's member names are
  unchanged. Follow Cursor icon is a script-drawn placeholder (a cursor arrow and a glowing missile).
- Step 10: headless: Follow (cursor jumps, two shots, window end restoring the old speed), instant with max 16 keeping its
  velocity, a slow follow, "Only while holding" with stops for good / follows again (Circle around), and two Circle
  around runs: interpreter == compiled export bit for bit, previewer equal to float rounding; the older scenarios give
  identical traces and byte-identical generated code (except the ones that used Homing's Cursor target, changed to Magnet).
