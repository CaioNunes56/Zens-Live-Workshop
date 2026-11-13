# Pattern: Collapsible sections sized to their content

Status: VERIFIED
Verified on: tested in-game by the user on 2026-11-12 (tModLoader 2026.9), the block-group picker in the menu and the arena.

## Use when
A column lists several titled sections whose content can be shown or hidden one by one, each open section only as
tall as its content, the whole column scrolling when the open sections don't fit (the Behaviour panel's block
groups: Motion / Collision / Appearance / Audio).

## Don't use when
- Every section always visible: a `StackPanel` of `GroupBox`es (ui-group-box.md).
- One section that takes all the height left: a `StackPanel` with the content as its filling child
  (`InsertFillingChild`). The user rejected that for the block groups (2026-11-12): an open group with two rows of
  blocks then filled the whole column.
- Tabs that swap a whole panel: `ControlPanelSelector` style buttons.

## Code
```csharp
// One UIList (+ scrollbar) whose items are the headers and the open sections' contents, rebuilt on every toggle.
_sections = UIFactory.Create<UIList>(Dim.Fill(-scrollbarRoom), Dim.Fill());
_sections.ListPadding = <GAP>;
_sections.SetScrollbar(scrollbar);                   // scrollbar appended next to the list, HAlign 1

private static HashSet<KEY> _remembered;             // open set kept while the game runs (the panel is recreated)

private void BuildSections()
{
    _sections.Clear();
    foreach (KEY key in _keys)
    {
        KEY headerKey = key;                         // captured copy for the lambda
        bool open = _open.Contains(key);
        LabeledButton header = new HEADER(key).WithWidth(Dim.Fill());
        header.Selected = open;                      // open header drawn gold
        header.OnLeftClick += (evt, element) => Toggle(headerKey);
        _sections.Add(header);

        if (open)
            _sections.Add(new CONTENT(key).WithWidth(Dim.Fill()));   // sets its own Height in PIXELS from its content
    }
}

private void Toggle(KEY key)
{
    if (!_open.Remove(key)) _open.Add(key);
    _remembered = new HashSet<KEY>(_open);
    // The clicked header is being replaced: rebuild after the UI update, never inside its own click.
    DeferredUIActions.Enqueue(() => { BuildSections(); _sections.Activate(); _sections.Recalculate(); });
}
```

## Why it works / undocumented details
- `UIList` stacks items by their outer heights, so each content element must have a pixel `Height`
  (`ActionBlockPicker` computes its rows: `HeightForBlocks`). A grid sized to its rows needs no scrollbar of its own.
- `UIList.Add` sorts its items with `CompareTo` (all equal here); `List.Sort` is an insertion sort up to 16 items,
  so the insertion order holds (as `StackPanel` relies on). More than 16 items (8 open sections): override
  `CompareTo` with an index.
- The rebuild is deferred (`DeferredUIActions`, as `ParameterEditor` does): removing the element whose
  `OnLeftClick` is running from inside that handler is avoided.
- `Activate()` after the rebuild so the new children get `OnActivate` (grids).
- Mouse wheel over a content grid: `UIGrid.ScrollWheel` calls `base.ScrollWheel`, which bubbles to the list.
  UNVERIFIED in-game.

## Common mistakes (compile but fail in-game)
- A content element with a percent height inside the `UIList`: the list stacks it with height 0.
- Capturing the loop variable in the click lambda: copy it first (`headerKey`).

## Real examples in this repo
- Content/UI/BlockPicker/BlockGroupPicker.cs (+ ActionBlockPicker.cs as the content, DRAFT)
