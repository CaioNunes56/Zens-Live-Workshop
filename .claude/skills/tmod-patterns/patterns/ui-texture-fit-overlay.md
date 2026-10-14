# Pattern: Draw a texture scaled to fit, with an overlay

Status: DRAFT
Verified on: not yet tested in-game (compiles on tModLoader TML_2026_08, 2026-10-14)

## Use when
A UI element shows an arbitrary image (sprite sheet, frame preview) inside its area, keeping the aspect ratio,
and draws extra information over it (grid lines, highlights, tinted regions).

## Don't use when
- A fixed-size icon: ScaledIcon (Content/UI/Components/ScaledIcon.cs) already fits a texture into its rectangle.
- A vanilla image element with its own size is enough: UIImage.

## Code
```csharp
internal class <PLACEHOLDER>View : UIElement
{
    private static readonly Color BackdropColor = Color.Black * 0.5f;
    private readonly Texture2D _texture;

    public <PLACEHOLDER>View(Texture2D texture)
    {
        _texture = texture;
        OverrideSamplerState = SamplerState.PointClamp;   // pixel art: no smoothing (UNVERIFIED, see below)
    }

    protected override void DrawSelf(SpriteBatch spriteBatch)
    {
        Rectangle area = GetInnerDimensions().ToRectangle();
        Texture2D pixel = TextureAssets.MagicPixel.Value;
        spriteBatch.Draw(pixel, area, BackdropColor);

        Rectangle dest = TextureFit.FitInto(area, _texture.Width, _texture.Height, out float scale);
        spriteBatch.Draw(_texture, dest, Color.White);                 // or (texture, dest, sourceRect, color)

        // Overlay in image pixels -> screen: dest.X + (int)(imageX * scale)
        spriteBatch.Draw(pixel, new Rectangle(dest.X + (int)(<IMAGE_X> * scale), dest.Y, 1, dest.Height), Color.Yellow);
    }
}
```

## Why it works / undocumented details
- TextureFit (Content/UI/Components/TextureFit.cs) keeps the aspect ratio, centres the image, and when scaling UP
  uses a whole-number factor so each source pixel becomes an N x N block (crisp pixel art).
- Overlays are drawn after the texture in the same DrawSelf, so they are on top. Lines and tints use MagicPixel
  stretched into rectangles (already used across the repo).
- `OverrideSamplerState` is a public vanilla `UIElement` field (seen in tModLoader's UIElement.cs.patch).
  UNVERIFIED (memory of vanilla UIElement.Draw): when set, Draw restarts the SpriteBatch with that sampler around
  DrawSelf, so PointClamp gives nearest-neighbour scaling. If the image still looks blurry in-game, this is why.
- `spriteBatch.Draw(Texture2D, Rectangle destination, Rectangle? source, Color)` draws one frame of a sheet
  (confirmed to compile).

## Common mistakes (compile but fail in-game)
- Using `GetDimensions()` instead of `GetInnerDimensions()` when the element has padding: the image covers it.
- Fractional upscaling of pixel art: uneven pixel sizes. Use a whole-number factor (TextureFit does).
- Disposing the texture while the view can still draw it: close/remove the view first.

## Real examples in this repo
- Content/UI/SpriteCutter/SpriteSheetView.cs (sheet + grid + unused area tint), FramePreview.cs (one frame) (DRAFT)
