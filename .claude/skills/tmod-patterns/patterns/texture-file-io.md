# Pattern: Image files on disk (load a Texture2D, read pixels, save a PNG)

Status: DRAFT
Verified on: not yet tested in-game (compiles on tModLoader TML_2026_08, 2026-10-14)

## Use when
- Showing a user image from the workshop input folder (not a mod asset): load it into a Texture2D.
- Writing an image file for the generated mod (e.g. re-packing a sprite sheet): read and write raw RGBA bytes.

## Don't use when
- Mod assets in the .tmod: `ModContent.Request<Texture2D>(path)` (ActionBlockLoader).
- Vanilla textures: `Main.instance.LoadItem/LoadProjectile` + `TextureAssets.*` (TextureFetcher).

## Code
```csharp
// Load for drawing (GPU texture). The caller owns it: Dispose() when nothing draws it any more.
Texture2D texture = TextureFileLoader.Load(path);   // FileStream + Texture2D.FromStream(Main.instance.GraphicsDevice, ...)

// Read raw pixels (CPU, RGBA, 4 bytes per pixel, row by row) without creating a texture
using (FileStream source = File.OpenRead(path))
    Texture2D.TextureDataFromStreamEXT(source, out int width, out int height, out byte[] rgba);

// Write a PNG from raw RGBA bytes
using FileStream destination = File.Create(outputPath);
PlatformUtilities.SavePng(destination, width, height, width, height, rgba);   // using Terraria.Utilities;
```

## Why it works / undocumented details
- `Texture2D.FromStream(GraphicsDevice, Stream)` was already used by the old sprite selection cards and SimulatorProjectile.
- A shared, read-only texture (a list that shows every file, projectiles drawing the same sprite): `PreviewTextureCache.Get(path)`
  (Content/Previewer/PreviewTextureCache.cs): one texture per file version (path + last write time), null when the file
  can't be read (no exception), never disposed, a replaced file loads again on the next Get. Don't dispose what it returns.
- From tModLoader source: `WorkshopPublishInfoStateForMods.UpscaleAndSaveImageAsPng` does exactly
  `TextureDataFromStreamEXT` -> `PlatformUtilities.SavePng`; `PlatformUtilities.SavePng` is public on NETCORE builds
  (`FNA3D.WritePNGStream`) and throws if `data.Length < width * height * 4`. CaptureCamera also uses SavePng.
- UNVERIFIED: that `TextureDataFromStreamEXT` returns straight (not premultiplied) alpha. Since the bytes go straight
  back to a PNG without being drawn, it doesn't matter for re-packing.
- Pixel (x, y) starts at byte `((y * width) + x) * 4`; copy whole frame rows with `Buffer.BlockCopy`.

## Common mistakes (compile but fail in-game)
- Loading the file every frame: keep the texture and reuse it.
- Loading the file every time a list opens (one `TextureFileLoader.Load` per row, never disposed: the old
  SpriteSelectionCard leaked one texture per card per opening, and a bad PNG threw and took the whole list down): use
  `PreviewTextureCache.Get` and treat null as "unreadable" (SpritePicker/SpritePickerWindow.RebuildRows).
- Not disposing textures created with FromStream: they are never freed by the game.
- Assuming the file on disk is the same size as when it was loaded/cut: check before using stored rectangles.

## Real examples in this repo
- Content/Utilities/TextureFileLoader.cs, Content/CodeGeneration/SpriteSheetExporter.cs (DRAFT)
- Content/Previewer/PreviewTextureCache.cs (shared textures), Content/UI/SpritePicker/SpritePickerWindow.cs (rows from the cache, DRAFT)
