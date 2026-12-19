# Pattern: Double-click on a draggable element

Status: DRAFT
Verified on: not yet tested in-game (compiles on tModLoader TML_2026_08, 2026-10-14)

## Use when
An element reacts to double-click (open an editor) and may also be dragged and/or right-clicked.

## Don't use when
- A single click is enough: use `OnLeftClick` / override `LeftClick`.

## Code
```csharp
private const float DragThresholdPixels = 3f;
private bool _pressed, _dragging;
private float _pressMouseX;

public override void LeftMouseDown(UIMouseEvent evt)
{
    base.LeftMouseDown(evt);
    _pressed = true;                       // don't drag yet
    _pressMouseX = Main.MouseScreen.X;
}

public override void LeftMouseUp(UIMouseEvent evt)
{
    base.LeftMouseUp(evt);
    _pressed = _dragging = false;
}

public override void LeftDoubleClick(UIMouseEvent evt)
{
    base.LeftDoubleClick(evt);
    _pressed = _dragging = false;
    if (evt.Target == this)                // events bubble up from children
        <EDIT_HANDLER>?.Invoke(<ITEM>);     // report to the owner (ui-child-events)
}

public override void Update(GameTime gameTime)
{
    base.Update(gameTime);
    if (_pressed && !Main.mouseLeft) _pressed = _dragging = false;   // released elsewhere
    if (_pressed && !_dragging && Math.Abs(Main.MouseScreen.X - _pressMouseX) >= DragThresholdPixels)
        _dragging = true;
    if (_dragging) { /* move */ }
}
```

## Why it works / undocumented details
- `LeftDoubleClick(UIMouseEvent)` is a virtual vanilla `UIElement` member: confirmed only because the override
  compiles (it isn't documented in tModLoader.xml). tModLoader adds the middle/XButton double-clicks
  (UIElement.TML.cs) and `RightDoubleClick` exists too.
- From source (UserInterface.cs.patch / .TML.cs): each mouse button has a state object with a
  `DoubleClickEvent` delegate, dispatched by `HandleClick`. UNVERIFIED: the exact order of MouseDown, MouseUp,
  Click and DoubleClick for the second click, and the double-click time window.
- A double-click starts with two MouseDowns, so an element that drags on MouseDown would jump to the mouse.
  The movement threshold means clicks never move it.
- `evt.Target` is the element under the mouse (documented in tModLoader.xml). A child that should not be the
  target (e.g. a label) gets `IgnoresMouseInteraction = true`.

## Common mistakes (compile but fail in-game)
- Reacting in both a child and its parent: bubbling triggers the handler twice. Check `evt.Target == this`.
- Opening a modal from the double-click while still `_dragging`: the drag continues behind the modal.

## Real examples in this repo
- Content/UI/Timeline/TimelineBlockIndicator.cs, TimedBlockIndicator.cs (DRAFT)
