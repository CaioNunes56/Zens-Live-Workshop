# Pattern: The per-tick motion pipeline (motion stages)

Status: DRAFT
Verified on: not yet tested in-game. Introduced in Phase 1 step 9 (2026-10-24, ARCHITECTURE_REVIEW 4.4), compiles on
tModLoader TML_2026_08. Headless (scratchpad `motioncheck`): in 15 scenarios (gravity + steering, override + gravity,
Freeze, Recall, Bounce on impact, rigid body, fractional-time instant block, Delay/Repeat in the same tick, Gravity
switch, zero velocity) the previewer and the generated code, compiled with tModLoader's Roslyn 4.12
(`LanguageVersion.Preview`) and run in `Projectile.Update` order, give the same position, velocity, rotation and spin
on every tick (float `==`). 2026-11-08: the previewer's stages moved from `SimulatorProjectile` into the shared
`BehaviorRunner` (behavior-runner.md), byte-identical traces and generated code (scratchpad `harness`).
2026-11-12 (Plans/NewBlocks.md steps 1-2, scratchpad `nb/wh`): GravityBlock (Off/On/Toggle on the timeline, Toggle with
a Speed claim) and OrbitBlock (Owner, Where it started, with Freeze and Speed in its window, two projectiles): the
in-world interpreter (`InterpreterProjectile` on a real `Projectile`) and the generated code compiled with tModLoader's
Roslyn and run in `Projectile.Update` order give bit-identical positions, velocities and rotations on every tick (no
tiles); the previewer matches them to float rounding of the position (~1e-5 px, as for every older scenario).

## Use when
- A block changes the projectile's velocity (Homing, Orbit, Magnet, a new Speed-like block): declare its stage.
- A block changes the default forces (GravityBlock): stage `DefaultForces` + `MotionPipeline.GravityOnSlot`.
- Changing gravity, drag, the rigid-body step or the rotation rule: both sides run the same stages.
- Holding the projectile still from an event for a while (Stick): the motion hold (`MotionPipeline.Hold`).

## Don't use when
- Moving the position without touching the velocity (Teleport): stage `None` (the default).
- When something runs (timeline ticks, delays, repeats): that is the graph walk and the tick rule (behavior-graph.md).
- What happens on a tile hit: impact blocks (action-blocks-impact.md); they are the `Collision` stage.

## Code
```csharp
// A movement block declares where its velocity change goes (ActionBlock.MotionStage, Content/Behavior/Motion).
internal class <NAME>Block : TimedActionBlock
{
    public override MotionStage MotionStage => MotionStage.Steering;   // <None | DefaultForces | Steering | Override>
    // Only when it must fly on its own (no gravity/drag on the ticks it runs). Default: true for Override blocks.
    public override bool ReplacesDefaultForces => true;                // Recall

    public override void ExecuteBehavior(IBehaviorProjectile projectile) =>
        projectile.Velocity = Vector2.Lerp(projectile.Velocity, <TARGET_VELOCITY>, <AMOUNT>);
    public override string ToString() => TimelineWindowGuard + "\t\t\t{\n" + <SAME STATEMENT> + "\t\t\t}\n";
}

// A Gravity switch is one instant class: stage DefaultForces, writes the pipeline's shared slot (GravityBlock: Off /
// On / Toggle, where Toggle reads the slot first; Timeline + On impact, not On hit NPC because the slot is Local).
public override MotionStage MotionStage => MotionStage.DefaultForces;
public override void ExecuteBehavior(IBehaviorProjectile projectile) =>
    projectile.SetState(MotionPipeline.DefaultForces, MotionPipeline.GravityOnSlot, <ON>);
protected override string ActionStatements() =>
    StateAssignment(MotionPipeline.DefaultForces, MotionPipeline.GravityOnSlot, <ON> ? "true" : "false");
```

