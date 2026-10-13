# Pattern: Controlling which area of an element receives the mouse

Status: DRAFT
Verified on: not yet tested in-game (compiles on tModLoader TML_2026_08, 2026-10-12)

## Use when
An element's rectangle is bigger than what is visible (clipping frames, irregular shapes), and clicks
on the invisible part should reach whatever is behind it.

## Don't use when
- The element and all its children should ignore the mouse. Consider `IgnoresMouseInteraction`
  (listed in tModLoader.xml; behaviour UNVERIFIED here).

## Code
```csharp
public override bool ContainsPoint(Vector2 point)
{
    return base.ContainsPoint(point) && <visibleChild>.ContainsPoint(point);
}
```

## Why it works / undocumented details
- `ContainsPoint` is virtual (confirmed: the override compiles).
- UNVERIFIED (from memory of vanilla `UIElement.GetElementAt`): a parent only goes into a child's
  subtree if that child's `ContainsPoint` passes. So narrowing it on the frame also blocks hover and clicks
  on descendants that have been clipped away.
- UNVERIFIED: I believe `IgnoresMouseInteraction = true` on a container skips its whole subtree, knobs
  included. That is why this pattern overrides `ContainsPoint` instead.

## Common mistakes (compile but fail in-game)
- Leaving a full-size transparent frame: it silently swallows clicks meant for the elements behind it.

## Real examples in this repo
- Content/UI/Components/Layout/ResizeableSlidePanel.cs (DRAFT)
- Content/Previewer/PlayerPreviewerBox.cs (wrapper delegating to its slide panel, so the previewer overlaid on the
  timeline lanes lets clicks through above it; relies on the UNVERIFIED last-child-first `GetElementAt` order, DRAFT)
