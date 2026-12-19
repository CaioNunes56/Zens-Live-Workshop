# Pattern: Action block that runs on impact (ModProjectile.OnTileCollide)

Status: DRAFT
Verified on: not yet tested in-game (hook signature checked in tModLoader source; compiles on tModLoader TML_2026_08, 2026-10-22)
Text re-checked against the current code on 2026-10-23 (Phase 0: shootSpeed, culture-safe numbers, single registration;
Phase 1 step 5: Y-down simulation, `IBehaviorProjectile`; step 6: settings as parameters).

## Use when
A block should react to the projectile hitting a tile (bounce, stop, explode, stick) instead of running at a time.
Derive from `ImpactActionBlock`. General block rules are in [action-blocks.md](action-blocks.md).

## Don't use when
- Reacting to hitting an NPC (`OnHitNPC`) or to the projectile dying (`OnKill`): those are the HitNPC / Death
  events of the behaviour graph, run by instant blocks (see behavior-graph.md), not impact blocks.

## Code
```csharp
internal class <NAME>Block : ImpactActionBlock
{
    public override string InfoTag => "<description>";
    public override string BlockName => "<NAME> Block";

    // Vote for OnTileCollide's return value: true = dies on impact (vanilla default), false = survives.
    public override bool KillsProjectile => false;

    // Previewer (IBehaviorProjectile, Y down like Terraria). Velocity = velocity AFTER the collision cut it
    // (Projectile.velocity), ImpactOldVelocity = velocity BEFORE (OnTileCollide's oldVelocity).
    public override void ExecuteBehavior(IBehaviorProjectile projectile)
    {
        Vector2 oldVelocity = projectile.ImpactOldVelocity;
        Vector2 velocity = projectile.Velocity;
        if (Math.Abs(velocity.Y - oldVelocity.Y) > float.Epsilon)
            velocity.Y = -oldVelocity.Y;                   // <BEHAVIOUR>
        projectile.Velocity = velocity;
    }

    // Settings: declared parameters as in action-blocks.md (none here: the menu shows "No options").

    // Statements for the body of OnTileCollide. NO time guard and NO return: the generator adds the return.
    // Reached through ActionBlock.GenerateStatements(GraphEventType.TileImpact), whose default is this ToString().
    // Numbers through GeneratedCodeFormat.Float (see action-blocks.md).
    public override string ToString()
    {
        string velocity = WeaponCompiler.ProjectileVelocityVariable;                       // "Projectile.velocity"
        string oldVelocity = GeneratedCodeConstants.OnTileCollideOldVelocityParameter;     // "oldVelocity"
        return $"\t\t\tif (Math.Abs({velocity}.Y - {oldVelocity}.Y) > float.Epsilon)\n\t\t\t{{\n"
             + $"\t\t\t\t{velocity}.Y = -{oldVelocity}.Y;\n\t\t\t}}\n";
    }
}
```

Generated output (`BehaviorCodeGenerator.GenerateOnTileCollide`, called from `WeaponCompiler.GenerateProjectileCode`;
only when at least one node is linked from the TileImpact event). Example: Bounce Block with max 3 triggers and
despawn on. A counter field is emitted per *limited* link (index = position among the TileImpact event's action
links, `BehaviorGraph.ActionLinks`), declared right after `LifeTime`:
```csharp
		private int tileImpactLink0Triggers;

		public override bool OnTileCollide(Vector2 oldVelocity)
		{
			bool impactBlockRan = false;
			bool killProjectile = false;

			// Bounce Block: first 3 impacts, then the projectile despawns
			if (tileImpactLink0Triggers < 3)
			{
				impactBlockRan = true;
				<block.GenerateStatements(TileImpact) (= its ToString()), indented one extra tab>
				tileImpactLink0Triggers++;
				if (tileImpactLink0Triggers >= 3)
				{
					killProjectile = true;
				}
				<what is chained after the block, indented one extra tab>
			}

			return killProjectile || !impactBlockRan;
		}
```
An unlimited block is emitted without the `if` (just `impactBlockRan = true;` + its code), and a block with
`KillsProjectile` adds `killProjectile = true;`.

