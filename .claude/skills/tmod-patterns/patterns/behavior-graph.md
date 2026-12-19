# Pattern: The behaviour graph (events -> actions)

Status: DRAFT
Verified on: not yet tested in-game. Compiles on tModLoader TML_2026_08 (2026-10-22). Phase 1 code generation was
checked byte-for-byte against the pre-graph version with a reflection harness (see "Checking codegen" below).
Text re-checked against the current code on 2026-10-23 (Phase 0: shootSpeed, culture-safe numbers, single registration;
Phase 1 step 5: Y-down simulation, `IBehaviorProjectile`; step 6: flow-node and trigger-limit settings as parameters;
step 7: state slots; step 8 (2026-10-24): Branch conditions as registered types (conditions.md) and the Repeat node,
whose previewer firing ticks match the compiled generated code in 8 scenarios, scratchpad `repeatcheck`; step 9: the
shared tick rule and the motion pipeline (motion-pipeline.md), previewer = compiled generated code tick by tick in 15
motion scenarios, scratchpad `motioncheck`; 2026-11-08: the previewer's walk moved into `BehaviorRunner`,
behavior-runner.md, byte-identical traces and generated code, scratchpad `harness`).

## Use when
Anything that reads or changes *what the projectile does and when*: adding/removing/editing actions, the timeline
lanes, the impact strip, the previewer, the code generator, the graph view.

## Don't use when
- Global projectile settings (gravity, drag, lifetime, sprite): `WorkshopValues` (gravity, drag... are parameters of
  `WorkshopValues.Motion`, automatable: automation-tracks.md), not graph nodes.

## Code
```csharp
BehaviorGraph graph = WorkshopValues.Behavior;          // single source of truth

// Add: linked from an event the action supports (throws otherwise); repeating events take a trigger limit
graph.AddAction(block, GraphEventType.TileImpact, GraphEventInfo.CanRepeat(GraphEventType.TileImpact) ? new TriggerLimit() : null);

// Read, in run order
foreach (ActionBlock action in graph.Actions(GraphEventType.Spawn)) { ... }              // timeline
foreach (GraphLink link in graph.ActionLinks(GraphEventType.TileImpact)) { link.Action; link.Limit; }

// Wire (graph view): validated, user-facing reason when refused; replaces the target's incoming link
if (!graph.Connect(fromNode, GraphNode.ThenPin /* or BranchNode.TruePin / FalsePin */, toNode, out string reason)) Show(reason);
graph.AddFlowNode(new DelayNode());        // a draft until wired (also BranchNode, RepeatNode)
graph.Disconnect(node);                    // node + what follows it become a draft
graph.RemoveNode(node);                    // events can't be removed

// Edit / remove (config menu edits clones; confirm replaces)
graph.ReplaceAction(original, editedClone, eventType, editedLimitClone);   // moves it when the event changed
graph.RemoveAction(block);
graph.RemoveActions(b => b.Type == laneType && graph.EventOf(b) == GraphEventType.Spawn);
```

## Why it works / undocumented details
- Model (Content/Behavior/): `EventNode` (root, one per `GraphEventType`), `ActionNode` (wraps an existing
  `ActionBlock`, the "what"), `GraphLink` (From -> To, ordered, optional `TriggerLimit`, the "when/how often").
  Actions can only enter the graph through `AddAction`, which links them from an event they support, so there is no
  free-floating logic.
- `ActionBlock.SupportedEvents`: Timed = Spawn; Impact = TileImpact (needs oldVelocity); Instant = Spawn + HitNPC by
  default, and a block may widen it (SoundBlock: all four). `AddAction` throws for an unsupported event, and the config
  menu only offers supported events ("When" toggle), so invalid combinations can't be built.
