# Timeline repeat (any block repeats on the timeline)

Status: decided with the user 2026-11-13, built 2026-11-13, not tested in-game (uncommitted, waiting for the user's test).
Why: the user works on the timeline only (never the graph view) and liked how the Damage Pulse repeated; they want any
block to repeat, scalable and visible. Example: a spear that speeds up and slows down until it dies = two Speed blocks
(scale x1.3 at 0.5 s, x0.7 at 1.0 s), each repeating every 1 s.

## Decisions (the user's answers + the ones made while building)

1. **Every timeline block can repeat**, instant and timed (actions linked straight from Spawn). On for all;
   `ActionBlock.CanRepeatOnTimeline` (virtual, true) lets a block opt out where repeating makes no sense. No block opts
   out today.
2. **WHEN, not an option:** the repeat is stored on the placement, the link from Spawn (`GraphLink.Repeat`, a
   `Behavior.TimelineRepeat` with Parameters, cloned like `TriggerLimit`). `BehaviorGraph` mirrors it onto the action
   (`ActionBlock.TimelineRepeat`) in every method that changes links or replaces actions (`SyncTimelineRepeats`), so the
   block's own tick rules (`RunsOnTimelineTick`, `TimelineGuard`, `TimelineWindowCondition`, `WindowEndGuard`) follow it.
   Wired somewhere else (graph view), the repeat stays on the link but doesn't apply.
3. **Settings,** in the block config menu's "When" section under the start / end sliders, Timeline only: "Repeats"
   checkbox; when on: "Until" ("Until it dies" / "N times") beside it, "Every (seconds)" (0.05..10, 2 decimals, default
   1) and, for N times, "Runs in all" (2..50, default 3) side by side. **N counts the first run** ("Runs in all": 3 =
   the first run and 2 repeats). A note line: "6 runs in this 3 s lifetime (every 1 s)".
4. **A timed block repeats its whole window** (start + k * every to start + k * every + duration). "Every" is at least
   the window + 2 ticks (the window's end moment must fall between two cycles): clamped in the run rule, and the menu
   shows "Repeats its whole window: every at least X s" in orange while the chosen value is shorter.
5. **Stateless rule** (`TimelineRepeat.Schedule`, used by the runner and written as the generated guards): start =
   `TickRule.TimelineTick(StartTime)` (truncated); window = EndTick - StartTick (0 for instant); every =
   `TickRule.WaitTicks(seconds)` (rounded, at least 1), at least window + 2 for timed blocks; cycle k = 0.. (or
   0..N-1). Instant: runs on `start + k * every`; timed: `(t - start) % every <= window`; generated:
   `elapsedTicks >= S && (elapsedTicks - S) % E == 0 [&& elapsedTicks < S + N * E]`. Nothing to count, nothing to sync.
   A non-repeating block generates exactly the old guards (byte-identical exports).
6. **Window end per cycle:** a timed block's end moment (Follow Cursor's "When it ends") runs after EVERY cycle's window.
   And a repeating timed block's state slots go back to their initial values there (`StateSlot.ResetIn` in the runner,
   `GeneratedStateFields.ResetAssignment` in the export), so each cycle sets up like the first (Orbit's start angle,
   Follow Cursor's start speed). Timeline-pass timed blocks get the same end moment now (it was stage blocks only).
7. **Lane ghosts:** fainter copies of the needle (instant) or of the duration bar + needle (timed) at every later run
   within the lifetime (`TimelineBlockSlider.DrawSelf`, behind the real needles). Closer than 6 px apart they become thin
   ticks a third of the track high, at most one per pixel ("every 0.1 s over 60 s" = 600 runs on ~400 px: one tick per
   pixel). Not interactive.
8. **Damage Pulse removed:** a Splash Burst with Repeats replaces it (checked headless: first splash on the start tick,
   then every N ticks, the same lives lost).
9. **TimelineFit:** when a shorter lifetime shrinks the blocks, "Every" shrinks by the same factor, so the pattern keeps
   its shape (then clamped by its minimum).
10. **Graph view:** an action node on the Spawn event shows "at 0.5s, again every 1s (3 in all)" as its subtitle.

## Deferred

- Dragging the first ghost to change "Every": not built (the ghosts are drawn by the lane, not elements; a draggable
  ghost would need its own element per block). Change "Every" in the config menu. Post-launch, only if needed (the user, 2026-11-13).
- Delay on the timeline (the other half of the TODOS entry): post-launch, only if needed (the user, 2026-11-13: repeat covers it).
- A Freeze followed later in timeline order by another Override block in the same tick (overlapping windows): the
  runner keeps the frozen rotation (RotationFollowsMotion false) while the export rotates with the non-zero velocity.
  Pre-existing (not caused by repeats, but repeats make overlaps likelier). FIXED 2026-11-13: Freeze has the last
  word (`ActionBlock.HasFinalWord`, run after the other overrides in `MotionPipeline.StageActions` on both sides).
- The config menu's options section gets less room when Repeats is on (it scrolls): see the room numbers in the report.
- No save/load exists yet; `TimelineRepeat` is cloned with the link like `TriggerLimit` and will be saved with it.
