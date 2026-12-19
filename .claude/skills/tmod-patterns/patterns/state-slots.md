# Pattern: Per-projectile state slots and multiplayer sync

Status: DRAFT
Verified on: not yet tested in-game (and not in multiplayer). Introduced in Phase 1 step 7 (2026-10-24), compiles on
tModLoader TML_2026_08. Headless: previewer trace and generated code checked against the previous build; a test
harness (scratchpad `statetest`) compiles generated files against tModLoader.dll with Roslyn and round-trips a synced
scenario through the compiled `SendExtraAI` -> `ReceiveExtraAI`.

## Use when
- A block, flow node, condition or link needs to remember something **per projectile** between ticks or events: a
  counter, a timer, a flag, a stored position or angle, an NPC index (Delay timer, Repeat timer + runs left, the "first
  N" condition's counter, trigger limits, Orbit's angle / started flag / anchor today; Homing target, Sticky target,
  Tween start value later).
- That state must reach other machines in multiplayer (declare it `StateSync.Synced`).

## Don't use when
- The value is a **setting** the user edits (same for every projectile): that is a parameter (parameters.md).
- The value is the projectile's own Terraria state (velocity, position, rotation): use the facade member
  (projectile-facade.md), which a real `Projectile` already syncs.
- Previewer-only bookkeeping with no generated counterpart (drawing, the collision box).

## Code
```csharp
// 1. Declare (Content/State/StateSlot.cs): static, shared descriptors; key = end of the generated field name.
public static readonly StateSlot<int> CountSlot = new("Count");                                   // Local, initial 0
public static readonly StateSlot<Vector2> AnchorSlot = new("Anchor", new Vector2(0f, -8f), StateSync.Synced); // <KEY>, <INITIAL>, <SYNC>
private static readonly StateSlot[] Slots = { CountSlot, AnchorSlot };   // order = field order = sync order

// 2. Own it (IStateOwner): ActionBlock, FlowNode and BehaviorCondition have a virtual StateSlots (empty); GraphLink
//    declares its limit's counter.
public override IReadOnlyList<StateSlot> StateSlots => Slots;           // may depend on settings (RepeatNode: none for 1 run)

// 3. Previewer / any IBehaviorProjectile: owner = this (the shared block), the projectile keeps the value.
int count = projectile.GetState(this, CountSlot);
projectile.SetState(this, CountSlot, count + 1);

// 4. Generated code (blocks): field name and assignments; StateAssignment adds netUpdate for Synced slots.
protected override string ActionStatements() =>
    StateAssignment(AnchorSlot, GeneratedCodeConstants.ProjectileCenter);   // "\t\t\tmyBlock0Anchor = Projectile.Center;\n\t\t\tProjectile.netUpdate = true;\n"
// read it with StateField(AnchorSlot) -> "myBlock0Anchor" (block named "My Block")
```
What the generator writes for the graph above (fields in `BehaviorGraph.LinksInRunOrder()` order; methods only when
something is Synced):
```csharp
private int myBlock0Count;
private Vector2 myBlock0Anchor = new Vector2(0f, -8f);
...
// Multiplayer: the owner's synced state, in this order on both sides.
public override void SendExtraAI(BinaryWriter writer)      // needs using System.IO; (added automatically)
{
    writer.Write(myBlock0Anchor.X);
    writer.Write(myBlock0Anchor.Y);
}

public override void ReceiveExtraAI(BinaryReader reader)
{
    myBlock0Anchor = new Vector2(reader.ReadSingle(), reader.ReadSingle());
}
```

## Why it works / undocumented details
- **Keys:** the store keys values by (owner, slot) with reference equality, so one descriptor serves every instance of
  a block and every projectile has its own value. A new projectile has a new `StateStore` (previewer) or a new
  ModProjectile instance (generated: `ModType.NewInstance` = `Activator.CreateInstance(GetType(), true)`,
  TmodRepo `patches/tModLoader/Terraria/ModLoader/ModType.cs`), so every slot starts at its initial value; the
  generator writes non-default initial values as field initializers.
- **Owners:** blocks own their own slots (`this`); a trigger counter is owned by the `GraphLink`, not the
  `TriggerLimit` (the config menu replaces the limit object); a Branch's condition state is owned by the branch's
  instance of that condition (conditions.md), and its fields are allocated under the node's name right after the node
  (`branch0Count`). Editing a block replaces the instance, so flying previewer projectiles restart that block's slots;
  editing a flow node copies values into the same node and condition instances, so their state carries on.
  A slot can also belong to a **shared owner** that is no graph node: the motion pipeline's `MotionPipeline.GravityOnSlot`
  (owner `MotionPipeline.DefaultForces`, initially true, Local; motion-pipeline.md). Blocks reach it with
  `projectile.GetState/SetState(MotionPipeline.DefaultForces, MotionPipeline.GravityOnSlot, ...)` and the
  `StateField(owner, slot)` / `StateAssignment(owner, slot, value)` overloads; `BehaviorCodeGenerator` allocates its
  field (`defaultForces0GravityOn`) after the graph's fields, only when a connected block is in the DefaultForces stage.