- Event -> hook (signatures checked in `TmodRepo/tModLoader/patches/tModLoader/Terraria/ModLoader/ModProjectile.cs`):
  | Event | Hook | Previewer |
  |---|---|---|
  | Spawn | `AI()`, guarded by `elapsedTicks` (timing still on the block: StartTime/Duration) | yes |
  | TileImpact | `public override bool OnTileCollide(Vector2 oldVelocity)` | yes (box edges) |
  | HitNPC | `public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone)` (only on the owner's side; `target` / `damageDone` in scope: `InstantActionBlock.ActionStatements(eventType)`) | **no**: no NPCs; the strip, menu and tooltips say "not previewed" |
  | Death | `public override void OnKill(int timeLeft)` (ExampleBullet overrides it the same way) | yes: lifetime over or killed on impact (`SimulatorProjectile.Kill` calls `BehaviorRunner.OnKill` once) |
- Code per event: `ActionBlock.GenerateStatements(eventType)` (virtual; by default the block's `ToString()`).
  Instant blocks implement `protected abstract string ActionStatements()`: `InstantActionBlock` seals both
  `GenerateStatements` (returns `ActionStatements()` bare: other events, chains, delays) and `ToString()` (wraps it in
  `TimelineGuard`, `if (elapsedTicks == <start tick>)`). On the timeline the generator uses
  `BehaviorCodeGenerator.TimelineActionCode(block)` instead, which puts the chain inside the same guard. Timed and
  impact blocks override `ToString()`. Actions add generated usings with `RequiredUsings`.
- Timeline repeat (timeline-repeat.md): a link from Spawn may carry a `TimelineRepeat` (`GraphLink.Repeat`), mirrored
  onto its action by `BehaviorGraph.SyncTimelineRepeats` (called by every link-changing method). The timeline lanes'
  repeat is NOT the Repeat flow node: no state, a stateless schedule.
- Trigger limits only on TileImpact (`GraphEventInfo.CanRepeat`). Since the pierce stat HitNPC fires once per enemy
  hit (the texts say so since 2026-11-13), but its links still take no trigger limit and no Delay / Repeat
  (Plans/NewBlocks.md section 6). ExampleMod has no projectile killing itself inside OnHitNPC, so "despawn after N
  hits" is left out until that's verified. While the HitNPC actions run, the host sets the hit context
  (`IBehaviorWorld.HitEnemy` / `HitDamage`), and OnHitNPC ends with `Projectile.netUpdate = true;` when an action
  reached from it changes the motion (enemy-effects.md).
- Impact kill rule: only impact blocks (Bounce) can keep the projectile alive (`impactBlockRan`). Other actions on
  impact (a sound) run and the projectile still dies, as with tModLoader's default.
- Trigger limits are per link and per projectile: the link owns a state slot (`GraphLink.StateSlots` =
  `TriggerLimit.TriggerCountSlot` when limited on a repeating event; state-slots.md). Previewer: the projectile's
  `StateStore`, keyed (link, slot). Generated code: one field per limited link (`tileImpactLink<n>Triggers`).
  Rule in `TriggerLimit.TryTrigger`. Its two settings are parameters (`TriggerLimit.Settings`, keys `MaxTriggers`,
  `DespawnAfterMaxTriggers`; parameters.md); `Clone()` copies them.
- Graph view (Content/UI/GraphView): `GraphLayout.Build` lays out every event (empty ones too) with its actions in
  run order, and `BehaviorGraphView` draws it (ui-graph-canvas.md). The previewer's runners report what runs to
  `BehaviorActivity` through `IBehaviorRunListener` (`BehaviorActivity.Listener`, behavior-runner.md) (spawn, each timeline tick of an active action, impact, death, every node reached, every later
  run of a Repeat), and the view lights those nodes. Flow nodes get their subtitle and explanation from `FlowNodeText`
  (a Branch's from its condition); Repeat has its own colour.
- Chains and flow nodes (phase 4): instant and impact actions have a "then" output (timed actions none: "after" is
  ambiguous for something that lasts). Flow nodes:
  - `DelayNode`: runs what follows N seconds later; reaching it again restarts the wait. Setting `DelaySeconds`.
  - `BranchNode`: asks its condition, then "yes" / "no" outputs. The condition is a registered type
    (`BehaviorCondition`: first N times / after N seconds / speed at least N, more by adding a class; conditions.md).
    The node's own setting is the choice (`Condition`, a `ChoiceParameter` holding the condition's key); each condition
    has its own settings and state, and the node keeps one instance per condition type (values kept when switching).
  - `RepeatNode`: runs what follows right away, then every `IntervalSeconds`, `Times` runs in all (1..100), or until
    the projectile dies (`UntilDeath`, which hides `Times`). See "Repeat" below.
  Their settings are parameters declared on the node (parameters.md). The popup (`FlowNodeConfigMenu`) edits
  `CloneSettings()` (a copy with its own `Settings`, and copies of a Branch's conditions) through `ParameterEditor`;
  Confirm calls `CopyFrom`, which copies values into the existing objects. A node with `ActiveCondition` gets a second
  panel with the condition's settings. A new flow node declares `DeclaredParameters`; it overrides `OnSettingsCloned` /
  `CopyOwnedSettingsFrom` only when it owns other settings objects. Each node has at most one incoming link, so it
  traces back to exactly one event (`RootEvent`). Nodes with no path from an event are drafts: greyed in the graph view,
  never run, never generated.
- Validation (`BehaviorGraph.CanConnect`, the same check greys targets while wiring): no loops (reachability), the
  source must be connected, actions must support the root event, timed actions only straight on the timeline. Nodes
  whose `FlowNode.RunsFollowingNodesLater` is true (Delay, Repeat: what follows them runs, at least partly, from AI()
  later) only on Spawn/TileImpact chains (`GraphEventInfo.AllowsDelay`: AI() stops when the projectile dies), and
  impact blocks never after one (`IsDelayed`; oldVelocity is gone by then). The whole subtree being re-parented is
  checked too.
- One walk, two implementations kept identical: `BehaviorRunner.RunNode` (the runner the previewer hosts,
  behavior-runner.md) and
  `BehaviorCodeGenerator.EmitNode` (codegen). Action: statements (`ActionBlock.GenerateStatements(event)`, no time
  guard), then its chain. Delay: store the tick it fires on in its per-projectile slot (`DelayNode.FireTickSlot` =
  this tick + `DelayNode.DelayTicks`, `TickRule.FireTick`; generated `delay<n>FireTick = (LifeTime - Projectile.timeLeft) + N`),
  checked at the start of AI() after the spawn-time flow nodes and before the timeline, every delay and repeat in
  `BehaviorGraph.LinksInRunOrder()` order on both sides (`RunDueWaits` /
  `AppendAIFlow`). Repeat: set its slots, then its chain (the first run; see "Repeat"). Branch: if/else on
  `branch.Condition.Evaluate(this)` (previewer) / `branch.Condition.GenerateExpression()` (codegen); each condition
  writes both, reads the projectile only through `IBehaviorProjectile` and keeps its state in its own slots
  (conditions.md). All per-projectile state of nodes, conditions and links goes through state slots (state-slots.md). Timeline
  actions keep their `elapsedTicks ==` guard (`InstantActionBlock.TimelineGuard`) with the chain nested inside;
  flow nodes straight on Spawn run once on the first tick (`spawnFlowRan`: a plain bool on both sides, not a slot,
  because it exists only when the Spawn event has flow links, a property of the graph rather than of one node).
  Timeline actions run on the ticks of `ActionBlock.RunsOnTimelineTick`, the same numbers the generated guards write
  (previewer-simulation.md); what they do to the velocity goes through the motion pipeline after the walk
  (motion-pipeline.md: the walk runs instant actions where reached, timed Steering / Override actions run in their stage).
- Lanes and strips only show actions straight on an event; chained and flow nodes only appear in the graph view.
  Editing a chained/draft action in the config menu replaces it in place (`ReplaceActionInPlace`,
  `BlockConfigRequest.RunsFromGraphWiring` hides the event choice, timing and limit).
- Views never change the graph themselves; they raise requests and the owner (TimelineControlPanel) changes the graph
  and rebuilds every view (`RebuildLanes` -> `Timeline/BehaviorTimelineView.Rebuild(graph)`: strips + lanes).

### Tick rule (`Content/Behavior/TickRule.cs`, step 9)
One rule for the previewer and the generated code. Time is a whole number of AI ticks, `elapsedTicks = LifeTime -
Projectile.timeLeft` (0 during the first AI() call; the previewer's `ElapsedTicks`), never accumulated seconds; every
seconds setting becomes ticks through `TickRule` and both sides compare those numbers:
- A point on the timeline (an action's start, a timed action's end): `TickRule.TimelineTick` = `(int)(seconds * 60)`
  (truncated). `ActionBlock.StartTick`, `TimedActionBlock.EndTick`; windows are inclusive (`TickRule.InWindow`).
- A block's effect, its motion stage included, applies on exactly the ticks it runs: there is no second window
  (the old unrounded `blockIsActiveThisFrame` window made a 0.333 s instant block run on tick 19 without owning it).
- A wait (Delay, Repeat interval): `TickRule.WaitTicks` = `max(1, round(seconds * 60))`. Reached on tick T, what
  follows runs on `TickRule.FireTick(T, N)` = T + N, whoever reached it; the slot stores that tick and AI() compares
  it once per tick (`TickRule.IsDue`, generated `fireTick == elapsedTicks`).
- A span or threshold (lifetime, "after N seconds"): `TickRule.RoundedTicks` = `round(seconds * 60)`.
- Hooks: AI(), OnTileCollide and OnHitNPC all run before `timeLeft--` in `Projectile.Update`, so they see the same
  tick; generated code outside AI() writes `GeneratedCodeConstants.ElapsedTicksInAnyHook`, except OnKill (after
  `Projectile.Kill` zeroed timeLeft): `ElapsedTicksInOnKill` = `(LifeTime - timeLeft)` from OnKill's parameter (conditions get
  it through `BehaviorCondition.ElapsedTicksExpression`, conditions.md).

### Repeat (step 8; ARCHITECTURE_REVIEW 5.1: Repeater, timer-based code, continuous particles)
- Semantics: reaching it runs what follows **right away** (in the hook that reached it), then again every
  `IntervalTicks` (`max(1, round(IntervalSeconds * 60))`) from AI(): `Times` runs in all, or until the projectile dies.
  "Every 0.5 s starting 1 s in" = Delay 1 s -> Repeat (a Delay in front gives the "first run after one interval" form).
  Reaching it again **restarts** it (runs now, the count and the interval start over), like a Delay restarting its wait.
- State (Local, state-slots.md): `RepeatNode.NextRunTickSlot` (`repeat<n>NextRunTick`, the tick of the next run,
  -1 = `TickRule.NotScheduled`) and, with a count, `RunsLeftSlot` (`repeat<n>RunsLeft`, runs still to come).
  `Times = 1` has no slots and no check (a
  pass-through; generated: a comment).
- Reached: `repeat0RunsLeft = Times - 1; repeat0NextRunTick = (LifeTime - Projectile.timeLeft) + N;` (until death:
  only the next run's tick), then the chain. Check in AI():
  `if (repeat0NextRunTick == elapsedTicks) { if (--repeat0RunsLeft > 0) { repeat0NextRunTick = elapsedTicks + N; } <chain> }`
  (until death: `repeat0NextRunTick = elapsedTicks + N;` unconditionally). Runner: `BehaviorRunner.StartRepeat` /
  `RunRepeatIfDue`.
- It lights up (`BehaviorActivity.Report`) when reached and on every later run.
- No cycle: the node re-arms its own timer, the graph never links back.
- Tick rule shared with Delay (step 9, `TickRule`; it replaced the step 8 countdown, which made a wait set before its
  own countdown in the same tick one tick short): a wait of N ticks reached on tick T runs what follows on tick T + N,
  whoever reached it (the spawn-time flow, the timeline, another delay or repeat earlier or later in
  `LinksInRunOrder`, an impact). The slot stores that tick and AI() compares it with `elapsedTicks`, so the order things
  run in within a tick can't shorten a wait. A Repeat on Spawn every 15 ticks runs on ticks 0, 15, 30, 45; reached from
  the timeline on tick 30 every 6 ticks: 30, 36, 42.

## Checking codegen (before/after a refactor)
A console harness (net8.0, no compile-time references) loads a given `ZensLiveWorkshop.dll` with
`AssemblyLoadContext.Default.LoadFromAssemblyPath`. It resolves dependencies by file name from the tModLoader install
folder (`Resolving` event over every `*.dll` there), fills `WorkshopValues` and the blocks by reflection, and prints
`WeaponCompiler.GenerateProjectileCode()`. Build the old commit in a `git worktree` *inside ModSources* (it needs
`../tModLoader.targets`), run the harness on both DLLs, `diff`, then remove the worktree (tModLoader would see it as a
mod source). Use a sprite path that doesn't exist, so no image decoding (FNA) is needed.
- Shortcut when the working tree is clean: build HEAD first and copy `bin/Debug/net8.0/ZensLiveWorkshop.dll` aside as
  the "before" DLL (no worktree needed). TML003 ("Please close tModLoader") still leaves a fresh DLL there.
- Also print `WeaponCompiler.GenerateWeaponCode(new WeaponState(), ns)` (the ModItem: shootSpeed, knockback...).
- Run it under a comma-decimal culture too (set `CultureInfo.CurrentCulture = new CultureInfo("pt-BR")` before
  generating) and diff against en-US: any difference is a number written with the current culture.
- Private fields can be set by reflection (e.g. `WeaponState._knockback`) to get non-integer values into the output.

## Checking previewer behaviour (before/after a refactor)
Same loading trick, but it runs the simulation instead of the generator (no UI, no textures): set `WorkshopValues`
and the graph by reflection, `new SimulatorProjectile(velocity, lifetime)`, then per tick call `SetCollisionBounds`
and `SetOwnerCenter` (emulating `PlayerPreviewer.DrawProjectile` / `ToSimulationBounds`) and `AI()` (`AI(1f / 60f)`
before step 7: pick the overload by parameter count; create instances with `Instance | Public | NonPublic` binding
flags only: adding `Static` makes `Activator.CreateInstance` see the static constructor too and throw
`AmbiguousMatchException`), and print
`Center`, `Velocity`, `CurrentAdjustedRotation`, `_spin`, `Active` and the nodes that ran (clear the private static
`BehaviorActivity.LastRun` before the tick, read its keys after). Diff the traces of the two DLLs. Scratchpad
`harness` (2026-11-08) does this for 9 scenarios through `SimulatorProjectile`'s public API only (works on builds
before and after the runner refactor) and, with a third argument, also dumps `GenerateProjectileCode()` per scenario.
- Use exact float printing (`ToString("R")`, normalize `-0` to `0`).
- Settings are parameters (parameters.md), so a harness can set them through the properties (key = property name)
  or with `Settings.TrySetValue(key, value, out error)`; run both and diff (scratchpad `codegen3 ... bykey`).
- Rigid body without an image: build a `SpriteSilhouette` through its private `(byte[] rgba, int sheetWidth,
  Rectangle frame)` constructor and set the projectile's private `_silhouette` field after construction.
- Skip `SoundBlock` (SoundEngine needs the game); it doesn't touch the projectile.
- When a refactor changes a convention (as the Y-down switch did), normalize one build's output in the harness and
  detect the build by a type that only exists in one of them.
- When timing changes, compare *when* each node fires per scenario rather than the raw lines (one shifted tick moves
  every later position): scratchpad `edits/firings.py before.txt after.txt` lists each node's firing ticks, the
  death tick and the first differing tick.
- Compile-checking generated code: a harness with the NuGet `Microsoft.CodeAnalysis.CSharp` package compiles each
  PROJECTILE section against `tModLoader.dll`, `FNA.dll`, `ReLogic.dll` plus the runtime's trusted platform
  assemblies, and can load the result and call its methods (scratchpad `statetest`: SendExtraAI -> ReceiveExtraAI
  round trip). A harness that subclasses mod types must keep them out of the class holding `Main` (the type loads
  before the `Resolving` handler exists). Compile with tModLoader's own Roslyn (`Libraries/microsoft.codeanalysis.*`
  4.12.0, referenced by HintPath) and `LanguageVersion.Preview`, as "Build + Reload" does (Core/ModCompile.cs).
- Previewer vs generated code at run time (scratchpad `repeatcheck`): a test block (`MarkBlock`: records
  `ElapsedTicks` in the previewer, writes `ZTrace.Hit(label, LifeTime - Projectile.timeLeft)` in generated code)
  marks what fires. Run the previewer, then compile the generated file and call its hooks in `Projectile.Update`
  order: `AI()`, `OnTileCollide(oldVelocity)` on the ticks the previewer had an impact (true = `OnKill`), then
  `timeLeft--` and `OnKill` at 0. A plain `new Projectile()` works headless; set the ModProjectile's `Entity` by
  reflection (`ModType<Projectile, ModProjectile>.Entity` has an internal setter). Diff the two mark lists.
- Motion, tick by tick (scratchpad `motioncheck`): same set-up as `repeatcheck`, plus a box clip standing in for
  Terraria's tile collision, and it compares `Center`, `velocity`, rotation and spin after every tick with float `==`.
  Give both sides a 0x0 hitbox (previewer: write `default(ProjectileHitbox)` into the private `_hitbox` field by
  reflection, since the constructor clamps to `MinSide` = 1 and `default` skips it; generated `Projectile.width/height`
  after SetDefaults):
  Terraria stores the top-left `position` and the previewer the center, so any other size rounds the two sums
  differently (~1e-7 px). `Main.player` needs `Terraria.Program.SavePath` set (Main's static constructor combines paths
  with it) and a `Player` from `RuntimeHelpers.GetUninitializedObject` (its constructor loads content). Test blocks
  (a steering block that keeps gravity, a Gravity switch) can be declared in the harness itself.
- Conditions are registered by tModLoader while loading, which a harness doesn't do: register the templates by
  reflection first (conditions.md, "Common mistakes").

## Saved with the project (pattern project-save-load.md, DRAFT)
- Every node, link and bundle has a stable `Id` from one counter per graph (`BehaviorGraph.NextId`, saved; given in
  `AddNode` / `AddLink` / `AddBundle`; `Clear` restarts it). Nothing but the serializer reads them yet; edit operations
  (multiplayer, undo) will name "node 4", never an object.
- Order is saved and matters: `Nodes` (the "#2" names), `Links` (sibling run order), `Bundles`.
- Loading never replays `Connect` (a chain wired before its parent reached an event would fail in saved order):
  `BehaviorGraph.Restore(nodes, bundles, links, nextId, nextBundleColor, report)` checks the structure, then
  CanConnect's placement rules from each event, drops what fails (reported, target = draft), then SyncTimelineRepeats.
- A new node kind: give it a kind name in `ProjectReader.FlowNodeKinds` (flow nodes are saved by class name).

## Common mistakes (compile but fail in-game)
- Keeping per-projectile state on the block or link objects: they are shared by every projectile. Declare a state
  slot instead (state-slots.md): the previewer keys it by (owner, slot), the generator gives it a field.
- Iterating `graph.Actions(...)` while the handler changes the graph: materialize with `.ToList()` first.

## Real examples in this repo
- Content/Behavior/*.cs
- Content/UI/ControlPanels/TimelineControlPanel.cs (owner of graph edits), Content/UI/Timeline/BehaviorTimelineView.cs
  (the timeline view: strips + lanes), Content/UI/EventStrips/EventActionStrip.cs
- Content/Behavior/BehaviorRunner.cs (RunNode, RunTimeline, RunAction, OnTileCollide, RunDueWaits, StartRepeat, RunRepeatIfDue;
  behavior-runner.md), Content/Previewer/SimulatorProjectile.cs (HandleImpact, Kill: the host),
  Content/CodeGeneration/WeaponCompiler.cs, Content/CodeGeneration/BehaviorCodeGenerator.cs (EmitNode, AppendAIFlow,
  RepeatStart, AppendRepeatRun, FireTickExpression), Content/Behavior/TickRule.cs (every seconds -> ticks conversion
  and the wait rule), Content/State/ (slots), Content/Behavior/Conditions/ (conditions.md)