### Trigger limits (on the event -> action link, see behavior-graph.md)
- `TriggerLimit` on the `GraphLink` from the TileImpact event: `MaxTriggers` (0 = `TriggerLimit.Unlimited`, the
  default; 0..`TriggerLimit.MaxLimit` = 20) and `DespawnAfterMaxTriggers`, declared as parameters
  (`TriggerLimit.MaxTriggersParameter`, `DespawnParameter`; parameters.md). ActionBlockConfigMenu.BuildTriggerLimitRow
  puts their standard controls side by side (`ParameterControls.Create`) and edits a clone passed in
  `BlockConfigRequest.LimitDraft`.
- Counts are **per projectile, per link**: a state slot owned by the link (`TriggerLimit.TriggerCountSlot`, declared
  by `GraphLink.StateSlots`), kept in the projectile's `StateStore` in the previewer and as a generated instance field
  (`tileImpactLink<n>Triggers`). Local in multiplayer: OnTileCollide runs on every machine (state-slots.md).
- Rule (`TriggerLimit.TryTrigger`, mirrored by the generated code), per impact:
  - Limit used up: the action does nothing and has no vote.
  - Otherwise: the action runs, the count goes up, and it votes kill if `KillsProjectile`, or if this was the last
    trigger and despawn is on. So the Nth impact still bounces, then the projectile dies.
  - The projectile dies if any action that ran voted kill, **or if no action ran** (all used up): tModLoader's
    default. So "max 3, despawn off" bounces 3 times and breaks on the 4th hit; "despawn on" breaks on the 3rd.
- Per-projectile fields (verified in source): `ModType<TEntity, TModType>.NewInstance` in
  `TmodRepo/tModLoader/patches/tModLoader/Terraria/ModLoader/ModType.cs` creates a new instance with the default
  constructor, and `ProjectileLoader.SetDefaults` calls it for every projectile. UNVERIFIED: multiplayer sync.

## Why it works / undocumented details
- **Signature (checked in source):** `public virtual bool OnTileCollide(Vector2 oldVelocity)` returning `true` by
  default, in `TmodRepo/tModLoader/patches/tModLoader/Terraria/ModLoader/ModProjectile.cs` (line ~178), with the
  doc in `tModLoader.xml` (`M:Terraria.ModLoader.ModProjectile.OnTileCollide(Microsoft.Xna.Framework.Vector2)`):
  "oldVelocity is the velocity before tile collision ... Projectile.velocity [is the velocity] that takes tile
  collision into account. Return true to allow the vanilla tile collision code to take place (which normally
  kills the projectile)". Overridden the same way in ExampleMod `ExampleBullet.cs` (bounce, returns false).
- **Call site:** `Projectile.cs.patch` inserts `if (!ProjectileLoader.OnTileCollide(this, lastVelocity)) { } else`
  before vanilla's per-type collision handling, inside the tile-collision branch of the projectile's movement
  code. UNVERIFIED: the enclosing vanilla condition (that it only runs when `Collision.TileCollision` changed the
  velocity) is unpatched vanilla code not present in the local checkout. It is inferred from the doc text and
  from the vanilla bounce code right after it (`if (velocity.X != lastVelocity.X)`).
- It only fires when `Projectile.tileCollide` is true (the default; the generated SetDefaults doesn't change it).
- **Previewer collision:** the four edges of the previewer box (`PlayerPreviewer.GetDimensions()`, the same
  rectangle that used to cull projectiles) are the solid tiles. The player's feet line is NOT a floor any more.
  - Every frame `PlayerPreviewer` reads the box, converts it to simulation units (`ToSimulationBounds`, the inverse
    of `ToScreenPosition`: offset from the spawn point, divided by zoom; top-left = min, bottom-right = max, Y down
    like the screen) and hands it to every projectile with `SimulatorProjectile.SetCollisionBounds`. Projectiles in flight follow moves, resizes and zoom.
  - `SimulatorProjectile.HandleImpact` runs after the runner's AI tick (the motion pipeline's stages, motion-pipeline.md;
    impact blocks are its `Collision` stage) and before the move. Like
    `Collision.TileCollision` it works per axis (`ClipToWalls`): a component that would carry the hitbox
    (`ProjectileHitbox`: the user's W x H or the automatic square with the drawn frame's smaller side, centred on the
    center of mass, also the generated `Projectile.width/height`; projectile-hitbox.md) through an edge is cut so
    the hitbox stops on it. X is cut for the side walls, Y for the floor/ceiling, both in a corner. If the velocity
    changed, it sets `ImpactOldVelocity` and calls `BehaviorRunner.OnTileCollide()` (behavior-runner.md), which runs the
    TileImpact links (limits, votes) and returns true to kill. With no impact blocks the projectile dies, the same as
    the default `OnTileCollide`.
  - The cut never reverses direction, so a projectile left outside after the box shrank is stopped, not thrown
    back. The old out-of-box cull stays as a safety net for that case.
  - Resting on an edge (low speed, 0% energy) re-triggers the impact about every tick as gravity pushes it into
    the floor. Vanilla does the same for a projectile resting on tiles: harmless, and the projectile just sits there.
