# Pattern: Export one of this mod's own textures as a PNG file

Status: DRAFT
Verified on: not yet tested in-game (compiles on tModLoader TML_2026_08, 2026-10-23; written from tModLoader source)

## Use when
The generated mod needs a copy of a texture that ships inside Zen's Live Workshop itself (e.g. `RuntimeItem.png`
as the exported sword's sprite), not a file from the user's input folder.

## Don't use when
- The image is a file on disk (input folder sprites): copy it or use [texture-file-io.md](texture-file-io.md).
- You only need to draw the texture: `ModContent.Request<Texture2D>(path)`.

## Code
```csharp
// Content/CodeGeneration/ModAssetExporter.cs
RuntimeItem sword = ModContent.GetInstance<RuntimeItem>();               // <CONTENT>: any ModItem / ModTexturedType
ModAssetExporter.WriteTextureAsPng(sword.Mod, sword.Texture, pngPath);    // false when the texture isn't in the .tmod

// Inside: the .tmod stores "<path>.rawimg", converted back with tModLoader's own extractor
byte[] raw = mod.GetFileBytes(pathInMod + ".rawimg");   // pathInMod = Texture without "<ModName>/"
using MemoryStream source = new MemoryStream(raw);
using FileStream destination = File.Create(pngPath);
ImageIO.RawToPng(source, destination);                  // using Terraria.ModLoader.IO;
```

## Why it works / undocumented details
- When a mod is built, `Core/ContentConverters.Convert` turns every `.png` except `icon.png` into `.rawimg`
  (`ImageIO.ToRaw`). If `ToRaw` fails the file stays a `.png`, so the exporter falls back to the `.png` name.
- `ContentConverters.Reverse` (used when tModLoader extracts a mod) converts back with `ImageIO.RawToPng(Stream, Stream)`,
  which is public (`patches/tModLoader/Terraria/ModLoader/IO/ImageIO.cs`).
- `Mod.GetFileBytes(name)` (Mod.cs) returns null when the file is missing. Names include the extension and have no
  mod-name prefix.
- `ModItem` is not a `ModTexturedType`: both have their own `Texture` property ("<ModName>/<namespace path>/<Name>"),
  so the exporter takes the `Mod` and the texture path rather than a common base type.

## Common mistakes (compile but fail in-game)
- Asking for `"<path>.png"` only: inside a built mod, images are `.rawimg`, so it returns null.
- Passing `Texture` with the mod name still in front: `GetFileBytes` doesn't find it.

## Real examples in this repo
- Content/CodeGeneration/ModAssetExporter.cs, used by WeaponCompiler.SaveGeneratedItemCode (DRAFT)