- **Order:** `Content/Behavior/BehaviorStateOwners.InRunOrder(graph)` is the one list of (owner, base name) both the
  generator (field allocation) and the in-world interpreter (sync) use; `SyncedSlots(graph)` = its Synced slots, each
  owner once, in declaration order.
- **Field names:** `GeneratedStateFields.Allocate(owner, baseName)` -> `{camelCase base}{n}{Key}`, numbered per base
  name over owners that have slots (`delay0FireTick`, `branch0Count`, `repeat0NextRunTick` + `repeat0RunsLeft`,
  `tileImpactLink0Triggers`, `bounceBlock0Hits`),
  never clashing with the generator's reserved names. Allocation walks `BehaviorGraph.LinksInRunOrder()` (events in
  `GraphEventType` order, pins in order, links in run order, depth first); the same order checks the due delays and
  repeats on both sides.
- **Supported types:** int, float, bool, Vector2 (`StateSlot.IsSupportedType`); each has a C# type name, literal,
  `BinaryWriter.Write` and `BinaryReader.Read*` mapping in `GeneratedStateFields`. Add a type in both places.
- **Multiplayer facts (all from tModLoader source):**
  - `ModProjectile.SendExtraAI(BinaryWriter)` / `ReceiveExtraAI(BinaryReader)`
    (`patches/tModLoader/Terraria/ModLoader/ModProjectile.cs`): "Called whenever MessageID.SyncProjectile is
    successfully sent, for example on projectile creation, or whenever Projectile.netUpdate is set to true".
    `ProjectileLoader.ReceiveExtraAI` throws (and logs) a read underflow if the reader doesn't consume exactly what was
    written, so write and read in the same order: the generator emits both from one list.
  - `Projectile.netUpdate` "only has effect for the Projectile owner" (Projectile.cs.patch docs). Decompiled
    `Projectile.Update`: after AI, movement and `timeLeft--`, `if (!active || owner != Main.myPlayer) continue;` then
    `if (netUpdate) NetMessage.SendData(27, ...)` (rate-limited by `netSpam`). Setting it on a non-owner is harmless.
  - Receiving (decompiled `MessageBuffer.GetData`, case 27): a projectile not yet known is created with
    `SetDefaults(type)` (fresh ModProjectile), then position, velocity, `ai[]` and `ReceiveExtraAI`; the server relays
    to the other clients. `timeLeft` is not in the message, so other machines count elapsed ticks from when they
    received the projectile.
  - Hooks: `AI()` runs on every client and the server (Projectile.cs.patch docs: "AI runs simultaneously on all
    Clients and the Server"); `OnKill` on all clients and the server (ModProjectile.cs docs); `OnHitNPC` "only called
    for the owner of the projectile" (ModProjectile.cs docs; decompiled `Projectile.Damage`: the NPC part is inside
    `if (owner == Main.myPlayer)`); `OnTileCollide` is called from `HandleMovement` under `if (tileCollide)` with no
    owner check, so it runs wherever the projectile updates.
