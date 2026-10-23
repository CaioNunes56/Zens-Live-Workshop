# Pattern: Icon button with left click = settings, right click = delete

Status: DRAFT
Verified on: not yet tested in-game (compiles on tModLoader TML_2026_08, 2026-10-22)

## Use when
A button stands for an item that is already placed (e.g. a placed action block) and the user should be able to
open its settings with a single left click and delete it with a right click.

## Don't use when
- The element can also be dragged: a single left click would fire at the end of every drag. Use
  [ui-double-click.md](ui-double-click.md) (double-click to edit) as the timeline markers do.
- Picking a new item from a palette: ActionBlockButton (it creates a fresh instance on click).

## Code
```csharp
internal class <ITEM>Button : UIElement
{
    public <ITEM_TYPE> Item { get; }
    public event Action<<ITEM_TYPE>> EditRequested;     // owner opens the settings
    public event Action<<ITEM_TYPE>> DeleteRequested;   // owner removes it and rebuilds the view

    public <ITEM>Button(<ITEM_TYPE> item)
    {
        Item = item;
        this.WithSize(Dim.Px(<SIZE>), Dim.Px(<SIZE>));
    }

    public override void LeftClick(UIMouseEvent evt)  { base.LeftClick(evt);  EditRequested?.Invoke(Item); }
    public override void RightClick(UIMouseEvent evt) { base.RightClick(evt); DeleteRequested?.Invoke(Item); }

    protected override void DrawSelf(SpriteBatch spriteBatch)
    {
        if (IsMouseHovering) Main.instance.MouseText("<HOVER TEXT>");
        // draw border + icon inside GetDimensions() (never outside: clipping containers cut it off)
    }
}
```

## Why it works / undocumented details
- `LeftClick` / `RightClick(UIMouseEvent)` are virtual UIElement members (overridden the same way by ActionBlockButton
  and TimelineBlockIndicator). The mouse event goes to the topmost element under the mouse and bubbles up to its
  parents only, never to siblings, so a button in a strip next to (not on top of) another list never triggers it.
- The button only raises requests. The owner changes the data and rebuilds the view, so the button never holds
  stale state (see [ui-child-events.md](ui-child-events.md)).
- Main.instance.MouseText is called from DrawSelf while hovered, as in ActionBlockButton. UNVERIFIED: whether "
"
  in the text gives a second line, so the hover text is kept to one line.

## Common mistakes (compile but fail in-game)
- Deleting from the list inside the click handler while the view still holds the button: rebuild the view after.
- A child label without `IgnoresMouseInteraction = true` becomes the click target (it still bubbles up, but
  `evt.Target` checks fail).

## Real examples in this repo
- Content/UI/ImpactBlocks/PlacedBlockButton.cs (DRAFT)
