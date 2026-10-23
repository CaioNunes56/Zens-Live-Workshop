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

## Common mistakes (compile but fail in-game)
- Appending the popup before other children are added later: it is no longer last, and those draw over it.
- A backdrop with `IgnoresMouseInteraction = true`: clicks fall through to the window.
- Forgetting the "only one at a time" guard: a second request stacks a second backdrop.

## Real examples in this repo
- Content/UI/Components/ModalPopup.cs, Content/UI/Windows/WorkshopWindow.cs (OpenBlockConfigMenu) (DRAFT)
- Content/UI/Windows/SpritePickerWindow.cs (opens the sprite cutter as a popup over itself; size it at least as large
  as SpriteCutterWindow.WindowWidth x WindowHeight, because clicks outside the parent never reach the popup content)
- Content/UI/Components/IPopupHost.cs + WorkshopWindow (popups stacked above the block config menu, requested by
  a child that is too small to host one, without Parent casts)