- **The first Synced slots (2026-11-13, Plans/NewBlocks.md step 4):** `TargetSelector.HasAimSlot` (bool) and
  `AimSlot` (Vector2), owned by the block using the Cursor target (Homing, Magnet, Orbit's Cursor centre), declared only
  in that mode. The owner writes them in AI when its mouse moved more than 16 px (`StateAssignment`: netUpdate after
  each write); every machine reads them. The generator then writes SendExtraAI / ReceiveExtraAI. The in-world
  interpreter sends them since step 8 (`InterpreterProjectile.SendExtraAI`, `BehaviorStateOwners.SyncedSlots`).
- **Enemy hold (step 8, Stick to enemy):** owner `MotionPipeline.EnemyHold`: `HoldEnemySlot` (int, enemy index + 1),
  `HoldOffsetSlot` (Vector2), `HoldDurationSlot` (int, a length in ticks) are Synced (decided by the owner in OnHitNPC,
  ExampleJavelinProjectile's ai[] + netUpdate); `EnemyHoldUntilTickSlot` is Local: each machine sets its own release
  tick on its first stuck tick (elapsed + duration), since elapsed ticks differ per machine. `HeldDamageSlot` (int,
  Local): the damage when it stuck, written and read (Splash Burst) on the owner's machine only. The release writes the
  enemy slot back to 0 on every machine (a Synced write: netUpdate on the owner, right before the kill).
- **Which slots are Synced (decision, step 7):** every built-in slot is **Local**:
  - Delay fire tick: delays can only follow Spawn and TileImpact (`GraphEventInfo.AllowsDelay`), and are checked in
    AI: every machine computes it. It is a tick of that machine's own `elapsedTicks` (other machines count from when they
    received the projectile, since `timeLeft` isn't in the message), so syncing it as is would be wrong: send a
    relative wait instead if one ever has to be synced.
  - Repeat next-run tick and runs left (step 8, same reasoning as the Delay fire tick): a repeat only follows Spawn and TileImpact
    (both run on every machine), restarts there, and is checked and re-armed in AI, everywhere.
  - Trigger counter: OnTileCollide runs on every machine; each counts its own impacts, as ExampleMod's ExampleBullet
    counts bounces with `Projectile.penetrate--` in OnTileCollide without any sync.
  - Branch "first N" (`FirstTimesCondition.TimesReachedSlot`): a node is reached from one event only, so its counter
    is written and read in the same hook (everywhere, or only on the owner for OnHitNPC, where only the owner needs it).
  - Syncing them would be worse: a SyncProjectile message arrives late with the owner's older value, so a counter or
    timer that each machine also updates would be set back and re-run what it gates (an extra bounce, a delay firing
    twice).
  - Synced is for values the **owner decides** and every machine reads: a target picked in OnHitNPC (ExampleMod's
    ExampleJavelinProjectile sets `ai[0]`/`ai[1]` in OnHitNPC and `Projectile.netUpdate = true`), a random or
    cursor-based choice, a spawn-time random value (ExampleBobber syncs its colour index with SendExtraAI).
- The built-in counters are written inside generated expressions (`branch0Count++ < 3`,
  `--repeat0RunsLeft > 0`), so
  switching one to Synced would also need `netUpdate` at those write sites; `StateAssignment` only covers statement
  writes. Revisit them if a design ever needs them synced.

- **Repeating timeline blocks** (timeline-repeat.md): a repeating timed block's slots go back to their initial values
  at the end of each cycle (`StateSlot.ResetIn` / `GeneratedStateFields.ResetAssignment`), so a "started" flag sets up
  every cycle like the first.

## Common mistakes (compile but fail in-game)
- A field on the block for per-projectile state: the block is shared by every projectile (and the generated field
  is per projectile, so previewer and export disagree).
- Writing a Synced slot without `netUpdate` (raw `StateField(...) + " = ..."`): other machines only see the value at
  the next unrelated sync. Use `StateAssignment`.
- Marking a counter that every machine increments as Synced: late packets set it back (see above).
- Changing a slot's type, key or order between versions: the generated field name and the packet layout change.
- A slot list that changes mid-flight in the previewer (a Repeat switched to 1 run, a Branch switched to another
  condition): `GetState` still works (initial value), but the generated file only has fields for the slots declared
  when it was generated. Code that reads a slot must not depend on it existing (RunRepeatIfDue checks `HasLaterRuns`).

## Real examples in this repo
- Content/State/StateSlot.cs, IStateOwner.cs, StateStore.cs
- Content/Behavior/GraphNodes.cs (`DelayNode.FireTickSlot`, `RepeatNode.NextRunTickSlot` / `RunsLeftSlot`, initial -1 = `TickRule.NotScheduled`), GraphLink.cs
  (`StateSlots`), TriggerLimit.cs (`TriggerCountSlot`), BehaviorGraph.cs (`LinksInRunOrder`),
  Conditions/FirstTimesCondition.cs (`TimesReachedSlot`, owned by the condition instance)
- Content/ActionBlocks/ActionBlock.cs (`StateSlots`, `StateField`, `StateAssignment`)
- Content/ActionBlocks/Blocks/OrbitBlock.cs (the first block with its own slots: `AngleSlot` float, `StartedSlot` bool,
  `AnchorSlot` Vector2 declared only in "Where it started" mode; all Local: computed in AI on every machine)
- Content/Behavior/Motion/MotionPipeline.cs (`GravityOnSlot`; the motion hold's `HoldUntilTickSlot` (initial
  `TickRule.NotScheduled`, `HoldForever`) and `HoldKillsSlot`, owner `MotionPipeline.Hold`, allocated as `motionHold0...`
  after the graph's fields only when `MotionPipeline.UsesHold`; Local: StickBlock writes them from OnTileCollide)
- Content/Behavior/Targets/TargetSelector.cs (`HoldingSlot`: Synced, the owner's use button, written only when it changes; `HasAimSlot` / `AimSlot`: Synced, owner = the block; targets.md)
- Content/ActionBlocks/Blocks/GravityBlock.cs (writes the shared `MotionPipeline.GravityOnSlot` from the timeline and
  On impact; not offered On hit NPC since the slot is Local)
- Content/Previewer/SimulatorProjectile.cs (`_state`, `GetState`/`SetState`: the store); Content/Behavior/BehaviorRunner.cs
  (reads/writes slots only through the facade: `RunNode` (Delay), `RunDueWaits`, `StartRepeat`, `RunRepeatIfDue`,
  `OnTileCollide` (trigger counts), `RunMotionPipeline` (`GravityOnSlot`))
- Content/CodeGeneration/GeneratedStateFields.cs, BehaviorCodeGenerator.cs (allocation incl. `ActiveCondition`),
  GeneratedCodeConstants.cs (SendExtraAI / ReceiveExtraAI signatures)
