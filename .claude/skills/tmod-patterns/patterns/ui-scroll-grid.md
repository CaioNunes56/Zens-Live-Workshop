# Pattern: Scrollable multi-column grid (tModLoader UIGrid + UIScrollbar)

Status: DRAFT
Verified on: not yet tested in-game (compiles on tModLoader TML_2026_08, 2026-10-13). UIGrid behaviour below
was read from tModLoader source (`patches/tModLoader/Terraria/ModLoader/UI/Elements/UIGrid.cs`).

## Use when
Same-size items (icons, buttons) should wrap into rows in reading order inside a fixed area, scrolling vertically.

## Don't use when
- One item per row: use `UIList` + `UIScrollbar` (SpritePicker/SpritePickerWindow.cs, FileExplorerWindow.cs, Timeline/BehaviorTimelineView lanes).
  `UIList.Add` sorts its items with `UIElement.CompareTo` (virtual, 0 by default): override it on the row type when the
  order matters (SpriteFileRow: by file name) instead of trusting insertion order.
- A single row without scrolling: use `Row` (Content/UI/Components/Layout/Row.cs).

## Code
```csharp
using Terraria.GameContent.UI.Elements;   // UIScrollbar
using Terraria.ModLoader.UI.Elements;     // UIGrid

private class ScrollRefreshingGrid : UIGrid
{
    protected override void DrawSelf(SpriteBatch spriteBatch)
    {
        base.DrawSelf(spriteBatch);   // moves the inner list to the scrollbar position
        Recalculate();                // apply it (and the item positions) this frame
    }
}

_grid = new ScrollRefreshingGrid();
_grid.Width.Set(-(<SCROLLBAR_WIDTH> + <GAP>), 1f);
_grid.Height.Set(0f, 1f);
_grid.ListPadding = <SPACE_BETWEEN_CELLS>;   // also the gap between rows
base.Append(_grid);

_scrollbar = new UIScrollbar();
_scrollbar.HAlign = 1f;
_scrollbar.Width.Set(<SCROLLBAR_WIDTH>, 0f);
_scrollbar.Height.Set(0f, 1f);
base.Append(_scrollbar);
_grid.SetScrollbar(_scrollbar);

_grid.Clear();
_grid.Add(item);   // items need a pixel Width/Height
```

## Why it works / undocumented details
- From source: `RecalculateChildren` calls `base.RecalculateChildren()` first and only then sets each item's
  `Left`/`Top` (wrapping when `left + width > inner width`), without recalculating the items. So new positions
  only take effect on the next `Recalculate`.
- From source: `DrawSelf` sets `_innerList.Top = -scrollbar value` but never recalculates, so scrolling also
  only shows up on the next `Recalculate`. The subclass above recalculates after `base.DrawSelf`.
  UNVERIFIED: that this matches what vanilla `UIList.DrawSelf` does (its source isn't in the repo).
- From source: `Add`/`Remove` sort `_items` with `UIElement.CompareTo`. UNVERIFIED: that this keeps insertion
  order (it should for small lists, where `List.Sort` uses a stable insertion sort).
- From source: `UIGrid` sets `OverflowHidden = true` and its inner list's `ContainsPoint` always returns true;
  `ScrollWheel` moves the scrollbar and `Update` locks vanilla mouse scrolling while hovered.

## Common mistakes (compile but fail in-game)
- A narrow or 0 px wide `UIScrollbar` still draws its handle about 20 px wide from its left edge, spilling onto
  whatever is to its right (seen in-game 2026-11-12 on the event strips). To scroll with the wheel only, give the grid
  a scrollbar with `SetScrollbar` but never append it (EventActionStrip): UIGrid only reads and sets its values.
  UNVERIFIED in-game that wheel scrolling still works that way.
- Items overlapping at (0,0) or scrolling not moving them: no second `Recalculate` (see above).
- Item borders drawn outside the item (e.g. `rect.Inflate(...)` in DrawSelf) get cut off. Grid padding does NOT
  fix it: `OverflowHidden` clips to the grid's inner rectangle (padding excluded) and items start at that inner
  edge. Draw borders inside the item's own rectangle instead and size the item to include them
  (ActionBlockButton: `ButtonSize = IconSize + 2 * BorderInflate`).

## Real examples in this repo
- Content/UI/Components/ScrollRefreshingGrid.cs (the shared subclass above)
- Content/UI/BlockPicker/ActionBlockPicker.cs (one group's blocks, a grid sized to its rows, no scrollbar, DRAFT)
- Content/UI/EventStrips/EventActionStrip.cs (a grid whose height the strip computes from its width: grows up to
  `BehaviourPanelLayout.MaxStripRows` rows, then scrolls with the wheel, its scrollbar never appended; `FitHeight`, DRAFT)
- Content/UI/SelectionCards/SelectionCardGrid.cs (two-column card grid; the items' pixel size is computed from the grid's
  width in a `Recalculate` override, then `_grid.Recalculate()`; ui-selection-cards.md, DRAFT)
