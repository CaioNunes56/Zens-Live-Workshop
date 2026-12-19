# Pattern: Preview effects layer (menu previewer particles and screen shake)

Status: DRAFT
Verified on: not yet tested in-game. Introduced 2026-11-12 (Plans/NewBlocks.md step 3, M6), compiles on tModLoader 2026.9.
Headless (scratchpad `nb/wh`): particles and shakes are added, stepped and expire as expected (counts and the shake
offset traced per tick); the drawing (dust sheet, shake of the picture) is unchecked until seen in-game.

## Use when
- A block's effect only exists in a world (vanilla dust, the game camera) and the main-menu previewer must still show
  something: draw an approximation in the previewer instead of nothing.
- Later: area visuals, trails (the same layer).

## Don't use when
- The effect changes the projectile (that is the simulation itself, previewer-simulation.md).
- In the arena / a world: the real thing runs there (behavior-world.md: `RealWorld`).

## Code
```csharp
// Content/Previewer/PlayerPreviewer.cs owns the layer and the menu's IBehaviorWorld
private readonly PreviewEffects _effects = new PreviewEffects();
private readonly PreviewWorld _world;                        // = new PreviewWorld(_effects) in the constructor
SimulatorProjectile proj = new(velocity, WorkshopValues.Lifetime, _world);

// fixed 1/60 s loop: the effects step with the projectiles
foreach (SimulatorProjectile p in _displayProjectiles) p.AI();
_effects.Step();

// drawing: the shake moves the camera, so the picture moves the other way, seen from the player (the menu's camera)
_shakeScreenOffset = -_effects.ShakeOffset(ownerCenter) * _zoom;
_effects.DrawParticles(spriteBatch, DrawPosition, _zoom, _previewerArea);   // drops particles outside the box
// DrawPosition = ToScreenPosition + _shakeScreenOffset: projectiles, hitboxes, particles and the player are drawn shaken;
// the collision box and the "outside the box" removal keep ToScreenPosition (logic never shakes)
```

## Why it works / undocumented details
- **Approximation by design:** vanilla only updates `Main.dust` in a world, and every dust type has its own update code.
  The layer moves each particle with one generic rule (named constants: drag 0.98, gravity 0.1 unless no-gravity, shrink
  0.015 scale per tick, spin from the horizontal speed; at most 600 particles) and draws the dust type's cell of
  `TextureAssets.Dust` (8 x 8 frames, 10 px cells, column = type, 3 variants down; types >= 100 wrap in blocks of 30 px
  down and 1000 px left: from the IL of `Dust.NewDust`). Only the arena shows the real look (glow, light, per-type motion).
- **Shake:** the same formula as `PunchCameraModifier.Update` (behavior-world.md), aged once per simulation tick, the
  falloff measured from the player's centre (simulation space). Applied to drawing only.
- **Space:** everything is in simulation space (spawn-relative, unzoomed, Y down: `SimulatorProjectile.Center`), so
  particles stay put when the previewer box moves, resizes or zooms, like the projectiles.
- `SimulatorProjectile(velocity, lifetime)` (2 arguments) uses `PreviewWorld.Detached`: effects go nowhere (headless
  harnesses, which build projectiles by reflection with 2 arguments).
- Random variants use a private `System.Random` (drawing only); the blocks' own random numbers come from `Main.rand`.

## Common mistakes (compile but fail in-game)
- Adding the shake offset in `ToScreenPosition`: the collision box (`ToSimulationBounds`) and the off-box removal would
  shake too and kill projectiles near an edge. Keep it in the drawing position only.
- Stepping the effects per draw frame instead of per simulation tick: speed then depends on the frame rate.
- Reading `TextureAssets.Dust.Value` without a null check: draw nothing (but keep stepping) if it isn't there.

## Real examples in this repo
- Content/Previewer/PreviewEffects.cs, PreviewWorld.cs, PlayerPreviewer.cs (`_effects`, `_world`, `DrawPosition`,
  `_shakeScreenOffset`)
