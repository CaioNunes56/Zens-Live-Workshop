# Pattern: Timeline repeat (a timeline block runs again every N seconds, stateless)

Status: DRAFT
Verified on: not yet tested in-game. Introduced 2026-11-13 (Plans/TimelineRepeat.md). Headless (scratchpad `nb/wh`):
the spear (two repeating Speed scales + a chained Teleport, two projectiles), repeating Freezes (one clamped to its
window), a repeating Orbit (state reset per cycle), a repeating Follow Cursor (end moment per cycle) + a repeating
Gravity Toggle, and a repeating Splash Burst: previewer == interpreter to float rounding, interpreter == compiled export
bit for bit; every older scenario gives identical traces and byte-identical generated code.

## Use when
- A block on the timeline should run again: every N seconds, N times or until the projectile dies.
- You add a rule that asks "does this timeline block run on tick t" or writes a timeline guard: go through
  `ActionBlock.TimelineSchedule`, never `StartTick` / `EndTick` alone.

## Don't use when
- Repeating something reached from another event or a chain: that is the graph's Repeat flow node (behavior-graph.md).

## Code
```csharp
// Storage: the placement (link from Spawn), not the block's options.
link.Repeat = new TimelineRepeat { Repeats = true, EverySeconds = 1f /*, Until = RepeatUntil.Times, Times = 3 */ };
graph.SetRepeat(block, repeat);            // or AddAction(block, Spawn, limit, repeat) / ReplaceAction(..., repeat)
// BehaviorGraph.SyncTimelineRepeats mirrors it onto block.TimelineRepeat (Spawn links only) after every link change.

// The one rule (Behavior/TimelineRepeat.cs), used by the block's own members:
TimelineRepeat.Schedule s = block.TimelineSchedule;   // start, window (EndTick - StartTick, 0 instant), every, count
s.RunsOn(t);               // runner: InstantActionBlock / TimedActionBlock.RunsOnTimelineTick
s.IsEndTick(t);            // runner: TimedActionBlock.IsWindowEndTick (each cycle's end moment)
s.Condition("elapsedTicks");     // generated: TimelineGuard / TimelineWindowCondition
s.EndCondition("elapsedTicks");  // generated: WindowEndGuard
s.CycleStarts(lifetimeTicks);    // UI: the lane's ghosts, the menu's "N runs in this lifetime"
```
Generated guards (non-repeating blocks keep their old `== S` / `>= S && <= E` guards):
```csharp
if (elapsedTicks >= 30 && (elapsedTicks - 30) % 60 == 0)                          // instant, every 1 s until it dies
if (elapsedTicks >= 12 && (elapsedTicks - 12) % 60 <= 18 && elapsedTicks < 192)   // timed window, 3 runs in all
if (elapsedTicks >= 55 && (elapsedTicks - 55) % 120 == 0) // Orbit Block: its window is over  (+ slots reset)
```

## Bundles (2026-11-14, timeline-bundles.md)
A bundled block's repeat is a copy of its bundle's (`BehaviorGraph.SyncBundles` writes it on every link change): edit
the bundle, not the link. TimelineFit scales each bundle once. In the export, blocks with the same schedule share one
guard (`BehaviorCodeGenerator.TimelineCode`).

## Why it works / undocumented details
- **Stateless:** the tick alone decides (no counters), so every machine computes the same runs and nothing is synced.
- **Ticks:** start truncated (`TickRule.TimelineTick`), every rounded and at least 1 (`TickRule.WaitTicks`); a timed
  block's every is at least window + 2 ticks (`TimelineRepeat.MinEveryTicks`): cycles never overlap and the end moment
  (window + 1) never falls inside the next window, so the runner's "else end moment" and the generated separate `if`
  agree.
- **N counts the first run** (`TimesParameter` "Runs in all", 2..50).
- **End moment per cycle** (`TimedActionBlock.HasCycleEnd`): `OnWindowEnd` / `WindowEndStatements`, and for a repeating
  block every state slot back to its initial value (`StateSlot.ResetIn`, `GeneratedStateFields.ResetAssignment`), in the
  runner's `RunCycleEnd` (timeline pass and motion stages) and `BehaviorCodeGenerator.CycleEndCode` (written right after
  the block's window code by `TimelineActionCode`).
- **Opt out:** `ActionBlock.CanRepeatOnTimeline` (virtual, true): the menu hides "Repeats" and the schedule ignores the
  repeat.
- **TimelineFit** scales `EverySeconds` with the blocks; the graph view's action subtitle shows "again every 1s".

## Common mistakes (compile but fail in-game)
- Testing `elapsedTicks == StartTick` (or the window) directly in a new rule: repeats are then ignored on that side
  only. Use the schedule.
- Keeping per-cycle state in a repeating timed block without slots: it would not start over each cycle. Use state slots
  (they are reset at each cycle's end).
- Changing a link without `SyncTimelineRepeats` (new BehaviorGraph mutators must call it): the block keeps an old repeat.

## Real examples in this repo
- Content/Behavior/TimelineRepeat.cs, GraphLink.cs (`Repeat`, `IsTimelineLink`), BehaviorGraph.cs (`SetRepeat`,
  `RepeatOf`, `SyncTimelineRepeats`), BehaviorRunner.cs (`RunCycleEnd`), TimelineFit.cs
- Content/ActionBlocks/ActionBlock.cs (`CanRepeatOnTimeline`, `TimelineRepeat`, `TimelineSchedule`, guards, `HasCycleEnd`)
- Content/CodeGeneration/BehaviorCodeGenerator.cs (`TimelineActionCode`, `CycleEndCode`), GeneratedStateFields.cs
  (`ResetAssignment`), Content/State/StateSlot.cs (`ResetIn`)
- Content/UI/BlockConfig/ActionBlockConfigMenu.cs (`BuildRepeatSection`, `FitTimingArea`), BlockConfigRequest.cs
  (`RepeatDraft`), Content/UI/Timeline/TimelineBlockSlider.cs (ghosts), Content/UI/GraphView/BehaviorGraphView.cs
  (`ActionSubtitle`)
