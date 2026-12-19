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
- `ContainsPoint` is virtual (confirmed: the override compiles). The base implementation is a plain rectangle test on
  the element's `_dimensions` (tModLoader.dll 2026.9 IL, read with Mono.Cecil 2026-11-11).
- `UIElement.GetElementAt` (same IL): walks `Elements` from the **last child to the first**, skips a child whose
  `IgnoresMouseInteraction` is true, and descends into the first child whose `ContainsPoint` passes (recursively); if
  no child contains the point it returns itself when its own `ContainsPoint` passes (null if it ignores the mouse).
  So narrowing `ContainsPoint` on a frame also blocks hover and clicks on descendants that have been clipped away,
  and the last-appended child wins where siblings overlap.
- `IgnoresMouseInteraction = true` on a container skips its whole subtree (the child loop never looks at it), knobs
  included. That is why this pattern overrides `ContainsPoint` instead.
- `UserInterface.IsElementUnderMouse()` is false when the hovered element is the `UIState` itself (pattern
  `in-game-ui.md` has the full chain): a UI that doesn't cover the whole screen leaves the rest to the game.

## Common mistakes (compile but fail in-game)
- Leaving a full-size transparent frame: it silently swallows clicks meant for the elements behind it.

## Real examples in this repo
- Content/UI/Components/Layout/ResizeableSlidePanel.cs (DRAFT)
- Content/Previewer/PlayerPreviewerBox.cs (wrapper delegating to its slide panel, so the previewer overlaid on the
  timeline lanes lets clicks through above it; relies on the last-child-first `GetElementAt` order, confirmed in IL)
- Content/UI/WorkshopUIState.cs (`ArenaLeftPart` layout: a part-width plain container, the rest of the screen is the
  game's)
