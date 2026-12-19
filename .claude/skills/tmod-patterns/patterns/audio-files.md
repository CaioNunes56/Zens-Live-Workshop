# Pattern: Sound files from disk (play in the previewer, export as a mod sound)

Status: DRAFT
Verified on: not yet tested in-game (and nothing heard yet). Compiles on tModLoader TML_2026_09 (2026-11-07). The
readers' code was read in the local tModLoader source (`patches/tModLoader/Terraria/ModLoader/Assets/Readers/`); the
installed DLL's member visibility was checked by reflection.

## Use when
- Playing a user's sound file (workshop input folder) in the menu previewer: `AudioFileLoader.Play(path)`.
- Exporting a user's sound file with the generated mod and playing it from generated code (Sound Block, file source).

## Don't use when
- Vanilla sounds: `SoundEngine.PlaySound(SoundID.X)` (previewer) / `SoundEngine.PlaySound(SoundID.X, Projectile.position)` (generated).
- This mod's own sounds inside the .tmod: `new SoundStyle("ZensLiveWorkshop/<path without extension>")` (none exist yet).

## Code
```csharp
// Previewer (Content/Utilities/AudioFileLoader.cs): decode with the same code as tModLoader's readers, cache, play.
IReadOnlyList<string> files = AudioFileLoader.FindAudioFiles(WeaponCompiler.InputFolder(WorkshopValues.SelectedWeaponClass));
AudioFileLoader.Play(path);                 // SoundEffect.Play(Main.soundVolume, 0f, 0f); false if unreadable
// .wav: SoundEffect.FromStream(stream)                                    (= WavReader)
// .ogg: NVorbis VorbisReader -> float samples -> OggReader.Convert -> new SoundEffect(bytes, rate, channels)  (= OggReader)
// .mp3: XPT.Core.Audio.MP3Sharp MP3Stream -> bytes -> new SoundEffect(bytes, Frequency, AudioChannels.Stereo) (= MP3Reader)
// AudioFileLoader.Unload() in Mod.Unload disposes the cached SoundEffects.

// Export (ProjectileExportPlan): one file per distinct path, "<Class>_Sound<i>.<ext>" next to the projectile's texture,
// and the block's generated statement requests it relative to ModProjectile.Texture (no mod name needed):
SoundEngine.PlaySound(new SoundStyle(Texture + "_Sound0"), Projectile.position);
```

## Why it works / undocumented details
- tModLoader registers a SoundEffect reader for `.wav`, `.mp3` and `.ogg` (`AssetInitializer.cs.patch`), and a
  `SoundStyle` path has no extension (ExampleMod's ExampleGun: `new SoundStyle($"{nameof(ExampleMod)}/Assets/Sounds/Items/Guns/ExampleGun")`
  for an `.ogg`). `SoundStyle` loads it with `ModContent.Request<SoundEffect>(SoundPath, ImmediateLoad)`, which caches it,
  so `new SoundStyle(...)` per call doesn't reload the file.
- The readers' synchronous `IAssetReader.FromStream<T>(Stream)` is NOT public in the installed tModLoader (only the
  async `FromStream<T>(Stream, MainThreadCreationContext)` is, and that context can't be built from a mod), so
  `AudioFileLoader` copies their decoding. NVorbis and MP3Sharp are referenced by every mod build (tMLMod.targets
  references `Libraries/**/*.dll`); `OggReader.Convert` is public.
- The local TmodRepo checkout (2025-03) is older than the installed tModLoader: check signatures against the build.
- Menu volume: `ActiveSound` multiplies sound-type volume by `Main.soundVolume`, so the previewer passes it to
  `SoundEffect.Play` to match what SoundEngine would do.
- The cache key is the path; the file's last write time is checked on every load, so replacing the file on disk is
  heard on the next play without reloading the mod. Unreadable files are cached as null (logged once per change).

## Common mistakes (compile but fail in-game)
- Two exported files with the same name and different extensions (`X_Sound0.wav` + `X_Sound0.ogg`, left by an older
  export): the extension-less asset path becomes ambiguous. `SaveSounds` deletes the other extensions first.
- UNVERIFIED: which WAV encodings `SoundEffect.FromStream` (FNA) accepts. 16-bit PCM is the safe choice; if a file
  plays in the previewer, the exported mod uses the same decoder (WavReader calls the same method).
- MP3 is always decoded as stereo (tModLoader's MP3Reader does the same, with a TODO): a mono MP3 may play at the
  wrong speed in both places. Prefer .wav or .ogg.
- Creating a new `SoundEffect` every play: it is never freed. Go through the cache.

## Real examples in this repo
- Content/Utilities/AudioFileLoader.cs
- Content/ActionBlocks/Blocks/SoundBlock.cs (source toggle, file stepper, `ExportSoundSuffix`)
- Content/CodeGeneration/ProjectileExportPlan.cs (`BuildSounds`, `SaveSounds`), WeaponCompiler.SaveGeneratedWeaponCode
