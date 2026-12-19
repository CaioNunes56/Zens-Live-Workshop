# Pattern: Behaviour runner (running the graph on one projectile from its hooks)

Status: VERIFIED
Tested in-game 2026-11-08 by the user: the previewer and the in-world interpreter both run through it and work. Multiplayer: still untested.
Changed 2026-11-13 (Plans/NewBlocks.md step 5): the host sets the hit context around `OnHitNPC` (re-test On hit NPC
actions in the arena). Step 7: `RunMotionPipeline` starts with the motion hold (`MotionPipeline.UpdateHold`: held =
no default forces, no steering, zero velocity after the overrides; motion-pipeline.md); re-test projectiles without a
Stick Block too (nothing changes for them: the hold is never scheduled).

Verified on: not yet tested in-game. Introduced 2026-11-08 ("step 0" of the in-world spike: the graph walk and the
motion pipeline moved out of `SimulatorProjectile`, a pure refactor). Compiles on tModLoader TML_2026_09. Headless
(scratchpad `harness`): in 9 previewer scenarios (gravity, timeline + chain + claim, Recall/Freeze overlap, Recall
catch, limited Bounce with despawn, Branch/Repeat/Delay on impact, spawn-time flow with every condition and two
projectiles, rigid body, flow-only impact) the per-tick trace (center, velocity, rotation, spin, active,
RotationFollowsMotion, every node `BehaviorActivity` lit) and `WeaponCompiler.GenerateProjectileCode()` are
byte-identical before and after. Two hosts: the previewer, and since spike steps 1 + 2 the in-world `InterpreterProjectile`
(in-world-interpreter.md, DRAFT: hook order verified from tModLoader's IL, 9 scenarios traced headless on a real
`Terraria.Projectile` against the previewer, not run in-game yet).

## Use when
- Hosting a behaviour on a projectile: the previewer's `SimulatorProjectile`, or the in-world interpreter
  (`InterpreterProjectile` + `RealProjectileFacade` over a real `Projectile`, in-world-interpreter.md).
- Changing *how the graph runs* (order of the walk, Delay/Repeat/Branch, trigger limits, impact votes, the motion
  stages): change `BehaviorRunner`, and its generated twin (`BehaviorCodeGenerator`, `MotionPipelineCodeGenerator`).

## Don't use when
- Writing what a block does: `ExecuteBehavior(IBehaviorProjectile)` (action-blocks.md, projectile-facade.md).
- Changing a motion *rule* (who claims, which stage, rotation rule): put it in `MotionPipeline` (motion-pipeline.md),
  which the runner and the generator both call.
- Box collision, drawing, sprites, spawn-relative position, fixed timestep: the host's own business
  (`SimulatorProjectile` / `PlayerPreviewer`, previewer-simulation.md).

