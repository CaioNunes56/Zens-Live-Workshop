# Pattern: Modal popup over a window (backdrop that blocks input)

Status: DRAFT
Verified on: not yet tested in-game (compiles on tModLoader TML_2026_08, 2026-10-14)

## Use when
A dialog (config menu, confirmation) must be finished or cancelled before the rest of a window can be used.

## Don't use when
- The popup doesn't need to block anything: just append the panel.
- It should cover the whole screen including other UIStates: append it to the UIState instead of a window.

## Code
```csharp
// Generic component (Content/UI/Components/ModalPopup.cs)
internal class ModalPopup : UIElement
{
    private static readonly Color BackdropColor = Color.Black * 0.6f;
    public ModalPopup(UIElement content)
    {
        Width.Set(0f, 1f); Height.Set(0f, 1f);       // covers the whole parent
        content.HAlign = 0.5f; content.VAlign = 0.5f;
        Append(content);
    }
    public void Close() => Remove();
    protected override void DrawSelf(SpriteBatch sb) =>
        sb.Draw(TextureAssets.MagicPixel.Value, GetDimensions().ToRectangle(), BackdropColor);
}

// Owner (one at a time)
if (_activeModal != null) return;
_activeModal = new ModalPopup(<CONTENT>);
Append(_activeModal);          // LAST child: drawn on top, hit first
_activeModal.Activate();       // Append does not activate (initialises OnInitialize-based children)
_activeModal.Recalculate();
// close: _activeModal.Close(); _activeModal = null;
```

## Why it works / undocumented details
- From tModLoader source (UIElement.cs.patch): `Append` calls `element.Remove()` first, and mouse events
  (`LeftMouseDown`, clicks, `MouseOver`) bubble from the target to its `Parent` chain, not to siblings. So the
  backdrop's parents still see bubbled events, but siblings underneath (the window's content) don't.
- UNVERIFIED (memory of vanilla `UIElement.GetElementAt`): children are hit-tested from the last to the first,
  and the first one whose `ContainsPoint` passes wins. The backdrop is last and full-size, so it always wins;
  hover (`IsMouseHovering`) and scroll-wheel events also go to it instead of the window underneath.
- Children draw in append order, so the last child is drawn on top.

## Anchored popup (a dropdown's list), 2026-11-11, tested in-game 2026-11-11: works
```csharp
popupHost.ShowPopupAt(list, button.GetDimensions().ToRectangle());   // IPopupHost; WorkshopWindow: new ModalPopup(content, anchor)
```
- `ModalPopup(content, Rectangle anchor)`: no dimming; in `Recalculate` (own size known after `base.Recalculate`) the
  content is placed under the anchor (`Left/Top` relative to the popup's inner dimensions, HAlign/VAlign 0), above it
  when it would overflow the bottom, clamped inside the popup.
- A click on the backdrop itself (`evt.Target == this`: clicks on the content bubble up to the popup too) calls
  `TryCancel()`, so the content (`ICancellable`) closes through its owner like Escape. Used by `Dropdown` (ui-dropdown.md).

## Closing the topmost popup from outside (Escape)
```csharp
internal interface ICancellable { void Cancel(); }            // content: raises its own cancel event
public void Cancel() => Cancelled?.Invoke();                   // e.g. ActionBlockConfigMenu, SpriteCutterWindow

// ModalPopup keeps its content: TryCancel() => content is ICancellable c ? (c.Cancel(), true) : false
// ModalPopup.FindTopmost(root): children last-first, inside a child before the child itself -> the popup on top
ModalPopup.FindTopmost(_state)?.TryCancel();                  // WorkshopWorldUISystem.UpdateUI on Escape
```
- Cancel only raises the content's event, so the owner closes the popup through its usual handler (resetting its
  `_activeModal`, disposing the cutter's texture...). Closing the ModalPopup directly would leave the owner thinking it's
  still open and block the next one.
- Layered content (two-step automation picker, 2026-11-14, DRAFT): implement `IOutsideClickCancellable`
  (`CancelFromOutsideClick`): the backdrop click calls it instead of `Cancel`, so a click outside can close everything
  while Escape (`Cancel`) closes the top layer first. The content resizes itself and calls `Parent.Recalculate()`: the
  anchored popup places and clamps it again.
- Content that isn't `ICancellable` is never closed by Escape. Today: `ActionBlockConfigMenu`, `FlowNodeConfigMenu`
  (its Cancel = `Closed` without copying the draft), `SpritePickerWindow`, `SpriteCutterWindow`.
- Order is the hit order (last child first, `ui-hit-testing.md`), so a popup opened from a popup closes first.

## Common mistakes (compile but fail in-game)
- Appending the popup before other children are added later: it is no longer last, and those draw over it.
- A backdrop with `IgnoresMouseInteraction = true`: clicks fall through to the window.
- Forgetting the "only one at a time" guard: a second request stacks a second backdrop.

## Real examples in this repo
- Content/UI/Components/ModalPopup.cs, Content/UI/Windows/WorkshopWindow.cs (OpenBlockConfigMenu) (DRAFT)
- Content/UI/SpritePicker/SpritePickerWindow.cs (opens the sprite cutter as a popup over itself; size it at least as large
  as SpriteCutterWindow.WindowWidth x WindowHeight, because clicks outside the parent never reach the popup content; inside
  a StackPanel's filling child the popup is also clipped to that child, the inner UIList's OverflowHidden)
- Content/UI/Windows/CreationSelectionWindow.cs (a Back button that first does what Escape does:
  `ModalPopup.FindTopmost(this)?.TryCancel() == true` -> return, else its own action; the popup covers only the sprite
  picker, a sibling of the header, so the header stays clickable while the cutter is open)
- Content/UI/Components/IPopupHost.cs + WorkshopWindow (popups stacked above the block config menu, requested by
  a child that is too small to host one, without Parent casts)