- **Options on an impact block** work like any block option (see action-blocks.md): a declared parameter behind a
  property, read by both `ExecuteBehavior` and `ToString`. Example: BounceBlock's
  `EnergyConservedPercent` (0..200, default 100) is a SPEED multiplier (value / 100) on the whole velocity after
  the reflection (not kinetic energy, which would make 200% about 1.41x speed). Generated as
  `Projectile.velocity *= 0.5f;` after the reflection, and left out at 100% (a no-op in both).
- Multiple impact blocks: all run in link order (except used-up ones), then the projectile dies if any that ran
  voted to kill, or none ran. Previewer and generated code use the same rule.

## Common mistakes (compile but fail in-game)
- Emitting a `return` from a block's `ToString()`: later blocks become unreachable (CS0162 warning in the user's mod).
- Using `Math.Abs` in generated code without `using System;`: the generated header includes it now; keep it.
- Returning true and also calling `Projectile.Kill()`: double kill logic. Pick one (the return value).
- Trusting the previewer's geometry: it is one axis-aligned box, while the real world has slopes, half blocks,
  platforms and gaps. The block logic is the same, but the bounce paths will differ.
- Bounces faster than the box is wide (energy above 100% for a while) can overshoot the opposite edge in one tick.
  The projectile is then culled. In-game, very fast projectiles can tunnel through thin tiles (see `extraUpdates`).

## Holding still after an impact (StickBlock, 2026-11-13, not tested in-game)
An impact block that keeps the projectile alive and still sets `Velocity = Vector2.Zero` and starts the motion pipeline's
hold (`StartsMotionHold => true`; `MotionPipeline.HoldUntilTickSlot` / `HoldKillsSlot` through
`projectile.SetState(MotionPipeline.Hold, ...)` and `StateAssignment(MotionPipeline.Hold, ...)`); the pipeline does the
holding on the next ticks (motion-pipeline.md). Its vote is `KillsProjectile => false`. Impact actions run in link order:
a Bounce linked after it on the same impact still reflects the old velocity (the last word), on both sides.

## Real examples in this repo
- Content/ActionBlocks/Blocks/StickBlock.cs (keeps it alive, starts the motion hold)
- Content/ActionBlocks/ActionBlock.cs (ImpactActionBlock, BlockUseType.Impact, SupportedEvents)
- Content/Behavior/TriggerLimit.cs, GraphLink.cs, BehaviorGraph.cs
- Content/ActionBlocks/Blocks/BounceBlock.cs
- Content/Previewer/SimulatorProjectile.cs (HandleImpact, ClipToWalls, SetCollisionBounds, ImpactOldVelocity)
- Content/Behavior/BehaviorRunner.cs (OnTileCollide: links, trigger limits, ImpactVotes, the kill rule)
- Content/Previewer/PlayerPreviewer.cs (DrawProjectile, ToSimulationBounds)
- Content/CodeGeneration/BehaviorCodeGenerator.cs (GenerateOnTileCollide), WeaponCompiler.cs (calls it),
  GeneratedCodeConstants.cs
- Content/UI/EventStrips/EventActionStrip.cs + PlacedBlockButton.cs (the "On impact" / "On hit NPC" / "On death"
  strips above the lanes: event actions get no timeline lane; left click = settings, right click = delete)
