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
  Evidence in the repo: the old ResizeKnob cached its parent's dims in `OnInitialize`, and there is a
  "FIX FOR BUG: reappend" note in `StackPanel.InsertFillingChild`.
- UNVERIFIED: that a resolution or UI scale change makes `UIState` call `Recalculate` on every element,
  so the override re-runs.

## Common mistakes (compile but fail in-game)
- Caching `Parent.GetInnerDimensions()` in `OnInitialize`: the value is zero.
- Reading `Parent` in the constructor: it is null until `Append`.

## Real examples in this repo
- Content/UIComponents/OrganizationalComponents/ResizeableSlidePanel.cs (Recalculate override, DRAFT)
- Content/UIComponents/OrganizationalComponents/StackPanel.cs (InsertFillingChild, known timing bug)