## Code
```csharp
// Content/Behavior/BehaviorRunner.cs (namespace ZensLiveWorkshop.Content.Behavior). One runner per projectile,
// created with it; it holds the two walk flags (spawnFlowRan, the tick's velocity claim), the rest is in state slots.
public sealed class BehaviorRunner
{
    public BehaviorRunner(BehaviorGraph graph, IBehaviorProjectile projectile, IMotionBody body, IBehaviorRunListener listener = null);
    public void OnSpawn();        // ModProjectile.OnSpawn: reports the Spawn event (nothing else runs here)
    public void AI();             // ModProjectile.AI: reset tick flags, spawn-time flow (1st tick), due waits, timeline, motion stages
    public bool OnTileCollide();  // ModProjectile.OnTileCollide: TileImpact links + limits + votes; true = the projectile dies
    public void OnHitNPC();       // ModProjectile.OnHitNPC: HitNPC links (not previewed; the host sets World.HitEnemy / HitDamage first)
    public void OnKill();         // ModProjectile.OnKill: Death links; the host guarantees "once"
}

// Content/Behavior/Motion/IMotionBody.cs: the physics of stages 1 and 4 (NOT on the facade: blocks must never apply
// the default forces). The runner decides WHEN, the body decides HOW (Simple / rigid body, drag, gravity settings).
public interface IMotionBody
{
    void ApplyDefaultForces(bool gravityOn);   // stage 1, only on ticks MotionPipeline.DefaultForcesApply
    void ApplyRotation(bool defaultForcesRan); // stage 4, every AI tick (MotionPipeline.RotationFollowsVelocity is the rule)
}

// Content/Behavior/IBehaviorRunListener.cs: display only (previewer: BehaviorActivity.Listener lights the graph view).
public interface IBehaviorRunListener { void NodeRan(GraphNode node); }

// Host = the previewer (SimulatorProjectile), in Projectile.Update's order:
public SimulatorProjectile(Vector2 initialVelocity, float lifeTime)
{
    // ... velocity, lifetime, ApplySprite ...
    _runner = new BehaviorRunner(WorkshopValues.Behavior, this, this, BehaviorActivity.Listener);  // the HOST picks the graph
    _runner.OnSpawn();
}
public void AI()                        // one tick
{
    if (!Active) return;
    AdvanceAnimation();                 // host-only
    _runner.AI();                       // graph walk + motion stages; ElapsedTicks is still this tick
    if (<the move hits a tile>)         // previewer: per-axis clip against the box (HandleImpact)
    {
        ImpactOldVelocity = <velocity before the cut>;  // set BEFORE OnTileCollide; Velocity = the cut velocity
        if (_runner.OnTileCollide()) Kill();
    }
    _center += Velocity;                // move
    _elapsedTicks++;                    // timeLeft--: only now
    if (Active && _elapsedTicks >= LifetimeTicks) Kill();
}
public void Kill() { if (!Active) return; Active = false; _runner.OnKill(); }   // also IBehaviorProjectile.Kill (Recall catch)

// Host = a real projectile in a world (Content/Projectiles/InterpreterProjectile, in-world-interpreter.md). Call order
// verified in tModLoader.dll's Projectile.Update / HandleMovement / Kill (IL offsets in that pattern); not run in-game yet.
public override void SetDefaults() { /* ... */ _facade = new RealProjectileFacade(Projectile, definition, lifetimeTicks);
                                     _runner = new BehaviorRunner(definition.Behavior, _facade, _facade); }
public override void OnSpawn(IEntitySource source) => _runner.OnSpawn();      // NewProjectile, last; spawning machine only
public override void AI() { if (!_launched) { _launched = true; _facade.Launch(); } _facade.AdvanceAnimation(); _runner.AI(); }
public override bool OnTileCollide(Vector2 oldVelocity)                       // HandleMovement, after AI, before the move
{ _facade.ImpactOldVelocity = oldVelocity; return _runner.OnTileCollide(); }  // true -> Terraria: position += velocity; Kill()
public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone)   // Projectile.Damage, owner only
{
    _facade.BeginHit(target.whoAmI, damageDone);                // the hit context (enemy-effects.md)
    try { _runner.OnHitNPC(); } finally { _facade.EndHit(); }
    if (MotionPipeline.ChangesMotionOn(graph, GraphEventType.HitNPC)) Projectile.netUpdate = true;
}
public override void OnKill(int timeLeft) { _facade.MarkKilled(timeLeft); _runner.OnKill(); }       // Kill zeroed timeLeft first
// Per update: AI -> HandleMovement (tile collision, OnTileCollide, move) -> Damage (OnHitNPC) -> timeLeft-- -> Kill at 0.
```

## Why it works / undocumented details
- Automation (2026-11-14, automation-tracks.md): every hook (AI, OnTileCollide, OnHitNPC, OnKill) runs inside
  `AutomationClock.At(ElapsedTicks, LifetimeTicks)`, so every automated parameter a block, a condition or the
  IMotionBody reads gives its lane's value at this projectile's age. A host reading an automated setting outside the
  runner sets the clock itself (SimulatorProjectile / RealProjectileFacade `ApplyAutomatedStats`).
- **Depends only on Content/Behavior** (+ ActionBlocks, State, Parameters): the graph it was given, the projectile
  through `IBehaviorProjectile` (state via `GetState`/`SetState`, `ElapsedTicks`, `RotationFollowsMotion`,
  `ImpactOldVelocity`), the physics through `IMotionBody`. It reads no `WorkshopValues`: the host passes the graph
  (ARCHITECTURE_REVIEW decision 5: the interpreter will read the project through one object, so don't add statics
  here). The graph object is edited in place (never replaced: `WorkshopValues.Behavior` is only `Clear()`ed), so
  projectiles in flight follow edits, as before.
