# Pattern: A hand-drawn box border (corner + side pieces, mirrored)

Status: DRAFT
Verified on: not tested in-game yet (compiles on tModLoader TML_2026_09, 2026-11-18)

## Use when
A box (panel, popup, GroupBox) should wear one of the user's own border images from Content/Assets/CustomBorders
instead of vanilla's rounded UIPanel look.

## Don't use when
- The image is a full 3 x 3 grid in vanilla's layout ((2 * corner + bar) square): vanilla's
  `UIPanel(Asset<Texture2D> background, Asset<Texture2D> border, int cornerSize, int barSize)` draws that by itself.
  A strip image (only the top-left corner and two side pieces) would make vanilla read past the image's bottom.

## Code
```csharp
// One style per image: regions in image pixels, outer edge up / left; Scale = screen px per image px.
public static readonly ArtBorderStyle Test = new ArtBorderStyle(
    "ZensLiveWorkshop/Content/Assets/CustomBorders/TestBorder",
    corner: new Rectangle(0, 0, 23, 23), leftSide: new Rectangle(23, 0, 12, 24), topSide: new Rectangle(35, 0, 21, 12),
    scale: 0.5f);

// A panel: everything UIPanel does (padding, children), drawn with the style; BackgroundColor fills the inside.
UIPanel background = UIFactory.Create<ArtBorderPanel>(Dim.Fill(), Dim.Fill());

// Own drawing (GroupBox): fills first, inset by Thickness - 1, then the border on top.
ArtBorderStyle.Current.Draw(spriteBatch, GetDimensions().ToRectangle(), Color.Transparent);
// and OverrideSamplerState = SamplerState.PointClamp in the element's constructor.
```

## Why it works / undocumented details
- The other three corners and sides are the same pieces drawn with `SpriteEffects.FlipHorizontally` /
  `FlipVertically` (`SpriteBatch.Draw(texture, destRect, sourceRect, color, 0f, Vector2.Zero, effects, 0f)`).
- Sides repeat their piece (the last copy cut by the source rectangle) instead of stretching it, so details keep
  their size. All destination sizes are whole pixels (`Math.Round(pixels * Scale)`), so fractional scales don't leave
  seams.
- `OverrideSamplerState` restarts the batch only around DrawSelf (ui-texture-fit-overlay.md): crisp pieces, children
  unaffected. At Scale 0.5 point sampling keeps every other image pixel; draw the image at the size it is meant to be
  shown (Scale 1) for exact pixels.
- `Thickness` (the band on screen) must be <= the box's padding, or content sits on the border.
- Texture requested once with `AssetRequestMode.ImmediateLoad`; nothing is drawn until it is loaded.

## Common mistakes (compile but fail in-game)
- Restarting the SpriteBatch with a scale matrix in DrawSelf: positions are scaled too (the box moves to half its
  position) and the restart replaces `Main.UIScaleMatrix` (ignores the UI scale setting).
- A box smaller than two corners: the border is skipped (only the fill draws).

## Real examples in this repo
- Content/UI/CustomStyles/ArtBorderStyle.cs, ArtBorderPanel.cs; not used by any element now (GroupBox,
  ActionBlockConfigMenu and MessagePopup wore it until 2026-12-18; commit 0e4735f shows how they were wired).
