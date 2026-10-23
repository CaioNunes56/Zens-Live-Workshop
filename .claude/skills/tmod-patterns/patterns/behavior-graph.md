# Pattern: The behaviour graph (events -> actions)

Status: DRAFT
Verified on: not yet tested in-game. Compiles on tModLoader TML_2026_08 (2026-10-22). Phase 1 code generation was
checked byte-for-byte against the pre-graph version with a reflection harness (see "Checking codegen" below).

## Use when
Anything that reads or changes *what the projectile does and when*: adding/removing/editing actions, the timeline
lanes, the impact strip, the previewer, the code generator, the graph view.

## Don't use when
- Global projectile settings (gravity, drag, lifetime, sprite): `WorkshopValues` fields, not graph nodes.

## Code
```csharp
BehaviorGraph graph = WorkshopValues.Behavior;          // single source of truth

// Add: the action is linked from its default event (impact actions get a trigger limit on the link)
TriggerLimit limit = block.DefaultEvent == GraphEventType.Spawn ? null : new TriggerLimit();
graph.AddAction(block, limit);

// Read, in run order
foreach (ActionBlock action in graph.Actions(GraphEventType.Spawn)) { ... }              // timeline
foreach (GraphLink link in graph.ActionLinks(GraphEventType.TileImpact)) { link.Action; link.Limit; }

// Edit / remove (config menu edits clones; confirm replaces)
graph.ReplaceAction(original, editedClone, editedLimitClone);
graph.RemoveAction(block);
graph.RemoveActions(b => b.Type == laneType && b.DefaultEvent == GraphEventType.Spawn);
```

## Why it works / undocumented details
- Model (Content/Behavior/): `EventNode` (root, one per `GraphEventType`), `ActionNode` (wraps an existing
  `ActionBlock`, the "what"), `GraphLink` (From -> To, ordered, optional `TriggerLimit`, the "when/how often").
  Actions can only enter the graph through `AddAction`, which links them from an event they support, so there is no
  free-floating logic.
- `ActionBlock.SupportedEvents` is set per category (Instant/Timed: Spawn; Impact: TileImpact).
  `AddAction` throws for an unsupported default event, so invalid combinations can't be built.
- Event -> hook: Spawn -> `AI()` guarded by `elapsedTicks` (timing still lives on the block: StartTime/Duration);
  TileImpact -> `OnTileCollide(Vector2 oldVelocity)`.
- Trigger limits are per link and per projectile. Previewer: `SimulatorProjectile._triggerCounts` keyed by
  `GraphLink`. Generated code: one `impactTriggers<i>` field per limited link (i = index among the event's links).
  Rule in `TriggerLimit.TryTrigger`.
- Views never change the graph themselves; they raise requests and the owner (TimelineControlPanel) changes the graph
  and rebuilds every view (`RebuildLanes`).

## Checking codegen (before/after a refactor)
A console harness (net8.0, no compile-time references) loads a given `ZensLiveWorkshop.dll` with
`AssemblyLoadContext.Default.LoadFromAssemblyPath`. It resolves dependencies by file name from the tModLoader install
folder (`Resolving` event over every `*.dll` there), fills `WorkshopValues` and the blocks by reflection, and prints
`WeaponCompiler.GenerateProjectileCode()`. Build the old commit in a `git worktree` *inside ModSources* (it needs
`../tModLoader.targets`), run the harness on both DLLs, `diff`, then remove the worktree (tModLoader would see it as a
mod source). Use a sprite path that doesn't exist, so no image decoding (FNA) is needed.

## Common mistakes (compile but fail in-game)
- Keeping per-projectile state on the block or link objects: they are shared by every projectile. Key it by link on
  `SimulatorProjectile`, and use instance fields in generated code.
- Iterating `graph.Actions(...)` while the handler changes the graph: materialize with `.ToList()` first.

## Real examples in this repo
- Content/Behavior/*.cs
- Content/UI/ControlPanels/TimelineControlPanel.cs (owner of graph edits), Content/UI/ImpactBlocks/ImpactBlockStrip.cs
- Content/Previewer/SimulatorProjectile.cs (FetchNextBlock, HandleImpact), Content/CodeGeneration/WeaponCompiler.cs
