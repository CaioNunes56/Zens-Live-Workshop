# Pattern: Text that always fits its box (wrapped sentences, self-sizing controls, scrolling sections)

Status: VERIFIED
Verified on: tModLoader 2026.09, 2026-11-13 (the user tested the block config menus: wrapped options, scrolling
options section). Written after the Follow Cursor menu clipped its option labels and hid "Only while holding the
button" below the config menu's bottom edge.

## Use when
- You put ANY text in the UI: a label, a button, an option, a description, a hint.
- You build a container of fixed height (a menu, a panel, a StackPanel filling child) whose content comes from data
  (a block's parameters, a list) and can grow.

## The rule
Never size a box for its text by eye. Text either **wraps**, or sits in a **control that fits it**; and a fixed-height
area whose content can grow **scrolls**. A vanilla `UIText` never wraps or shrinks by itself: it grows past its parent
and gets drawn over its neighbours or cut by an `OverflowHidden` parent. Font widths differ from what they look like
(the MouseText font at 0.8 is ~7 px per character, and "Keeps its current velocity" needed more than the 190 px given).

| Text | Use | What it does |
|---|---|---|
| A sentence: description, hint, explanation | `UIFactory.WrappedText(text, scale)` | full width, `IsWrapped`: wraps at the parent's inner width, stacks by its wrapped height |
| A button label | `LabeledButton`, sized with `LabeledButton.WidthFor(text, scale)` | cuts its label with "..." if still too narrow (last resort, on every Recalculate) |
| Options side by side | `OptionToggle(options, index, minOptionWidth, lineHeight)` | each option as wide as the widest label needs (at least `minOptionWidth`); wraps onto more lines and grows taller when they don't fit |
| One of many | `Dropdown` | button and list at least as wide as the longest option; its label cut with "..." before it runs under the button |
| A checkbox / slider label | `Checkbox` (`WidthFor` / `FullWidth` = its whole width), `LinearSlider` | cut with "..." (the slider first shrinks it) to the room they have: keep these labels short, explain in a wrapped line |
| Measuring by hand | `TextShortener.Width(text, scale)` / `TextShortener.Shorten(text, width, scale)` | the font UIText draws with (`FontAssets.MouseText`) |
| A fixed-height area with growing content | `StackPanel.EnableScrolling()` | a scrollbar (and mouse wheel) appears only while the children don't fit |

## Code
```csharp
// A description under a control: wraps, never runs past the menu's edge.
panel.InsertChild(UIFactory.WrappedText(description, NoteTextScale));

// A button wide enough for its text (never narrower than the design width).
float width = Math.Max(DesignWidth, LabeledButton.WidthFor(text, TextScale));
LabeledButton button = new LabeledButton(text, width, Height, TextScale);

// The block config menu: the options fill the room left and scroll when there are more of them.
StackPanel blockSection = new StackPanel().WithWidth(Dim.Fill());
blockSection.EnableScrolling();
layout.InsertFillingChild(blockSection);
```

## Why it works / undocumented details
- tModLoader.dll IL (2026-11-13): `UIText.InternalSetText` wraps with the element's own `GetInnerDimensions().Width`
  when `IsWrapped`, so a wrapped UIText needs a real width (`Dim.Fill()`), and it sets its Min size to the wrapped text.
- tModLoader.dll IL: `UIList.RecalculateChildren` calls `base.RecalculateChildren()`, then for every item sets `Top`,
  calls `item.Recalculate()` and only then reads `GetOuterDimensions().Height`. So an item that changes its own Height
  inside its `Recalculate` (OptionToggle wrapping onto a second line) is stacked by its new height in the same pass.
  `GetTotalHeight()` returns the height that pass computed (`_innerListHeight`), which `StackPanel.UpdateScrollbar` compares
  with the room.
- Fitting is done in `Recalculate`, the first moment the widths are valid (pattern ui-dimension-timing). Before the
  first layout pass widths are 0: the controls show the whole text then and fit it on the next pass.
- `Row` (AutoHeight) grows again in `Recalculate` when a child grew during layout; it never shrinks.
- The scrolling StackPanel's scrollbar is wired with `UIList.SetScrollbar` and only appended while needed (the list
  narrows by `ScrollbarWidth + ScrollbarGap` then). Narrower children only get taller, so showing it never makes it
  unneeded again: the check settles in one extra pass.

## Common mistakes (compile but fail in-game)
- `new UIText(sentence)` for anything longer than a few words: runs past the box. Use `UIFactory.WrappedText`.
- A fixed `OptionWidth` / button width picked by eye for the labels: the label spills over the button's edge. Options
  now widen themselves, but a too-small design width still means "..." in a narrow popup: check the longest label.
- A fixed-height panel (or a `StackPanel` filling child, whose inner UIList is `OverflowHidden`) holding settings that
  can show more settings: the last ones are silently cut off at the bottom. Call `EnableScrolling()`.
- Sizing a container with `StackPanel.ContentHeight` (it reads `Height.Pixels` before layout) around controls that grow
  during layout (a wrapping OptionToggle, wrapped text): the container comes out short. Prefer a scrolling or filling
  area there, or leave room.
- Adding a control to a group whose container has a fixed size (the arena strip was 90 px tall, two sliders; a fourth
  checkbox in its toggles group needed 111 px and was cut off): the size must come from the content. The strip now
  takes its height from its tallest group (`PreviewerControlPanel.StripToggles`) and the toggles' width from their
  longest label (`Checkbox.FullWidth`). Re-check the group every time something is added to it (CLAUDE.md rule).
- Long checkbox labels: they get cut with "...". Put the explanation in an option description or a wrapped line.

## Real examples in this repo
- Content/UI/UIFactory.cs (`WrappedText`)
- Content/UI/Components/LabeledButton.cs (`WidthFor`, label cut in `Recalculate`)
- Content/UI/Components/OptionToggle.cs (widths from the labels, flowing lines in `Recalculate`)
- Content/UI/Components/Dropdown.cs, Checkbox.cs, LinearSlider.cs (`FitLabel`), TextShortener.cs
- Content/UI/Components/Layout/StackPanel.cs (`EnableScrolling`), Row.cs (`GrowToTallestChild`)
- Content/UI/BlockConfig/ActionBlockConfigMenu.cs (scrolling options section), Components/ParameterEditor.cs (wrapped descriptions)