One AI tick, identical in `BehaviorRunner.AI` (what the previewer runs; behavior-runner.md) and the generated `AI()`
(`MotionPipelineCodeGenerator`):
```
graph walk   spawn-time flow (1st tick), due delays/repeats, timeline pass (instant actions + timed actions
             outside the stages); instant actions run where they are reached; an instant Override (Speed) run in
             AI claims the tick (runner _velocityClaimed / generated `bool velocitySet`)
1. default   if not claimed and no timed ReplacesDefaultForces action runs this tick (`applyDefaultForces`):
   forces    IMotionBody.ApplyDefaultForces(gravityOn): Simple: v.X *= AirDrag; v.Y += Gravity (if GravityOn) |
             rigid body: Step(applyLinear: true)
2. steering  timed Steering actions running this tick, timeline order (skipped on a claimed tick)
3. overrides timed Override actions running this tick, timeline order, except `HasFinalWord` blocks (Freeze) after
             the others (MotionPipeline.StageActions, a stable sort): Freeze is the last word even before a later Orbit
4. rotation  IMotionBody.ApplyRotation(defaultForcesRan): Simple: face the velocity while it moves; rigid body: if
             no default forces ran, Step(applyLinear: false) while it moves (the body still turns in the airflow)
then         Terraria: tile collision + OnTileCollide (Collision stage: Bounce), position += velocity, timeLeft--
```

| Block | Stage | Replaces default forces | Notes |
|---|---|---|---|
| Speed (instant) | Override | yes: claims its tick wherever AI reaches it (timeline, chain, delay, repeat) | no gravity, drag or steering after it that tick; a timed override still wins |
| Freeze (timed) | Override | yes | always after the steering, whatever the timeline order; clears `RotationFollowsMotion` |
| Recall (timed) | Steering | yes (overridden) | its turn sharpness and speed are the whole motion while it runs |
| Teleport, Sound, Transform (instant) | None | no | gravity and drag apply on their tick |
| Bounce (impact) | Collision (sealed for `ImpactActionBlock`) | no | runs in OnTileCollide, after the move's collision |
| Orbit (timed) | Override | yes (default for overrides) | sets the velocity to the step onto its circle; a Freeze overlapping it wins, earlier or later on the timeline (`HasFinalWord`) |
| Homing (timed) | Steering | the "Flies on its own" setting (`ReplacesDefaultForces => IgnoreGravity`, asked on every use) | turns the velocity towards the target and keeps the speed; with gravity it still sinks (targets.md) |
| Magnet (timed) | Steering | no | adds `direction * strength` towards (or away from) the target within its range; several Magnets and gravity add up |
| Stick (impact) | Collision | - | starts the motion hold: zero velocity on impact, then held (no stages 1-2, zero velocity after stage 3) until its end tick |
| Stick to enemy (instant, On hit NPC) | None | - | starts the enemy hold: rides along with the enemy, then dies |
| Spin (instant) | None | no | adds to the rigid body's spin (`IBehaviorProjectile.Spin`, clamped to MaxSpin); the rigid-body step (stage 1 or 4) then turns the sprite with it; nothing in Simple physics |
| Follow Cursor (timed) | Override | yes (default for overrides) | steers to the cursor (or a point circling it) with an acceleration cap and braking; "When it ends" on the window's end moment (below) |
| Gravity (instant) | DefaultForces | no | runs before stage 1, so it applies that tick; from On impact it applies from the next tick (stage 1 already ran) |

Motion hold (2026-11-13, Plans/NewBlocks.md M5, not tested in-game): one more piece of shared pipeline state, like
`GravityOnSlot`. A block that starts it (`StartsMotionHold => true`; StickBlock from OnTileCollide) writes
`MotionPipeline.HoldUntilTickSlot` (`TickRule.FireTick(elapsed, ticks)`, or `MotionPipeline.HoldForever`) and
`HoldKillsSlot` (owner `MotionPipeline.Hold`, both Local). At the start of the stages `MotionPipeline.UpdateHold`
(generated: the `held` block) decides: not scheduled = not held; `elapsedTicks < until` = held; else the hold ends
(slot back to `TickRule.NotScheduled`, `Kill()` when Kills) and the tick runs normally. A held tick:
```
applyDefaultForces = ... && !held            stage 1 skipped
steering only if !velocityClaimed && !held   stage 2 skipped
overrides run, then: if (held) velocity = Vector2.Zero   (runner also RotationFollowsMotion = false)
```
Zero velocity = no move, no tile collision (so no new impact), and the rotation keeps its angle (Simple: the generated
`velocity != Vector2.Zero` rule; rigid body: no airflow step). The fields (`motionHold0UntilTick`, `motionHold0Kills`)
and the checks are only generated when `MotionPipeline.UsesHold(graph)`, so other projectiles generate byte-identical code.

