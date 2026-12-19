# Timeline bundles + merged timeline guards (2026-11-14)

Background: TODOS.md "Release decisions", the bundle note and its 2026-11-14 sub-bullet. Branch `feature/new-blocks`,
not committed (the user tests first).

## Design (the user's answers)

- **A bundle** is a named moment on the timeline: a **start time and a timeline repeat** (Every, Until it dies / N runs,
  the same `TimelineRepeat`). No durations: each timed member keeps its own length (a 0.1 s and a 2 s block start
  together).
- **Timeline only.** No bundles on the event strips ("the events are already a sort of bundle"). Per timeline: the coming
  After death timeline gets its own later.
- **Joining:** a timeline block's config menu has a Dropdown by its start time: "No bundle" / each bundle as
  "Name (1.50 s)" / "+ New bundle". "+ New bundle" creates one at the block's current start and repeat, auto-named
  "Bundle 1", "Bundle 2"... Joining sets the block's start and repeat to the bundle's. While in a bundle, the block's
  start and repeat controls edit the bundle (every member follows). Leaving = "No bundle"; the block keeps its time.
- **Lanes:** dragging any member's start needle moves the whole bundle (every member, and their ghost repeats). A
  bundle's needles share a colour tag. Each timed member keeps its length.
- **Managing:** a "Bundles" button next to "+ Automation" opens a popup: pick a bundle, rename it, set its time and
  repeat, delete it (deleting keeps the blocks where they are, unbundled).
- **Lifetime:** TimelineFit (a shorter lifetime shrinks the blocks) keeps bundles together: the bundle moves, its members
  follow.
- **Storage:** `BehaviorGraph.Bundles`; membership on the Spawn link (`GraphLink.Bundle`, like `GraphLink.Repeat`);
  `BehaviorGraph.SyncBundles` (called with SyncTimelineRepeats) copies each bundle's start and repeat onto its members.
- **Runtime:** the previewer, the interpreter and the export behave exactly as if each member had that start and repeat
  set by hand. A bundle is a UI convenience, not a runtime concept.

## Export: merged guards (every weapon)

- Timeline blocks firing on identical ticks share ONE guard: instants with the same start tick and repeat schedule;
  timed blocks only with an identical window and schedule (their end moments share one end guard too).
- Order kept: a block joins an earlier group only when no block between them (in today's emission order) can run on any
  tick it runs on (checked over the lifetime's ticks), so every tick runs the same code in the same order as today.
  State fields, end-moment code (CycleEndCode), the velocitySet claim and chained children are the same text, moved
  inside the shared guard.
- A lone block's code is exactly today's (no new comments): a weapon whose blocks never share a tick exports byte-identical.
- Comments (for beginners): the shared `if` says when it runs in plain words, e.g.
  `// At 1.50 s (tick 90), then every 0.25 s until the projectile dies (bundle "Pulse")`; every part inside says which
  block it is (its label) and what it does (`ActionBlock.CodeSummary`).

## Plan

1. This file.
2. Model: `Behavior/TimelineBundle.cs` (Name, StartTime, Repeat, ColorIndex), `BehaviorGraph.Bundles` / `AddBundle` /
   `RemoveBundle` / `BundleOf` / `SetBundle` / `MoveBundle` / `SyncBundles` / `NextBundleName`, `GraphLink.Bundle`;
   leaving the timeline (event change, chaining, removal) drops the membership.
3. TimelineFit: scale each bundle once, then sync.
4. Config menu: the bundle Dropdown in the When section; start / repeat edit the bundle on confirm; request carries
   the choice (`BlockConfigRequest.BundleDraft`); TimelineControlPanel applies it.
5. Lanes: start-needle drag of a member moves the bundle (clamped so every member stays inside the lifetime); colour
   tag on bundled needles / bars; hover names the bundle.
6. Bundles popup (`UI/Timeline/BundleManager`): list + editor (name, start, repeat via ParameterEditor, delete), from a
   "Bundles" button beside "+ Automation".
7. Export: merged guards (BehaviorCodeGenerator.TimelineCode for the pass and each motion stage), plain-words
   comments, `ActionBlock.CodeSummary`.
8. Checks: gencheck byte-identity (no shared ticks); a compile + run harness (Roslyn against tModLoader.dll, real
   `Projectile` headless) comparing the previewer with the generated AI() tick by tick, with a bundle that repeats and
   has a timed member.
9. Docs: pattern `timeline-bundles.md` (DRAFT) + SKILL.md row, timeline-repeat.md / code-generation.md notes,
   CLAUDE.md, this file's status.

## Save/load later

Per graph: the bundle list (Name, StartTime, the repeat's parameters by key like TimelineRepeat, ColorIndex: the user
can pick it in the Bundles popup, so it is saved as chosen, an index into BehaviourPanelLayout.BundleColors), in order;
also the graph's next auto colour (`_nextBundleColor`), or recompute it as the highest saved ColorIndex + 1.
Per Spawn link: the index of its bundle (or none), saved with the link's other data (its repeat). On load: rebuild
the bundles, set `GraphLink.Bundle`, then `SyncBundles` (the bundle wins over a member's saved start and repeat).

## Status / what's left

- [x] 1. Plan file.
- [x] 2. Model: TimelineBundle, BehaviorGraph.Bundles / AddBundle / SetBundle / MoveBundle / RemoveBundle / ApplyBundles / SyncBundles / BundleOf / MembersOf / NextBundleName, GraphLink.Bundle.
- [x] 3. TimelineFit: each bundle scaled once, then synced.
- [x] 4. Config menu: bundle Dropdown above Start (s); BlockConfigRequest.BundleDraft / NewBundleDraft; TimelineControlPanel.ApplyBundleChoice (start read before ReplaceAction).
- [x] 5. Lanes: a member's start-needle drag moves the bundle (clamped so the longest member fits); colour band on bundled start bubbles; hover names the bundle.
- [x] 6. Bundles popup: BundleManager (list | name, start, repeat via ParameterEditor, members, Delete / Close) from a "Bundles" button beside "+ Automation".
- [x] 7. Export: BehaviorCodeGenerator.TimelineCode / SharedGuardCode (order check over the lifetime's ticks), plain-words comments, ActionBlock.CodeSummary (Speed, Freeze, Sound override it).
- [x] 8. Checks: gencheck byte-identical (5 scenarios, no shared ticks) vs the build before bundles; gencompile (scratchpad): Roslyn compile against tModLoader.dll + the generated AI() run on a real headless Projectile vs the previewer, 5 scenarios (repeating bundle of instants, bundle with timed members + a chained child, same-tick blocks without a bundle, the order guard): all compile, 0 mismatches.
- [x] 9. Docs: pattern timeline-bundles.md (DRAFT) + SKILL.md row, timeline-repeat.md, code-generation.md, CLAUDE.md.

- [x] 10. Retest fixes (2026-11-14, after WIP a125391): a strip beside each bundled needle (and its ghosts) instead of
  the bubble band; a colour choice per bundle in the popup; needles 4 px (ghost ticks 2 px).

Left / uncertain (2026-11-14): nothing tested in-game. The default-forces replacers' guards in AppendStages (one `if` per
block that replaces gravity) are not merged. Joining a bundle whose start leaves a timed member past the lifetime isn't clamped (TimelineFit only runs
on lifetime edits).
