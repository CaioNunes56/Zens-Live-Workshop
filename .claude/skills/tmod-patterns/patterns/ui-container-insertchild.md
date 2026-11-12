# Pattern: Containers that own their internal tree (InsertChild + obsolete Append)

Status: DRAFT
Verified on: not yet tested in-game as a pattern (StackPanel and Row already use it in the repo; 2026-10-12)

## Use when
A custom container wraps its children in internal elements (a list, a sliding panel), so callers must not
`Append` directly to the outer element.

## Don't use when
- The element is a plain leaf or has no internal structure.

## Code
```csharp
public void InsertChild(UIElement element) => _inner.Append(element);

[Obsolete("Use InsertChild instead of Append on <PLACEHOLDER>.", true)]
public new void Append(UIElement element)
{
    throw new InvalidOperationException("Do not use Append() on a <PLACEHOLDER>. Use InsertChild() instead.");
}

// Inside the class, add internal children with base.Append(...)
```

## Why it works / undocumented details
- `[Obsolete(..., true)]` turns the call into a compile error for callers using the concrete type.
- `new` only hides the method. Code holding the element as a plain `UIElement` still reaches
  `UIElement.Append` and bypasses this. Keep fields typed as the concrete class.

## Common mistakes (compile but fail in-game)
- Calling `Append` (instead of `base.Append`) inside the class: it throws at runtime.
- Storing the container in a `UIElement`/`UIPanel` field and appending through that field.

## StackPanel: gap, padding and its height (2026-11-11)
- `new StackPanel(x)` calls `SetPadding(x)`: inner padding on ALL FOUR sides, not a gap between children. A group sized
  to its children's heights but built with `new StackPanel(6)` loses 12 px of width and height (the arena strip's
  sliders were cut this way).
- The gap between children is `ChildGap` (the inner UIList's `ListPadding`), set explicitly to
  `StackPanel.DefaultChildGap` = 5 (vanilla UIList's own default, so nothing moved).
- The inner UIList clips (OverflowHidden). Size a panel that must show all its children from `ContentHeight`
  (children's `Height.Pixels` + `ChildGap` between them + own top/bottom padding; usable right after inserting, before
  any layout pass; percent heights and the filling child don't count), not from a hand sum that forgets the gaps.
  ```csharp
  StackPanel group = new StackPanel();             // no padding
  group.InsertChild(label); group.InsertChild(buttons);
  group.WithSize(Dim.Px(width), Dim.Px(group.ContentHeight));
  ```
- `GroupBox` (ui-group-box.md) wraps a StackPanel body and uses the same rule (`FittedHeight` / `FitHeight()`).

## Real examples in this repo
- Content/UI/Components/Layout/StackPanel.cs, Row.cs, GroupBox.cs
- Content/Previewer/PreviewerControlPanel.cs (BuildStrip: every group sized from ContentHeight)
- Content/UI/Components/Layout/ResizeableSlidePanel.cs (DRAFT)