Enemy hold (2026-11-13, step 8, not tested in-game): owner `MotionPipeline.EnemyHold` (slots above in state-slots.md),
started from On hit NPC by a block with `StartsEnemyHold => true` (StickToEnemyBlock). `MotionPipeline.UpdateEnemyHold`
(generated: the `heldOnEnemy` block) runs right after `UpdateHold`: stuck in no enemy = not held; on this machine's
first stuck tick its release tick = elapsed + duration; held while `elapsed < release` and the enemy is active
(`World.TryGetEnemyCenter` / `Main.npc[i].active`); otherwise the enemy slot goes back to 0 and the projectile is
killed. A tick held on an enemy is a held tick (no stages 1-2, zero velocity) and, after the overrides,
`MotionPipeline.FollowEnemy` moves it onto `enemyCenter + offset` (`MoveBy(c + offset - Center)`; generated
`Projectile.position += c + offset - Projectile.Center`, the same float order). Generated only when `UsesEnemyHold`.

Window end moment (2026-11-13, step 10, Follow Cursor; not tested in-game): a timed block in a motion stage that
overrides `HasWindowEnd => true` gets one more call on `WindowEndTick` = `EndTick + 1`, the tick after its window:
`OnWindowEnd(projectile)` in the runner's stage loop (in timeline order, where the block would have run), and
`WindowEndGuard` + `WindowEndStatements()` written right after the block's window code in the generated stage. The
default forces of that tick already ran (stage 1: the window is over), so an end that sets the velocity has the last
word that tick. Since the timeline repeat (timeline-repeat.md) it runs after EVERY cycle's window (`IsWindowEndTick`,
`EndCondition`) and also for timed blocks in the timeline pass (`BehaviorCodeGenerator.TimelineActionCode` writes it
after the block's window code; the runner's `RunCycleEnd`), together with the per-cycle state reset.

## Why it works / undocumented details
- **One set of rules:** `MotionPipeline` (static, `Content/Behavior/Motion/MotionPipeline.cs`) answers every question
  both sides ask: `TimelinePassActions`, `StageActions(graph, stage)`, `DefaultForcesReplacers`, `DefaultForcesApply`,
  `ClaimsVelocity`, `HasVelocityClaims`, `ChangesDefaultForces`. The previewer calls them every tick; the generator
  writes their result as code. A block's stage applies on exactly the ticks it runs (`RunsOnTimelineTick`,
  `TimelineWindowCondition`, TickRule in behavior-graph.md): there is no separate "owns the motion" window.
