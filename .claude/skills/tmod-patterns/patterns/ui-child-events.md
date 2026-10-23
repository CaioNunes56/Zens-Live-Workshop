# Pattern: Child reports to its owner through C# events

Status: DRAFT
Verified on: not yet tested in-game (compiles on tModLoader TML_2026_08, 2026-10-12)

## Use when
A reusable child element (knob, button, card) must tell its owner something happened, and the
owner decides what to do.

## Don't use when
- The child only changes itself and the owner doesn't care.

## Code
```csharp
// Child
public event Action<ResizeKnob> DragStarted;
public event Action<ResizeKnob, Vector2> Dragged;   // total delta since mouse-down
DragStarted?.Invoke(this);

// Owner
knob.DragStarted += OnKnobDragStarted;
knob.Dragged += OnKnobDragged;
// unsubscribe (-=) when the child is replaced or removed
```

## Why it works / undocumented details
- Plain C#, no tModLoader API involved. Matches the repo's existing style (`event Action<string> CardSelected`,
  `OnBlockPicked`, `FileSelected`).
- The child doesn't depend on where it sits in the UI tree, so wrapping it in another container doesn't break it.

## Common mistakes (compile but fail in-game)
- `if (Parent is IFoo f)` / `Parent?.Parent is X`: silently does nothing as soon as the tree changes.
- Forgetting to unsubscribe when replacing a child: the old one keeps driving the owner.

## Real examples in this repo
- Content/UI/Components/Layout/ResizeKnob.cs + ResizeableSlidePanel.cs (DRAFT)
- Content/UI/Windows/ClassSelectionWindow.cs (CardSelected), Content/UI/BlockPicker/ActionBlockPicker.cs
- Content/UI/ImpactBlocks/PlacedBlockButton.cs -> ImpactBlockStrip -> TimelineControlPanel (EditRequested / DeleteRequested, DRAFT)
- Content/UI/Timeline/* -> TimelineControlPanel (BlockDeleteRequested / BlockEditRequested / RemoveRequested forwarded slider -> track -> lane -> panel, DRAFT)
