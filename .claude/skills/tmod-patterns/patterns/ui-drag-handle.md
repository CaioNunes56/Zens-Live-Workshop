# Pattern: Drag handle (mouse-down, Update loop, delta since mouse-down)

Status: DRAFT
Verified on: not yet tested in-game (compiles on tModLoader TML_2026_08, 2026-10-12)

## Use when
An element must follow the mouse while the left button is held: slider knobs, resize knobs,
timeline handles.

## Don't use when
- You only need a click: use `OnLeftClick += (evt, el) => ...` or a `LeftClick` override (SpritePicker/SpriteFileRow.cs).
- You need drag-and-drop between containers: no pattern yet. Stop and ask.

## Code
```csharp
private bool _isDragging;
private Vector2 _dragStartMouse;

public override void LeftMouseDown(UIMouseEvent evt)
{
    base.LeftMouseDown(evt);
    _isDragging = true;
    _dragStartMouse = Main.MouseScreen;
    // <PLACEHOLDER: notify start, e.g. DragStarted?.Invoke(this)>
}

public override void LeftMouseUp(UIMouseEvent evt)
{
    base.LeftMouseUp(evt);
    EndDrag();
}

public override void Update(GameTime gameTime)
{
    base.Update(gameTime);
    if (!_isDragging) return;

    if (!Main.mouseLeft) { EndDrag(); return; }   // safety net

    Vector2 totalDelta = Main.MouseScreen - _dragStartMouse;
    // <PLACEHOLDER: use totalDelta, e.g. Dragged?.Invoke(this, totalDelta)>
}

private void EndDrag()
{
    if (!_isDragging) return;
    _isDragging = false;
    // <PLACEHOLDER: notify end>
}
```

## Why it works / undocumented details
- Repo sliders already use the flag + Update loop and work in-game (LinearSlider, TimelineBlockIndicator).
- Measure the delta from the mouse-down position and apply it to a value saved at drag start.
  Per-frame deltas accumulate drift.
- UNVERIFIED: I believe vanilla `UserInterface` sends `LeftMouseUp` to the element that got the
  mouse-down even after the mouse has left it. The `!Main.mouseLeft` check covers it if that's wrong.
- UNVERIFIED: whether `Main.MouseScreen` and `GetDimensions()` share the same space when the UI scale
  isn't 100%. The repo uses both `Main.mouseX` (LinearSlider) and `Main.MouseScreen` (TimelineBlockIndicator).

## Common mistakes (compile but fail in-game)
- Putting screen-space mouse coordinates into `Top`/`Left`. Those are offsets relative to the parent,
  so the element jumps. This was the old ResizeKnob bug.
- Having the handle move itself while its owner also moves (the handle is a child), which creates a feedback loop.
- Deciding visual state (e.g. colour) in several places. Decide it once, in `DrawSelf`.

## Real examples in this repo
- Content/UI/Components/Layout/ResizeKnob.cs (DRAFT)
- Content/UI/Components/LinearSlider.cs, Content/UI/Timeline/TimelineBlockIndicator.cs
- Content/UI/ControlPanels/SpriteBodyView.cs: several handles in one element (a `DragTarget` picked on mouse-down from
  the layout computed at that moment; the hitbox edges apply the delta since mouse-down to the value saved at drag start)
