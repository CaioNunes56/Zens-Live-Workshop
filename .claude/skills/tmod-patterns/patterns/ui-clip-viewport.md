# Pattern: Fixed clipping frame + sliding inner panel ("car window")

Status: DRAFT
Verified on: not yet tested in-game (compiles on tModLoader TML_2026_08, 2026-10-12)

## Use when
Part of a panel (background, border and content) should be hidden by sliding it behind a fixed edge,
without resizing or squashing anything.

## Don't use when
- You need a scrollable list: use `UIList` + `UIScrollbar` (SpritePicker/SpritePickerWindow.cs, FileExplorerWindow.cs).
- You only need to crop one texture to an area: draw it with a source rectangle instead (ui-texture-fit-overlay.md,
  "Draw 1:1 and crop", SheetPreviewStrip): no scissor, no SpriteBatch restart.
- You want the content to shrink/reflow: no pattern yet. Stop and ask.

## Code
```csharp
internal class <PLACEHOLDER>Frame : UIElement
{
    private readonly UIPanel _slidingPanel = new UIPanel();
    private float _slideFraction; // 0..1 of frame height

    public <PLACEHOLDER>Frame()
    {
        OverflowHidden = true;                 // semantics UNVERIFIED, see below
        _slidingPanel.Width.Set(0f, 1f);
        _slidingPanel.Height.Set(0f, 1f);
        base.Append(_slidingPanel);
    }

    public override void Recalculate()
    {
        base.Recalculate();                     // own dimensions are valid after this
        float frameH = GetInnerDimensions().Height;
        _slidingPanel.Top.Set(MathHelper.Clamp(_slideFraction * frameH, 0f, <MAX_SLIDE>), 0f);
        _slidingPanel.Recalculate();
    }
}
```

## Why it works / undocumented details
- The frame never changes size, so its `GetInnerDimensions()` gives a stable full height (from
  `UIFactory.Create`). Only the inner panel's `Top` offset changes.
- Store the slide as a fraction and re-apply it in `Recalculate`, so a resolution change keeps the proportion.
- Checked in source (`TmodRepo/tModLoader/patches/tModLoader/Terraria/UI/UIElement.cs.patch`, `Draw`):
  `DrawSelf` runs first, then with `OverflowHidden = true` the SpriteBatch restarts with a scissor rectangle
  (`GetClippingRectangle`, intersected with the current scissor) for `DrawChildren`. So the children (including their
  `DrawSelf`) are clipped, the element's own `DrawSelf` is not, and nested clips intersect. That is why the background
  is a child `UIPanel` and not the frame itself. Still not tested in-game.
- `OverflowHidden`, the `Recalculate()` override, `PaddingTop` and `RemoveChild` are only confirmed to compile.

## Common mistakes (compile but fail in-game)
- Making the frame itself the `UIPanel`: its own background is drawn outside the clip.
- Letting the drag knob slide fully out of view. Clamp the max slide so the knob's strip stays visible.
- Giving the content a percent height relative to something that shrinks: it squashes.

## Real examples in this repo
- Content/UI/Components/Layout/ResizeableSlidePanel.cs (DRAFT)