- **Order per tick is the generated `AI()` order** (behavior-graph.md, motion-pipeline.md): `_velocityClaimed = false;
  RotationFollowsMotion = true;` -> spawn-time flow nodes (first tick only, `spawnFlowRan`) -> due delays/repeats in
  `BehaviorGraph.LinksInRunOrder()` -> timeline pass (`MotionPipeline.TimelinePassActions`) -> stage 1
  (`IMotionBody.ApplyDefaultForces` with this projectile's `GravityOnSlot`, unless `DefaultForcesApply` is false) ->
  stage 2 (Steering timed actions, not on a claimed tick) -> stage 3 (Override timed actions) -> stage 4
  (`IMotionBody.ApplyRotation(defaultForcesRan)`). Every action run goes through `RunAction` (claim bookkeeping).
- **Ticks:** the host's `ElapsedTicks` must be the same during `AI()` and `OnTileCollide()` of one tick and go up
  only after both (`Projectile.Update`: AI, HandleMovement = collision + OnTileCollide + move, Damage = OnHitNPC, then
  `timeLeft--`; verified in IL). In OnKill a timeLeft-based host must use OnKill's `timeLeft` parameter: `Projectile.Kill`
  zeroes `timeLeft` before calling it (`RealProjectileFacade.MarkKilled`). Waits store fire ticks from it
  (`TickRule`).
- **Impact:** the host decides *whether* there was a collision and sets `ImpactOldVelocity`; the runner reports the
  TileImpact event, runs its links (limited links through `TriggerLimit.TryTrigger` on the link's state slot) and
  returns `kill || !impactBlockRan`, the generated `OnTileCollide` return value (true = Terraria kills it).
- **Death:** `OnKill()` doesn't guard "once": the host does (`SimulatorProjectile.Kill` checks `Active`; in-world,
  `Projectile.Kill` only calls `OnKill` once). A block can kill mid-tick (Recall catch); the rest of the tick still runs.
- **Claims only in AI():** `_velocityClaimed` is reset at the start of `AI()` and read once, when the stages start,
  so a Speed reached from `OnTileCollide` / `OnKill` changes nothing (generated: `velocitySet` is an AI() local).
- **Highlighting** goes through the optional `IBehaviorRunListener` (null nodes are filtered); it never changes what
  runs. Previewer-only concerns stay out of the facade.
- **Previewer-only extras stay in the host:** `MoveBy`/`SwitchSprite` clamping into the box, the box clip itself,
  animation, sprite/hitbox, `CurrentAdjustedRotation` (Simple-mode rotation computed at draw time: the previewer's
  `ApplyRotation` only turns a rigid body; the in-world host sets `Projectile.rotation` there like the generated code).

## Common mistakes (compile but fail in-game)
- Changing the walk in `BehaviorRunner` without its generated twin (`BehaviorCodeGenerator.EmitNode` / `AppendAIFlow` /
  `GenerateOnTileCollide`, `MotionPipelineCodeGenerator`): the exported mod behaves differently from the preview.
- Sharing one runner between projectiles: `spawnFlowRan` and the claim are per projectile (like the `StateStore`).
- Calling `OnTileCollide()` before setting `ImpactOldVelocity`, or after the move / after `ElapsedTicks++`: Bounce
  reads a stale velocity, delays started on impact fire a tick late.
- Calling `OnKill()` twice (no `Active` guard in the host): Death actions run twice.
- Reading `WorkshopValues` (graph, physics) inside the runner: blocks the project-document refactor and the
  multi-projectile future. Pass it in from the host.
- Putting `ApplyDefaultForces` on `IBehaviorProjectile`: blocks could then add their own gravity (motion-pipeline.md).

## Real examples in this repo
- Content/Behavior/BehaviorRunner.cs (OnSpawn, AI, OnTileCollide, OnHitNPC, OnKill; RunNode, RunAction, RunDueWaits,
  StartRepeat/RunRepeatIfDue, RunTimeline, RunMotionPipeline/RunMotionStage)
- Content/Behavior/IBehaviorRunListener.cs, Content/Behavior/Motion/IMotionBody.cs,
  Content/Behavior/Motion/MotionPipeline.cs (RotationFollowsVelocity and the stage rules)
- Content/Previewer/SimulatorProjectile.cs (the host: constructor, AI, HandleImpact, Kill, IMotionBody implementation)
- Content/Previewer/BehaviorActivity.cs (Listener)
- Content/Projectiles/InterpreterProjectile.cs, RealProjectileFacade.cs (the in-world host, no listener)
- Content/CodeGeneration/BehaviorCodeGenerator.cs, MotionPipelineCodeGenerator.cs (the generated twin)
