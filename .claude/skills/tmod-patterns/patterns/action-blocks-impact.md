# Pattern: Action block that runs on impact (ModProjectile.OnTileCollide)

Status: DRAFT
Verified on: not yet tested in-game (hook signature checked in tModLoader source; compiles on tModLoader TML_2026_08, 2026-10-22)

## Use when
A block should react to the projectile hitting a tile (bounce, stop, explode, stick) instead of running at a time.
Derive from `ImpactActionBlock`. General block rules are in [action-blocks.md](action-blocks.md).

## Don't use when
- Reacting to hitting an NPC: that is a different hook (`OnHitNPC`), not covered by a pattern yet.
- Reacting to the projectile dying for any reason: a different hook (`OnKill`), not covered yet.

## Code
```csharp
internal class <NAME>Block : ImpactActionBlock
{
    public override string InfoTag => "<description>";
    public override string BlockName => "<NAME> Block";

    // Vote for OnTileCollide's return value: true = dies on impact (vanilla default), false = survives.
    public override bool KillsProjectile => false;

    // Previewer. CurrentVelocity = velocity AFTER the collision cut it (Projectile.velocity),
    // ImpactOldVelocity = velocity BEFORE (OnTileCollide's oldVelocity). Both Y up.
    public override void ExecuteBehavior(SimulatorProjectile projectile)
    {
        Vector2 oldVelocity = projectile.ImpactOldVelocity;
        Vector2 velocity = projectile.CurrentVelocity;
        if (Math.Abs(velocity.Y - oldVelocity.Y) > float.Epsilon)
            velocity.Y = -oldVelocity.Y;                   // <BEHAVIOUR>
        projectile.CurrentVelocity = velocity;
    }

    public override void BuildConfigSection(StackPanel section) => AddNoOptionsText(section);

    // Statements for the body of OnTileCollide. NO time guard and NO return: the compiler adds the return.
    public override string ToString()
    {
        string velocity = WeaponCompiler.ProjectileVelocityVariable;                       // "Projectile.velocity"
        string oldVelocity = GeneratedCodeConstants.OnTileCollideOldVelocityParameter;     // "oldVelocity"
        return $"\t\t\tif (Math.Abs({velocity}.Y - {oldVelocity}.Y) > float.Epsilon)\n\t\t\t{{\n"
             + $"\t\t\t\t{velocity}.Y = -{oldVelocity}.Y;\n\t\t\t}}\n";
    }
}
```

Generated output (WeaponCompiler.GenerateOnTileCollide, only when at least one impact block is placed).
Example: Bounce Block with max 3 triggers and despawn on. A counter field is emitted per *limited* impact block
(index = position among the impact blocks), declared next to `LifeTime`:
```csharp
		private int impactTriggers0;

		public override bool OnTileCollide(Vector2 oldVelocity)
		{
			bool impactBlockRan = false;
			bool killProjectile = false;

			// Bounce Block: first 3 impacts, then the projectile despawns
			if (impactTriggers0 < 3)
			{
				impactBlockRan = true;
				<block ToString(), indented one extra tab>
				impactTriggers0++;
				if (impactTriggers0 >= 3)
				{
					killProjectile = true;
				}
			}

			return killProjectile || !impactBlockRan;
		}
```
An unlimited block is emitted without the `if` (just `impactBlockRan = true;` + its code), and a block with
`KillsProjectile` adds `killProjectile = true;`.

### Trigger limits (every impact block, in the ImpactActionBlock base)
- `MaxTriggers` (0 = `UnlimitedTriggers`, the default; config slider 0..`MaxTriggerLimit` = 20) and
  `DespawnAfterMaxTriggers` (checkbox next to the slider in ActionBlockConfigMenu.BuildTriggerLimitRow). They are
  copied by `Clone()` like any block option.
- Counts are **per projectile, per block**. In the previewer they live in `SimulatorProjectile._impactTriggerCounts`
  (keyed by block instance; editing a block replaces the instance, so projectiles already in flight restart at 0).
  The generated code uses ModProjectile instance fields.
