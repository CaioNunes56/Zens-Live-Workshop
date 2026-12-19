# Pattern: Extra textures for a ModProjectile (generated code)

Status: DRAFT
Verified on: not yet tested in-game. The loading code copies ExampleMod (local TmodRepo checkout); a generated
sample using it compiled against tModLoader TML_2026_08 (2026-10-22).

## Use when
A (generated) ModProjectile needs more textures than its own, e.g. the Transform Block's sprites, and draws
them itself in PreDraw.

## Don't use when
- Only the projectile's own texture is drawn: `TextureAssets.Projectile[Type].Value` (ExampleAdvancedAnimatedProjectile).
- Textures shown in this mod's own UI: ActionBlockLoader / TextureFetcher (assets-textures.md).

## Code
```csharp
private static readonly string[] SpriteTextureSuffixes = { "", "_Transform1" };   // "" = own texture
private static Asset<Texture2D>[] SpriteTextures;                                  // using ReLogic.Content;

public override void Load()
{
	SpriteTextures = new Asset<Texture2D>[SpriteTextureSuffixes.Length];
	for (int i = 0; i < SpriteTextures.Length; i++)
	{
		SpriteTextures[i] = ModContent.Request<Texture2D>(Texture + SpriteTextureSuffixes[i]);
	}
}

public override void Unload()
{
	SpriteTextures = null;
}

// PreDraw: Texture2D texture = SpriteTextures[_spriteIndex].Value; ... return false;
```

## Why it works / undocumented details
- Copied from ExampleMod `Content/Pets/MinionBossPet/MinionBossPetProjectile.cs`: a `public static Asset<Texture2D>`
  filled in `Load()` with `ModContent.Request<Texture2D>(Texture + "_Eye")`, read with `.Value` when drawing.
  `CustomItemDrawingShowcase.cs` and `ExampleBoneMerchant.cs` use the same `Texture + suffix` form.
- `ModType.Load()` / `ModType.Unload()` are virtual (`patches/tModLoader/Terraria/ModLoader/ModType.cs`).
  Unload clearing the static field isn't in the ExampleMod file. It is a plain field reset, added so nothing keeps
  the assets after the mod unloads.
- `Texture` is the projectile's own texture path (its namespace folders + class name). The files therefore have to
  sit next to the projectile's own `.png`: the exporter writes `<Class>_Transform<i>.png` into the same folder
  (ProjectileExportPlan.SaveTransformTextures). A namespace that doesn't match the folder breaks all of them the
  same way it breaks the main texture.
- UNVERIFIED: `.Value` on an asset requested in the default (async) mode during the first draw frames. ExampleMod
  does exactly this, so it is expected to block or load in time.
- UNVERIFIED: `Load()` running on a dedicated server. ExampleMod does it without a `Main.dedServ` check.

## Common mistakes (compile but fail in-game)
- Requesting in `SetDefaults` (runs per projectile) instead of once in `Load`.
- A texture file missing or misnamed: tModLoader reports a missing asset when the mod loads.

## Real examples in this repo
- Content/CodeGeneration/ProjectileMotionCodeGenerator.cs (AppendLoadUnload, AppendPreDraw), ProjectileExportPlan.cs