- **`ReplacesDefaultForces` may read a setting** (Homing's "Flies on its own"): `MotionPipeline.DefaultForcesReplacers`
  asks the block on every tick and the generator asks once per export, so both follow the current value.
- **Instant vs timed:** an instant action runs in the graph walk (where it is reached), before stage 1. An instant
  Steering action is therefore an impulse the default forces still act on; an instant Override claims the tick. Timed
  Steering / Override actions only sit straight on the timeline (`BehaviorGraph.CanConnect`), so the generator can
  move their whole `ToString()` (window guard included) into the stage.
- **Claims only exist in AI():** the generated `velocitySet` is a local of AI() (`HookContext.AI` in
  `BehaviorCodeGenerator`); the runner (`BehaviorRunner`) resets `_velocityClaimed` at the start of every tick and reads it once, when
  the pipeline starts, so a Speed run from OnTileCollide / OnKill changes nothing either side.
- **Gravity on/off:** `MotionPipeline.GravityOnSlot` (owner `MotionPipeline.DefaultForces`, initial true, Local:
  written from AI or OnTileCollide, which run on every machine; a switch run from OnHitNPC, owner only, would need it
  Synced, state-slots.md). The generated field (`defaultForces0GravityOn`) and its tests exist only when a connected
  block is in the DefaultForces stage, so projectiles without one generate the same forces code as before. The rigid
  body gets `gravity 0` (previewer) / `applyLinear && gravityOn` (generated StepRigidBody).
- **Rotation (RotationFollowsMotion):** reset to true every tick; Freeze clears it. The rotation follows the motion
  while `RotationFollowsMotion && velocity != 0` (`MotionPipeline.RotationFollowsVelocity`). The generated code
  tests `velocity != Vector2.Zero` alone, the same rule because Freeze is an override: the last word, so a frozen
  projectile always ends its stages at zero velocity. Simple mode computes the angle at draw time from the velocity
  after the collision (previewer) or at the end of AI() (generated): they differ only on impact ticks (pre-existing).
- **Mirroring (ARCHITECTURE_REVIEW 4.4) hook point, not built:** one direction multiplier applied in
  `MotionPipeline` to what stages 2-3 compute (and to the generated stage code), not in every block.
- **Multiplayer:** every stage reads only per-projectile state that every machine computes the same way in AI(), so
  nothing new needs syncing.

## Common mistakes (compile but fail in-game)
- An override that must win placed in plain timeline order: a later override on the same tick moved a frozen
  projectile again, and the runner (RotationFollowsMotion cleared) and the generated code (`velocity != 0`) then
  disagreed on the rotation (fixed 2026-11-13: `ActionBlock.HasFinalWord`, Freeze runs after the other overrides on
  both sides through `StageActions`; headless repro: Freeze 0.3-0.9 s then Orbit 0.5-1.5 s, rotation now equal).
- A velocity-changing block left at `MotionStage.None`: gravity and drag run after it on its tick, and Freeze no longer
  has the last word over it.
- Writing a steering/override block's generated code with its own gravity handling, or reading gravity from
  `WorkshopValues` in a block: the default forces belong to stage 1 only.
- Testing `velocitySet` outside AI() (OnTileCollide, OnHitNPC, OnKill): the local doesn't exist there (compile error
  in the user's mod), and it would mean nothing in the previewer.
- Changing a stage rule in `BehaviorRunner` or `SimulatorProjectile` only: put the rule in `MotionPipeline` and let
  both sides call it. The runner decides when a stage runs; the host's `IMotionBody` only applies the physics.

## Real examples in this repo
- Content/Behavior/Motion/MotionPipeline.cs, MotionStage.cs
- Content/Behavior/BehaviorRunner.cs (AI, RunAction, RunMotionPipeline, RunMotionStage), Content/Behavior/Motion/IMotionBody.cs
- Content/Previewer/SimulatorProjectile.cs (IMotionBody.ApplyDefaultForces / ApplyRotation, StepRigidBody, CurrentAdjustedRotation)
- Content/CodeGeneration/MotionPipelineCodeGenerator.cs (AppendTickStart, AppendTimelinePass, AppendStages),
  ProjectileMotionCodeGenerator.cs (AppendDefaultForces, AppendRotation), BehaviorCodeGenerator.cs (VelocityClaim,
  GravityOnField), WeaponCompiler.cs (GenerateProjectileCode: AI order)
- Content/ActionBlocks/ActionBlock.cs (MotionStage, ReplacesDefaultForces, StateField/StateAssignment(owner, slot));
  Blocks/SpeedBlock.cs, FreezeBlock.cs, RecallBlock.cs, TeleportBlock.cs, GravityBlock.cs (DefaultForces), OrbitBlock.cs
  (timed Override with state slots), StickBlock.cs (starts the motion hold), HomingBlock.cs (Steering, `ReplacesDefaultForces` read from a setting), MagnetBlock.cs