- Rule (`ImpactActionBlock.TryTrigger`, mirrored by the generated code), per impact:
  - Limit used up: the block does nothing and has no vote.
  - Otherwise: the effect runs, the count goes up, and it votes kill if `KillsProjectile`, or if this was the
    last trigger and despawn is on. So the Nth impact still bounces, then the projectile dies.
  - The projectile dies if any block that ran voted kill, **or if no block ran** (all used up): that is tModLoader's
    default. So "max 3, despawn off" means it bounces 3 times and breaks on the 4th hit; "despawn on" means it
    breaks on the 3rd.
  - With unlimited triggers the checkbox has no effect.
- Per-projectile fields (verified in source): `ModType<TEntity, TModType>.NewInstance` in
  `TmodRepo/tModLoader/patches/tModLoader/Terraria/ModLoader/ModType.cs` creates a new instance with the default
  constructor (`CloneNewInstances` defaults to false), and `ProjectileLoader.SetDefaults` calls
  `GetProjectile(type).NewInstance(projectile)` for every projectile. So a field initializer of 0 applies to each
  projectile. UNVERIFIED: multiplayer. The counter is not synced (no SendExtraAI/ReceiveExtraAI). OnTileCollide runs
  on every client, so the counts should agree, but this is untested.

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
    of `ToScreenPosition`: offset from the spawn point, divided by zoom, Y flipped) and hands it to every projectile
    with `SimulatorProjectile.SetCollisionBounds`. Projectiles in flight follow moves, resizes and zoom.
  - `SimulatorProjectile.HandleImpact` runs after the block/gravity step and before the move. Like
    `Collision.TileCollision` it works per axis (`ClipToWalls`): a component that would carry the hitbox
    (`ProjectileHitbox`: a square, side = the drawn frame's smaller dimension, also the generated
    `Projectile.width/height`) through an edge is cut so
    the hitbox stops on it. X is cut for the side walls, Y for the floor/ceiling, both in a corner. If the velocity
    changed, the impact blocks run. With no impact blocks the projectile dies, the same as the default `OnTileCollide`.
  - The cut never reverses direction, so a projectile left outside after the box shrank is stopped, not thrown
    back. The old out-of-box cull stays as a safety net for that case.
  - Resting on an edge (low speed, 0% energy) re-triggers the impact about every tick as gravity pushes it into
    the floor. Vanilla does the same for a projectile resting on tiles: harmless, and the projectile just sits there.
- **Options on an impact block** work like any block option (see action-blocks.md): a property written by a
  `LinearSlider` in `BuildConfigSection`, read by both `ExecuteBehavior` and `ToString`. Example: BounceBlock's
  `EnergyConservedPercent` (0..200, default 100) is a SPEED multiplier (value / 100) on the whole velocity after
  the reflection (not kinetic energy, which would make 200% about 1.41x speed). Generated as
  `Projectile.velocity *= 0.5f;` after the reflection, and left out at 100% (a no-op in both).
- Multiple impact blocks: all run in list order (except used-up ones), then the projectile dies if any that ran
  voted to kill, or none ran. Previewer and generated code use the same rule.

## Common mistakes (compile but fail in-game)
- Emitting a `return` from a block's `ToString()`: later blocks become unreachable (CS0162 warning in the user's mod).
- Using `Math.Abs` in generated code without `using System;`: the generated header includes it now; keep it.
- Returning true and also calling `Projectile.Kill()`: double kill logic. Pick one (the return value).
- Trusting the previewer's geometry: it is one axis-aligned box, while the real world has slopes, half blocks,
  platforms and gaps. The block logic is the same, but the bounce paths will differ.
- Bounces faster than the box is wide (energy above 100% for a while) can overshoot the opposite edge in one tick.
  The projectile is then culled. In-game, very fast projectiles can tunnel through thin tiles (see `extraUpdates`).

## Real examples in this repo
- Content/ActionBlocks/ActionBlock.cs (ImpactActionBlock, BlockUseType.Impact)
- Content/ActionBlocks/Blocks/BounceBlock.cs
- Content/Previewer/SimulatorProjectile.cs (HandleImpact, ClipToWalls, SetCollisionBounds, ImpactOldVelocity)
- Content/Previewer/PlayerPreviewer.cs (DrawProjectile, ToSimulationBounds)
- Content/CodeGeneration/WeaponCompiler.cs (GenerateOnTileCollide), GeneratedCodeConstants.cs
- Content/UI/ImpactBlocks/ImpactBlockStrip.cs + PlacedBlockButton.cs (the "On impact" strip above the lanes:
  impact blocks get no timeline lane; left click = settings, right click = delete)
