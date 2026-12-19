# Behaviour control panel (block groups, growing event strips, new lanes)

Status: BUILT and tested in-game 2026-11-12 (works), with the follow-up tweaks in "Changes after the first look". Sketch: `Plans/BehaviourControlPanelNewDesign.png`.
Written by a `tmod-expert` (Fable) pass that read the code; the user answered section 7 on 2026-11-12 (below; it
overrides the text further down where the two differ). Part of the arena UI redesign (TODOS.md: "The arena UI layout
is very messed up at half the screen width").

## Changes after the first look (the user, 2026-11-12, overrides the sections below)

- **Block groups**: not an accordion. Each header opens / closes its own group, any number open at once; an open
  group is exactly as tall as its rows of buttons (`ActionBlockPicker.HeightForBlocks`), the column (a `UIList`)
  scrolls only when the open groups don't fit. All groups start open; the open set is remembered while the game runs.
  Replaces section 2.1's "one open, filling child" and Q3.
- **Lanes bigger, same proportions** (the counters were too small with the UI scale forced to 100 % in the arena):
  every lane size is a base value x `BehaviourPanelLayout.LaneScale` (1.35): track, overhang, boxes, bubble, text
  scales, grip. Ticks and the needle stay 2 / 1 px lines.
- **Lane icon padding**: the block icon sits centred in a square cell `LaneIconPadding` larger on every side.
- **Event strips**: no scrollbar drawn (vanilla draws the handle ~20 px wide whatever the bar's width, so it spilled
  onto the next strip); past `MaxStripRows` they scroll with the mouse wheel only. Replaces section 2.2's scrollbar.

## Decisions (the user, 2026-11-12)

Section 7's recommended answers for all questions, except:

- **Q9 (overlapping bubbles of a timed block)**: the recommended option A, chosen after an explanation: the bubbles
  overlap, the end knob on top.
- **Q11, the remove-lane button**: semantics as recommended (removes every block of the lane's type on the timeline,
  no confirmation), but it keeps today's button icon (`TextureFetcher.RemoveLaneButton`); "del" in the sketch was only
  a placeholder. Section 2.3 item 3 updated.

## 0. What the sketch maps to today

| Sketch | Today (class) | Fate |
|---|---|---|
| Left column, "BlockType 1..4" expandable labels, a grid of blocks under the open one | `ActionBlockPicker` (one flat `UIGrid` of every `ActionBlockButton`, 3 columns, scrollbar), sized `ActionBlockPicker.WidthForColumns(3)` = 125 px, in a sidebar `UIElement` built by `TimelineControlPanel` | new `BlockGroupPicker` (section 2.1); `ActionBlockButton` reused unchanged; `ActionBlockPicker` becomes the per-group grid |
| "graph view" at the column's bottom | `TimelineControlPanel._viewToggle` (`LabeledButton`, `VAlign = 1`, swaps `_timelineView` / `_graphView` in `_overlayHost`, keeps the previewer on top) | reused as is |
| "on impact / onhitNPC / onDeath" strips that grow instead of scrolling | `EventActionStrip` x3 in a `Row` (fixed `StripHeight` = one button row, `ScrollRefreshingGrid` + 10 px scrollbar, `PlacedBlockButton` per link, empty / "N in graph view" texts, title hover text) | changed: height from the content (section 2.2) |
| "lifetime lanes": "active: N" box, lane, "del" at the side | `TimelineLane` (28 px: a 20 %-wide left panel with a `ScaledIcon` + count `UIText` + `ScaledIcon(TextureFetcher.RemoveLaneButton)`, an 80 %-wide right panel with `TimelineTrack`) in a `UIList` + `UIScrollbar` | changed: a `Row` of three parts (section 2.3) |
| track padding, separators inside the outline, whole timeline visible | `TimelineTrack.DrawTimeDivisions` (5 majors at 0..0.8 + one at `Left = 1f`, 5 minors per major, `TimelineDivision` = a 10 px wide bar) and `TimelineBlockSlider` both at 0..100 % of the panel, so the last tick and its label stick out | changed: `TimelineTrack` gets an inner `TrackPadding`, `TimelineScale` picks the ticks (section 2.4) |
| needle + counter "1.23" overflowing the track's bottom | `TimelineBlockIndicator`: a 10 px knob bar drawn in `block.DisplayColor`, value text "1.5s" (0.6 scale) to its right, drag / double-click / right-click; `TimedBlockIndicator` = two of them + a translucent bar | changed: needle + bubble (section 2.5), same mouse behaviour |
| (not drawn) previewer box over the view in the menu | `TimelineControlPanel.AttachPreviewer`, `bottomReserve` = the knob strip | unchanged |

Nothing in the sketch touches the behaviour graph, the config menu, the graph view or codegen: this is a view change
over `WorkshopValues.Behavior` plus one new piece of block data (the group).

## 1. Block groups as data

There is no group / category concept today: `ActionBlock` has `UseType` (Instant / Timed / Impact, the border colour),
`MotionStage` and `SupportedEvents`; `ActionBlockLoader` is a flat list (index = `Type`). Options:

- **A. The block declares its group** (recommended): `Content/ActionBlocks/BlockGroup.cs`: `enum BlockGroup` (members
  numbered 0.. like `WeaponRarity`, since `Enum.GetValues` sorts unsigned) + `static class BlockGroupInfo` with
  `Label(BlockGroup)` and `Description(BlockGroup)` (the header's hover text), order = enum order. `ActionBlock` gets
  `public abstract BlockGroup Group { get; }` next to `MotionStage` (abstract, so a new block can't land in a silent
  "Other" bucket; it is one line per block). `ActionBlockLoader.GetTemplates(BlockGroup group)` + `GroupsInUse()` (groups
  with at least one block, in enum order) so the picker never shows an empty group. Proposed groups and members (4,
  matching the sketch's four labels):

  | Group | Label | Blocks today |
  |---|---|---|
  | `Motion` | "Motion" | Speed, Freeze, Recall, Teleport |
  | `Collision` | "Collision" | Bounce |
  | `Appearance` | "Appearance" | Transform |
  | `Audio` | "Audio" | Sound |

  The name is `BlockGroup`, not "category": pattern `action-blocks.md` already uses "block category" for the
  `UseType` kinds (`ImpactActionBlock`), and the two must not be confused.
- **B. Group = `UseType`**: no new data, three groups (Instant: Speed, Teleport, Sound, Transform; Timed: Freeze,
  Recall; Impact: Bounce), already colour-coded by the border. Rejected: it groups by *when* a block runs, not by
  what it does, and the sketch has four labels.
- **C. Group = `MotionStage`**: meaningless to the user (None / Steering / Override...). Rejected.

Roadmap fit: TODOS "Timeline design: make the block buttons also act as a filter that lifts their lanes to the top"
becomes "click a group header to filter lanes" later; nothing here blocks it.

## 2. UI pieces

All sizes go in one new static class `Content/UI/ControlPanels/BehaviourPanelLayout.cs` (CLAUDE.md: no new magic
numbers), replacing the constants spread over `TimelineControlPanel`, `EventActionStrip`, `TimelineLane`,
`TimelineBlockIndicator`, `TimelineDivision`. Numbers below are the proposed starting values.

### 2.1 `BlockGroupPicker` (new, `Content/UI/BlockPicker/`)

The left column: a `UIPanel` holding a `StackPanel` (`ChildGap` 4) of, per group in `GroupsInUse()`, a
`LabeledButton(label, columnWidth, HeaderHeight 26, 0.8)` header; under the open header the group's
`ActionBlockPicker` (today's grid, now built from `GetTemplates(group)`, logging removed) as the StackPanel's
**filling child** (`InsertFillingChild`), so it takes whatever height the headers leave and scrolls only if the group
has more blocks than fit. Accordion = one open group at a time, which is exactly the StackPanel's one-filling-child
rule: opening another group = `Clear()` + rebuild the stack. States: open header `Selected = true` (gold); hover =
`LabeledButton`'s hover colour + `Main.instance.MouseText(Description)`; a header with no blocks never exists. The
column width stays `ActionBlockPicker.WidthForColumns(3)` (125 px) so three buttons fit as today. Event
`BlockPicked(ActionBlock)` forwarded from the grids (ui-child-events). The "Graph view" toggle stays where it is, under
the column, outside its panel, as in the sketch.

### 2.2 `EventActionStrip` grows with its content

Keep the panel, the title area, the `ScrollRefreshingGrid` of `PlacedBlockButton`s (it already wraps) and the texts.
Change: the strip no longer has a fixed `StripHeight`. New `float FitHeight()`: from its own inner width (valid after a
layout pass, `ui-dimension-timing.md`) it computes `columns = max(1, floor((buttonsWidth + gap) / (ButtonSize + gap)))`,
`rows = clamp(ceil(count / columns), 1, MaxStripRows)` and sets `Height = rows * ButtonSize + (rows - 1) * gap +
2 * padding`; the scrollbar is only shown (width > 0) when `count` needs more than `MaxStripRows` (3), so the strip is
"the current design that grows" up to a cap and scrolls past it (section 7, Q4). The strip's inner title/buttons `Row`
has `AutoHeight = false` and fills the height.

Who drives it: the strips sit in a `Row` (equal shares, as today) whose height must be the tallest strip, and the lanes
start under it. New `BehaviorTimelineView : UIElement` (`Content/UI/Timeline/`, extracted from
`TimelineControlPanel`: the strip row, the lanes `UIList` + scrollbar, `RebuildLanes`'s view half) overrides
`Recalculate`: `base.Recalculate()` (now the strips know their widths), each strip `FitHeight()`, the row's height =
the tallest, the lanes' `Top` / `Height` = below it (minus the menu's `bottomReserve`), then `base.Recalculate()` once
more when anything changed. Same approach as `StackPanel.Recalculate` / `Row.ApplyStack` (a parent sizing children
after its own base pass), one level higher. `TimelineControlPanel` keeps what it does now: the sidebar, the
graph-view swap, the previewer attach, the config requests and the graph edits.

### 2.3 `TimelineLane` as a `Row`

`Row(LaneGap 6)` with `AutoHeight = false`, `Height = LaneHeight`:

1. **Active box** (fixed `ActiveBoxWidth` 104 px): a `UIPanel` (padding 2) with a `Row`: `ScaledIcon(block texture,
   IconSize 24)` + `UIText("active: N", 0.7)`, hover text = the block's `BlockName` + "N on the timeline". N = the
   lane's block count (today's `_blockAmount`; see Q1 for what "active" means).
2. **Track** (filling child): a `UIPanel` (padding `TrackPanelPadding` 2, height `TrackHeight` 30) with the
   `TimelineTrack` inside. The lane element is taller than the panel (`LaneHeight = TrackHeight + BubbleOverhang`,
   ~44 px) so the knob bubbles that hang below the panel's outline still lie inside the lane's own rectangle: the
   lanes `UIList` clips to its children's bounds, nothing may stick out of the lane element itself.
3. **Remove button** (fixed `DeleteWidth` 44 px, `TrackHeight` tall), at the side of the track: today's icon
   button (`TextureFetcher.RemoveLaneButton`, decided by the user: "del" in the sketch was a placeholder), hover
   "Removes every <block> on the timeline", `OnLeftClick` -> `RemoveRequested` (same handler as today:
   `TimelineControlPanel.RemoveLane` removes the lane's type's actions sitting directly on the timeline).

Lanes keep their `UIList` + `UIScrollbar` (many lanes still scroll); `ListPadding = LaneSpacing` (2 -> 4).

### 2.4 Track padding and scale

`TimelineTrack`: the division/knob container is inset by `TrackPadding` (12 px) on both sides, so `0 s` and the last
tick sit inside the outline and the last label is right-aligned on its tick instead of spilling out; the
`TimelineBlockSlider` is sized to the same inset container, so `TimelineBlockIndicator`'s drag math
(`_parentSlider.GetDimensions()`, percentage of the slider's width) is unchanged and 0..Lifetime now maps to the
padded width. New `TimelineScale` (static rule, `Content/UI/Timeline/`): `For(lifetimeSeconds)` -> (major step, minor
step): whole seconds / 0.25 s while the lifetime is <= `WholeSecondsUpTo` (10 s), else `Lifetime / 5` and `/ 25` as
today, so the labels read "0s 1s 2s 3s" like the sketch. `TimelineDivision` draws thinner bars (`MajorTickWidth` 2,
`MinorTickWidth` 1; TODOS: "very wide segments") with a larger label (`LabelTextScale` 0.5 -> 0.7; TODOS: "time string
is very small"), label below the tick inside the track.

### 2.5 Needle + counter (`TimelineBlockIndicator`)

Same element, new look: `Width = BubbleWidth` (40 px), `Left = Dim.Of(-BubbleWidth / 2, value / Lifetime)` so the
needle is centred on the time (today the knob's left edge is on it: a 5 px bias). `DrawSelf`: a `NeedleWidth` (2 px)
`MagicPixel` bar in `block.DisplayColor` over the track's height (the needle colour IS the old knob colour:
`ActionBlock.DisplayColor`, default `Color.Red`, picked in the config menu's `ColorSwatch`es; Q6), then the bubble: a
`Utils.DrawInvBG` box `BubbleWidth x BubbleHeight` (16 px) hanging `BubbleOverhang` (10 px) below the panel, with the
value `UIText` ("1.23": two decimals, `CultureInfo.InvariantCulture`, no unit since the axis has it) and a "|||" grip
drawn as three 1 px lines (or in the texture later). The whole element (needle column + bubble) is the mouse target,
as the 10 px knob is now: drag (3 px threshold), double-click = config menu, right click = delete, hover text
"START: 1.23s" kept. `TimedBlockIndicator` keeps its translucent `DisplayColor * 0.4` bar between the two needles and
its own double-click; the end knob is appended last so it wins hit-testing when the two bubbles overlap (Q9).

### 2.6 Hosts: menu (`FullScreen`) and arena (`ArenaLeftPart`)

One layout, pixel-sized, so it scales with the UI scale in the menu and is exact at the arena's forced 100 %. Numbers
(`WorkshopWindow`: 50 px selector, 12 px panel padding; sidebar 125 + 8 gap):

| | Window | Overlay area (strips + lanes) | Each of 3 strips |
|---|---|---|---|
| Menu 1080p (90 % x 80 %) | 1728 x 864 | ~1570 wide | ~520 px: title 84 + ~13 buttons per row |
| Arena 1080p (half screen - 2 x 10) | 940 x 1060 | ~780 wide | ~255 px: title + 4 buttons per row |
| Arena 720p | 620 x 700 | ~460 wide | ~150 px: title + 1 button per row |

The side-by-side strips are the one thing that doesn't survive 720p in the arena: proposed rule, the strip's title
moves above the buttons (a `StackPanel` instead of a `Row` inside the strip) when the strip is narrower than
`TitleBesideMinWidth` (200 px), decided in the same `Recalculate` as the height (Q5). Everything else differs only by
`bottomReserve` (menu: `PlayerPreviewerBox.MinVisibleStripHeight` kept free under the lanes and the graph view; arena:
0), exactly as today. Lane budget: arena 720p ~600 px of overlay minus one-row strips (40) = ~12 lanes before scrolling.

## 3. Files

- Added: `Content/ActionBlocks/BlockGroup.cs` (enum + `BlockGroupInfo`); `Content/UI/BlockPicker/BlockGroupPicker.cs`;
  `Content/UI/Timeline/BehaviorTimelineView.cs`, `TimelineScale.cs`; `Content/UI/ControlPanels/BehaviourPanelLayout.cs`
  (constants); pattern `ui-accordion.md` (DRAFT: expandable sections as a StackPanel with one filling child) + its
  SKILL.md row.
- Changed: `Content/ActionBlocks/ActionBlock.cs` (`Group`), the 7 blocks in `Blocks/` (one line each),
  `ActionBlockLoader.cs` (`GetTemplates(group)`, `GroupsInUse`); `Content/UI/BlockPicker/ActionBlockPicker.cs` (per
  group, no `TempLog2` logging: TODOS cleanup); `Content/UI/ControlPanels/TimelineControlPanel.cs` (sidebar =
  `BlockGroupPicker`, view = `BehaviorTimelineView`); `Content/UI/EventStrips/EventActionStrip.cs` (`FitHeight`,
  title placement); `Content/UI/Timeline/TimelineLane.cs`, `TimelineTrack.cs`, `TimelineBlockSlider.cs`,
  `TimelineBlockIndicator.cs`, `TimedBlockIndicator.cs`, `TimelineDivision.cs`; `Content/UI/TextureFetcher.cs`
  (`RemoveLaneButton` dropped if unused); docs `CLAUDE.md` (ActionBlocks, BlockPicker, Timeline, EventStrips lines),
  `TODOS.md` (segments / time string / icon clipping lines, the arena layout line); patterns `action-blocks.md`
  (the `Group` member in the template and the "new block" checklist; "block category" wording kept for UseType
  kinds), `ui-scroll-grid.md` (real examples: the strip's capped grid), `ui-drag-handle.md`, `ui-double-click.md`,
  `ui-item-button-clicks.md`, `ui-child-events.md`, `behavior-graph.md` (wherever they name the changed classes),
  `ui-dimension-timing.md` (the parent-measures-then-recalculates case).
- Removed: `Content/UI/BlockPicker/ProjectileTimeline.cs` (unreferenced legacy), `TimelineLane.DrawTimeDivisions`
  (dead, commented-out duplicate of the track's).

Patterns: VERIFIED `in-game-ui.md` (which host covers what; hit-testing order), `ui-group-box.md` (StackPanel
`ContentHeight` / filling child rules); DRAFT `ui-factory-layout`, `ui-scroll-grid`, `ui-drag-handle`,
`ui-double-click`, `ui-item-button-clicks`, `ui-child-events`, `ui-dimension-timing`, `ui-container-insertchild`,
`ui-hit-testing`, `action-blocks`. `ui-text-input.md` (VERIFIED) only if Q7 makes the counter editable.

## 4. Unproven in-game for this use (nothing invented: every member is in the repo or a pattern)

- A `Recalculate` override that sizes the strips from their laid-out width and then runs `base.Recalculate()` a
  second time (same shape as `StackPanel` / `Row`, but at the view level and with `UIGrid` children); a `UIGrid`
  given its height from outside with a 0-wide scrollbar.
- The knob bubble hanging below the track panel but inside the lane element: `UIList` clipping is per the list, the
  lane must be tall enough (section 2.3); if the bubble is still cut, the lane gets `OverflowHidden = false` to check.
- Overlapping needle elements: "last child first" hit-testing (described in `in-game-ui.md`) decides which bubble a
  click reaches; `ui-drag-handle.md`'s UNVERIFIED note on `Main.MouseScreen` vs a non-100 % UI scale applies in the
  menu (the arena is at 100 %).
- Text widths ("active: 12" at 0.7 scale in a 104 px box, "Appearance" in a 125 px header) are guesses: checked by eye.
- `Enum.GetValues` order for `BlockGroup` (numbered members, as `WeaponRarity`).

## 5. Out of scope (noted, not proposed here)

- Lanes lit while the previewer runs them (`BehaviorActivity` does it for graph nodes; lanes could too: Q1).
- Group header as a lane filter (TODOS "Timeline design").
- The "slider off view when the lifetime is shorter than a block's default start" TODO: the knob is clamped at the
  right edge today because `Left = value / Lifetime` > 1; the fix (clamp the drawn position and tint the bubble, or
  clamp `StartTime` on rebuild) touches graph data and is a separate small change.
- The tab says "Behaviour" while the type is `ControlPanelType.LifeTime` / `TimelineControlPanel`: a rename pass.

## 6. Test in-game (once built)

Menu and arena (both at 1080p; arena also at 1280 x 720): the column shows Motion / Collision / Appearance / Audio,
one open with its blocks, clicking another swaps, the toggle still swaps to the graph view and back; a picked block
still opens the config menu and lands on its lane / strip; adding 7+ blocks to On impact grows the strip to 2-3 rows,
the lanes move down, past the cap a scrollbar appears; a lane shows "active: N", the del button removes it; the 0 s
and last ticks sit inside the track with their labels; dragging a needle moves it with the counter following,
double-click opens the config, right click deletes; a timed block shows two needles and the bar; the menu previewer
still slides over the view with its knob strip free; the arena's uncovered right half still takes game clicks.

## 7. Open questions for the user (recommended answer first)

1. **What does "active: N" mean?** Recommended: N = the number of blocks in that lane (today's count), nothing
   more; the word "active" stays as drawn and the hover text names the block. Alternatives: N = blocks currently
   running in the previewer (needs `BehaviorActivity` wired to lanes: a later step), or drop the word for "x N".
2. **Block groups: which, and who defines them?** Recommended: option A, each block declares `Group` (abstract),
   four groups Motion / Collision / Appearance / Audio with the members in section 1. Alternatives: group = `UseType`
   (three groups, no new data), or a group table in `ActionBlockLoader`.
3. **Collapse behaviour.** Recommended: exactly one group open at a time (accordion, the StackPanel's one filling
   child), the first group open when the panel opens, the last open group remembered in a static of
   `BlockGroupPicker` while the game runs (the panel is recreated on every tab switch), clicking the open header
   does nothing. Alternative: several open at once, each grid sized to its rows (no filling child; more layout code).
4. **Strips growing vs the lanes.** Recommended: a strip grows up to `MaxStripRows` = 3 rows, then its scrollbar comes
   back; the strip row is as tall as the tallest strip; the lanes take the rest and scroll as today. Alternative:
   no cap and the whole overlay scrolls (then a lane can scroll out of view behind the previewer knob in the menu).
5. **Strip title placement when narrow.** Recommended: title beside the buttons as drawn when the strip is >= 200 px
   wide, above them when narrower (arena at 720p). Alternatives: always above (simpler, less like the sketch), or
   stack the three strips vertically in the arena (costs lane space).
6. **Needle colour.** Recommended: `ActionBlock.DisplayColor` (what the old knob used; chosen per block in the
   config menu's colour swatches, red by default). The duration bar of a timed block keeps `DisplayColor * 0.4`.
7. **Is the counter editable?** Recommended: not in this step: it displays the time; double-click still opens the
   config menu, where the start time is a parameter you can type into. Later: click the bubble to type a time in
   place (a `NumberField`, pattern `ui-text-input.md`, VERIFIED).
8. **Counter format.** Recommended: two decimals, no unit ("1.23"), seconds; the axis labels carry the "s".
9. **Timed blocks' two counters when the duration is shorter than a bubble.** Recommended: let them overlap, the end
   knob on top (appended last, so it is the one you grab); the start knob is reached by dragging the end one away
   first. Alternative: stagger the end bubble one bubble-height lower (taller lanes).
10. **Tick spacing.** Recommended: whole seconds with 0.25 s minors while the lifetime is <= 10 s, else the
    lifetime / 5 and / 25 as today. Alternative: always lifetime / 5 (the sketch's "0s 1s 2s 3s" then only matches a
    5 s lifetime).
11. **"del" semantics.** Recommended: as today, removes every block of the lane's type sitting directly on the
    timeline, no confirmation (single blocks are deleted with a right click on their needle). Alternative: a
    confirm popup.
12. **Menu vs arena.** Recommended: the same layout in both; only the menu's bottom reserve for the previewer knob
    and the narrow-strip title rule (Q5) differ. Alternative: a taller lane / bigger text in the arena only.
13. **Scope of the TODO fixes.** Recommended: fold "segments too wide" and "time string too small" (section 2.4) and
    "the lane icon clips out of its box" (section 2.3) into this change, since it rewrites that code; leave the
    "slider off view when the lifetime is shorter" fix for its own change (section 5).
14. **Column width.** Recommended: keep 3 button columns (125 px) in both hosts. Alternative: 4 columns (157 px) in
    the menu, which has room.
