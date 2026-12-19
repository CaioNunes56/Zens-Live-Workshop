# Pattern: Creating and laying out UI elements (UIFactory + Dim)

Status: DRAFT
Verified on: not yet tested in-game (compiles on tModLoader TML_2026_08, 2026-10-14). The API only assigns
the same StyleDimension / HAlign / VAlign / padding values the old Width.Set(...) chains did.

## Use when
Setting up an element's size, offset, alignment or padding when it is created (constructors, OnInitialize,
when a panel is (re)built or attached).

## Don't use when
- Layout computed at runtime from current dimensions (Recalculate overrides, drag code, per-frame updates):
  keep the raw API there (`child.Top.Set(pixels, 0f)`, `Width.Set(remaining, 0f)`), see ui-dimension-timing.
- Inside layout containers and widgets that size themselves (Row, StackPanel, ResizeableSlidePanel, ResizeKnob,
  LinearSlider...): their internal setup is their own business.

## Code
```csharp
using ZensLiveWorkshop.Content.UI;   // UIFactory, Dim (already visible inside ZensLiveWorkshop.Content.UI.*)

// Sizes and offsets are StyleDimension values (pixels + percent of the parent's INNER size):
Dim.Px(50)        // Set(50, 0f)
Dim.Pct(0.5f)     // Set(0, 0.5f)
Dim.Fill()        // Set(0, 1f)
Dim.Fill(-50)     // Set(-50, 1f): full size minus 50 px
Dim.Of(-10, 0.5f) // Set(-10, 0.5f): any combination

// new() types: create with a size
UIPanel panel = UIFactory.Create<UIPanel>(Dim.Fill(), Dim.Fill()).WithAlign(0.5f, 0.5f);
UIList list = UIFactory.Create<UIList>(Dim.Fill(-30f), Dim.Fill(-20f)).WithPosition(Dim.Px(10f), Dim.Px(10f));

// Types with constructor arguments (or optional-only constructors like StackPanel): construct, then chain
UIText title = new UIText("Motion Panel", 0.8f).WithTop(Dim.Px(20f)).WithHAlign(0.5f);
UIImageButton ok = new UIImageButton(texture).WithSize(Dim.Px(30f), Dim.Px(30f)).WithLeft(Dim.Px(-5f)).WithAlign(1f, 0.5f);
StackPanel stack = new StackPanel(10).WithSize(Dim.Fill(), Dim.Fill());

// The element itself (constructor / OnInitialize)
this.WithSize(Dim.Px(MenuWidth), Dim.Px(MenuHeight));
```
Full API (Content/UI/UIFactory.cs): `Create<T>(width, height)`, `WithSize(width, height)`, `WithWidth`,
`WithHeight`, `WithPosition(left, top)`, `WithLeft`, `WithTop`, `WithAlign(hAlign, vAlign)`, `WithHAlign`,
`WithVAlign`, `WithPadding(all)`. Each sets only what it names and returns the element (typed as T).

## Why it works / undocumented details
- From tModLoader source (StyleDimension.cs.patch): `StyleDimension` is a public mutable struct
  `(Pixels, Precent)` with a `(pixels, precent)` constructor; `Width.Set(px, pct)` and
  `Width = new StyleDimension(px, pct)` are equivalent. Percent is relative to the parent's
  `GetInnerDimensions()` (after the parent's padding).
- From the same docs: the final size is limited by MinWidth/MaxWidth/MinHeight/MaxHeight, and the position comes
  from HAlign/VAlign plus the Left/Top offsets (plus margins).
- Methods are named With* because Row and StackPanel have a `Padding` property, which would hide an extension
  method named `Padding(...)`.

## Common mistakes (compile but fail in-game)
- Text sized by eye: a sentence in a plain `UIText`, a button or option width picked for its label. Follow
  ui-text-fit.md (`UIFactory.WrappedText`, self-sizing controls, `StackPanel.EnableScrolling`).
- An element meant to be WIDER than its parent (pixels + percent above 100 %, e.g. a timed block's bar: a bubble +
  its duration on the axis) is silently clamped: `MaxWidth` / `MaxHeight` default to 100 % of the parent. Raise it
  (`MaxWidth.Set(<extra px>, 1f)`; TimedBlockIndicator, found in-game 2026-11-12: the end needle stopped at ~8.7 s).
- `Row.InsertFillingChild` sets only the width. A bare `UIElement` (e.g. a custom-drawn strip) stays 0 px tall and
  draws nothing: give it `.WithHeight(Dim.Fill())` (SpriteFileRow's SheetPreviewStrip, found in-game 2026-11-12).
- HAlign + Left: the offset is added to the aligned position. With `WithAlign(1f, ...)` a positive Left pushes
  the element out of the parent; use a negative one (`WithLeft(Dim.Px(-5f))`).
- Percent sizes inside a UIPanel: UIPanel has default padding, so `Dim.Fill()` is smaller than the panel itself.
  Use `WithPadding(...)` on the panel if the child must reach the edges.
- `UIFactory.Create<StackPanel>` does not compile: a constructor whose parameters are all optional does not
  satisfy `new()`. Use `new StackPanel().WithSize(...)`.
- UIImage / UIImageButton / UIText set their own size or minimum size from the texture/text; setting a smaller
  Width can be clamped by MinWidth.
- Changing layout after the element is in the tree: it only applies on the next `Recalculate()`.

## Real examples in this repo
- Content/UI/UIFactory.cs (the API)
- Content/UI/Windows/FileExplorerWindow.cs, CreationSelectionWindow.cs, WorkshopWindow.cs,
  Content/UI/SpritePicker/SpritePickerWindow.cs, SpriteFileRow.cs, Content/UI/SelectionCards/SelectionCard.cs
- Content/UI/ControlPanels/*.cs, Content/Previewer/PreviewerControlPanel.cs, Content/UI/BlockConfig/ActionBlockConfigMenu.cs
