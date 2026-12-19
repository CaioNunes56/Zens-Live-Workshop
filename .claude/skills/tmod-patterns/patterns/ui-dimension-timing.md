# Pattern: When UI dimensions are valid

Status: DRAFT
Verified on: not yet tested in-game (compiles on tModLoader TML_2026_08, 2026-10-12)

## Use when
You need an element's or parent's pixel size (`GetDimensions()`, `GetInnerDimensions()`) to compute layout.

## Don't use when
- A percent `StyleDimension` (e.g. `Height.Set(0, 1f)`) already expresses it. Prefer that.

## Code
```csharp
public override void Recalculate()
{
    base.Recalculate();                       // after this, this element's dimensions are valid
    float h = GetInnerDimensions().Height;
    <child>.Top.Set(<derived from h>, 0f);
    <child>.Recalculate();                    // re-layout only that subtree
}
// Event handlers that run during Update (e.g. a drag) can read dimensions directly: layout already ran.
```

## Why it works / undocumented details
- The constructor and `OnInitialize` run before the first layout pass, so dimensions there are 0 or stale.
  Evidence in the repo: the old ResizeKnob cached its parent's dims in `OnInitialize`, and the old
  `StackPanel.InsertFillingChild` snapshotted the remaining height at insert time ("FIX FOR BUG: reappend").
- "Fill the remaining space" containers: remember the filling child, and in `Recalculate` (after
  `base.Recalculate()`) sum the other children's `GetOuterDimensions()` plus padding, set the filler's pixel
  size to what is left, then recalculate the children. Callers can insert at any time; if they insert after
  the first layout pass, they call `Recalculate()` on the container once so it applies immediately.
- Children whose height depends on their own width (a wrapping grid of buttons): the parent overrides
  `Recalculate`, runs `base.Recalculate()` (now the children know their widths), lets each child set its height
  from its inner width, moves the siblings below them, and runs `base.Recalculate()` a second time only when a
  height changed (otherwise every layout pass would cost two). Example: `Timeline/BehaviorTimelineView` +
  `EventActionStrip.FitHeight` (returns whether it changed anything). UNVERIFIED in-game.
- UNVERIFIED: that a resolution or UI scale change makes `UIState` call `Recalculate` on every element,
  so the override re-runs.

## Common mistakes (compile but fail in-game)
- Caching `Parent.GetInnerDimensions()` in `OnInitialize`: the value is zero.
- Reading `Parent` in the constructor: it is null until `Append`.

## Real examples in this repo
- Content/UI/Components/Layout/ResizeableSlidePanel.cs (Recalculate override, DRAFT)
- Content/UI/Components/Layout/StackPanel.cs (InsertFillingChild, height computed in Recalculate, DRAFT)
- Content/UI/Components/Layout/Row.cs (RowArrangement.Stack + InsertFillingChild, width computed in Recalculate, DRAFT)
- Content/UI/Timeline/BehaviorTimelineView.cs (strips fit their heights after the base pass, lanes moved under them, second pass, DRAFT)
