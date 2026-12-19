# Pattern: Timeline bundles and merged timeline guards

Status: DRAFT
Verified on: not yet tested in-game. Compiles on tModLoader TML_2026_09 (2026-11-14). Checked headless: a weapon whose
timeline blocks never share a tick exports byte-identical code (scratchpad `gencheck`, 5 scenarios, against the build
before bundles); scratchpad `gencompile` compiles the generated projectile with Roslyn (tModLoader's own
Microsoft.CodeAnalysis 4.12) against the real tModLoader.dll / FNA / ReLogic, then runs its AI() on a real headless
`Terraria.Projectile` (Main needs `Terraria.Program.SavePath` / `SavePathShared` set first; `ModProjectile.Projectile` is
the `ModType<Projectile>.Entity` property) next to the previewer: 5 scenarios (a repeating bundle of instants, a bundle
with timed members and a chained child, same-tick blocks without a bundle, an order guard): 0 mismatches in Center and
Velocity. Design and status: Plans/Bundles.md.

## Use when
- Several timeline blocks must start (and repeat) together: put them in a bundle instead of setting each by hand.
- Generating timeline code: blocks running on identical ticks are written under one guard.

## Don't use when
- Event strips (On impact, On hit NPC, On death): no bundles there (the event already groups them).
- Lengths: a bundle has none, each timed member keeps its own duration.

## Code
```csharp
BehaviorGraph graph = WorkshopValues.Behavior;
TimelineBundle bundle = graph.AddBundle(startTime, repeat);   // "Bundle 1", "Bundle 2"... (NextBundleName), a copy of the repeat
graph.SetBundle(block, bundle);        // a block straight on the timeline joins: takes the bundle's start and repeat
graph.SetBundle(block, null);          // leaves: keeps what it had
graph.MoveBundle(bundle, seconds);     // every member follows (a lane drag of any member's start needle)
bundle.Repeat.EverySeconds = 0.25f; graph.ApplyBundles();   // edits made outside the graph's methods: sync
graph.RemoveBundle(bundle);            // members stay where they are, unbundled
graph.BundleOf(block); graph.MembersOf(bundle); graph.Bundles;

// Export: the timeline pass and each motion stage
foreach (string code in behaviorCodeGenerator.TimelineCode(actionsInOrder)) builder.AppendLine(code);
```

## Why it works / undocumented details
- Not a runtime concept: `BehaviorGraph.SyncBundles` (first thing in `SyncTimelineRepeats`, so after every link change)
  copies each bundle's `StartTime` onto its members' `ActionBlock.StartTime` and a CLONE of its `Repeat` onto their
  Spawn links' `GraphLink.Repeat` (then mirrored onto the action as before). The runner and the generator read the
  members as if set by hand. Clones: TimelineFit scales every link's repeat, then scales each bundle once and syncs.
- Membership is `GraphLink.Bundle` on the Spawn link; a link no longer from Spawn (event changed, chained, removed)
  drops it at the next sync. `ReplaceAction` to another event makes a new link: the block leaves its bundle.
- The config menu edits drafts: the owner (TimelineControlPanel.ApplyBundleChoice) reads the draft's start BEFORE
  ReplaceAction (the sync then writes the old bundle start onto the edited copy), writes start + repeat into the bundle,
  then SetBundle.
- Merged guards (`BehaviorCodeGenerator.TimelineCode`): same kind and the same `TimelineRepeat.Schedule` (start, window,
  every, count). Greedy: a block joins an earlier group only if, after joining, every pair of blocks whose run ticks
  overlap (windows + end moments, computed over the lifetime's ticks, a precomputed pair matrix) is still written in its
  original order. A group of one is `TimelineActionCode` unchanged (byte-identical exports without shared ticks). Timed
  bodies are taken out of their `ToString()` (window guard + braces, `TimedActionBlock.TimelineWindowGuardText`); a
  block not written that way keeps its own guard. Ends share one `EndCondition` guard after the window guard.
- Colour (2026-11-14 retest): a thin strip (`BehaviourPanelLayout.BundleStripWidth`, beside the needle, over the track's
  inner height) in the bundle's colour on each member's start needle and its ghost repeats, not a band on the bubble
  nor a lane tint (a lane can hold members of different bundles). `TimelineBundle.ColorIndex` is settable: the next
  colour when made, the user picks another in the Bundles popup (a swatch per `BundleColors` entry).
- Comments for beginners: the shared `if` says when it runs ("At 0.5 s (tick 30), then again every 0.25 s until the
  projectile dies (bundle "Pulse")"), each part names its block (`BehaviorGraph.DisplayNameOf`, plus the block type
  when the label differs) and what it does (`ActionBlock.CodeSummary`, the description by default).

- Saved with the project (project-save-load.md): per graph the bundles in order (id, name, start, colour index,
  repeat by key) and `nextBundleColor` as it was; each Spawn link names its bundle by id. On open the bundle wins over
  the members' saved start and repeat (Restore ends with SyncTimelineRepeats).

## Common mistakes (compile but fail in-game)
- Setting a member's `StartTime` or link repeat directly: the next sync puts the bundle's back. Change the bundle.
- Sharing one `TimelineRepeat` object between links: scaling it per member scales it several times.
- Merging non-adjacent blocks without the order check: a repeating block between them that also runs on that tick would
  run after instead of before (the "order guard" scenario).

## Real examples in this repo
- Content/Behavior/TimelineBundle.cs, BehaviorGraph.cs (Bundles, SyncBundles), GraphLink.cs (Bundle), TimelineFit.cs
- Content/UI/BlockConfig/ActionBlockConfigMenu.cs (BuildBundleDropdown), Content/UI/ControlPanels/TimelineControlPanel.cs (ApplyBundleChoice, OpenBundleManager)
- Content/UI/Timeline/TimelineBlockIndicator.cs (bundle drag, colour tag), BundleManager.cs
- Content/CodeGeneration/BehaviorCodeGenerator.cs (TimelineCode, SharedGuardCode), MotionPipelineCodeGenerator.cs
