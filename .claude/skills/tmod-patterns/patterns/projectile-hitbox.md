# Pattern: Projectile hitbox (the collision box in the previewer, the interpreter and the generated code)

Status: VERIFIED
Verified on: tested in-game by the user on 2026-11-11 (tModLoader 2026.9): works. Earlier note: not yet tested in-game. Written with the code on 2026-11-11 (hitbox editor, TODOS "Improve collision/projectile
hitbox"); compiles on tModLoader TML_2026_09. The automatic square it replaces was in use since the ImpactActionBlock commit.

## Use when
- Reading or changing the size of the projectile's collision box anywhere: the previewer's box collision
  (`SimulatorProjectile.HandleImpact`), the in-world interpreter (`RealProjectileFacade.ApplySprite`: `Projectile.Resize`),
  the generated `Projectile.width/height` and `SetSprite` (`ProjectileMotionCodeGenerator`), or a Transform Block sprite.
- Letting the user edit it: the Hitbox mode of `SpriteBodyEditor` (`SpriteBodyView`), on an `ISpriteBodyTarget`: the
  motion panel edits the own sprite (`WorkshopSpriteBody`), a Transform Block's "Facing and hitbox..." popup
  (`SpriteBodyPopup`) its `ProjectileSprite` (each edit stores a new immutable sprite: `WithCenterOfMass` / `WithHitbox`).

## Don't use when
- Drawing the sprite: the box has no draw offset (see "Why it works"); drawing is code-generation.md / previewer-simulation.md.
- NPC hit detection shapes (e.g. a rotated melee hitbox through `ModifyDamageHitbox`): no pattern; stop and ask.

## Code
```csharp
// Content/Workshop/ProjectileHitbox.cs: width/height in frame pixels, always centred on the center of mass.
ProjectileHitbox.ForFrame(ProjectileHitbox? custom, int frameWidth, int frameHeight)
    // = custom.ClampTo(frame) when the sprite has a custom box, else Automatic(frame): a square, side = min(frameWidth, frameHeight)
ProjectileHitbox.Default                        // 16 x 16 when there is no readable sprite (the old constant size)
ProjectileHitbox.TryGetFrameSize(sprite, out w, out h)   // the exported frame's size read from the file, no GPU texture

// Content/Workshop/ProjectileSprite.cs: the box travels with the sprite it was drawn on.
public ProjectileHitbox? Hitbox { get; }                                   // null = automatic (Transform Block sprites today)
public ProjectileHitbox HitboxForFrame(int frameWidth, int frameHeight) => ProjectileHitbox.ForFrame(Hitbox, frameWidth, frameHeight);
ProjectileSprite.FromWorkshop()                                             // passes WorkshopValues.CustomHitbox

// The three consumers call the SAME resolution on the frame they draw:
// previewer (SimulatorProjectile.ApplySprite(ProjectileSprite)):
_hitbox = _hasTexture ? sprite.HitboxForFrame(frame.Width, frame.Height) : ProjectileHitbox.Default;
// contact distance per axis = half width / half height (HalfHitbox) in HandleImpact and KeepHitboxInsideBounds

// interpreter (RealProjectileFacade.ApplySprite): texture frame on a client, TryGetFrameSize on a dedicated server
_projectile.Resize(hitbox.Width, hitbox.Height);           // keeps the center (vanilla Resize)

// generated (ExportSprite.Hitbox -> ProjectileMotionCodeGenerator):
//   SetDefaults: Projectile.width = <W>; Projectile.height = <H>;          (motion.InitialHitbox, sprite 0)
//   per sprite:  SpriteHitboxWidths[] / SpriteHitboxHeights[]; SetSprite: Projectile.Resize(SpriteHitboxWidths[i], SpriteHitboxHeights[i]);

// The user's box: WorkshopValues.CustomHitbox for the own sprite, ProjectileSprite.Hitbox for a Transform sprite
// (ProjectileHitbox?, null = automatic). Edited in SpriteBodyView (Mode = BodyViewMode.Hitbox) through its ISpriteBodyTarget:
// drag the box = move target.CenterOfMass by the mouse travel;
// drag an edge handle = the edge follows the mouse and the opposite edge mirrors it (symmetric about the center):
width = (int)MathF.Round(start.Width + 2f * travel.X);     // Right edge (Left: minus); Top/Bottom likewise on Height
target.CustomHitbox = new ProjectileHitbox(width, height).ClampTo(frameWidth, frameHeight);
// WorkshopUIState.LoadWeaponWorkshop: CustomHitbox = null when another image is chosen (frame pixels belong to one image).

// Debug view "Show hitboxes" (PreviewerControlPanel checkbox, menu column + arena strip): WorkshopValues.ShowHitboxes,
// read in a world through WorkshopProject.Current.Stage.ShowHitboxes. One look everywhere: Utilities/HitboxOverlay.
// previewer (PlayerPreviewer.DrawProjectile, after the sprites):
HitboxOverlay.Draw(spriteBatch, HitboxOverlay.CenteredOn(ToScreenPosition(proj.Center), proj.Hitbox.Width * _zoom, proj.Hitbox.Height * _zoom));
// world (InterpreterProjectile.PreDraw -> RealProjectileFacade.DrawHitbox, after TryDraw):
HitboxOverlay.Draw(Main.spriteBatch, HitboxOverlay.CenteredOn(_projectile.Center - Main.screenPosition, _projectile.width, _projectile.height));
```

## Why it works / undocumented details
- **Why the box is centred on the center of mass and has no offset:** Terraria hitboxes are axis-aligned and never rotate;
  the sprite is drawn with its origin (the center of mass) on `Projectile.Center`, the hitbox center, and rotates around
  that origin. The origin is the only point of the art that stays put when the sprite turns, so a box attached anywhere
  else would drift around the art as it rotates (or need `Projectile.position` corrected by a rotated offset every tick,
  which fights the tile collision). Keeping the box centred on the pivot is the simplest model that is right in every
  orientation, and it is what the drawing already does: the generated PreDraw / `RealProjectileFacade.TryDraw` /
  `PlayerPreviewer` draw at `Center` with origin = center of mass, so nothing changes there. "Moving the hitbox" is moving
  the center of mass; the Hitbox mode shows the center of mass inside the box for that reason.
- **Rectangle, not square:** the automatic box is still the old square (smaller frame side), so an untouched project
  behaves as before. A custom box may be any W x H in `[MinSide, frame]`; a long box on a sprite that rotates will stick
  out of the art sideways when it flies "the other way". That is the user's call (the hint text says the box is centred,
  the previewer shows the collisions).
- **Clamp at use, not at save:** `ForFrame` clamps the custom box to the frame it is used on, so a re-cut that makes the
  frame smaller (or a sprite sheet whose cut changes) can't leave a box bigger than the art. The stored value is untouched,
  so cutting back restores it.
- **Snapshot:** like the image and cut, the box is read when the sprite is applied (previewer: spawn / Transform Block;
  interpreter: first AI tick / Transform Block). Editing it doesn't resize projectiles in flight (the previewer's
  `KeepHitboxInsideBounds` only runs on a sprite switch). Facing and center of mass stay live reads, as before.
- **Transform Block sprites** are built with `Hitbox = null` (automatic) by `TransformBlock.OpenSpritePicker`; the editor
  only edits the own sprite's box (`WorkshopValues.CustomHitbox`).
- **Dedicated server:** no texture, so the frame size comes from `TryGetFrameSize` (reads the file) and the same `ForFrame`.
- `Projectile.Resize(width, height)` is vanilla; tModLoader's comment in `Projectile.cs.patch`: "Changes the width and
  height of the projectile while preserving the Center" (code-generation.md).
- The editor's handles are drawn by `SpriteBodyView` itself (ui-drag-handle pattern: mouse-down target, Update loop,
  delta since mouse-down), not with `ResizeKnob` children: the box is a rectangle computed at draw time on the fitted
  texture (`TextureFit.FitInto`), so child elements would have to be re-placed every frame. The edge identity reuses
  `Layout.ResizeEdge`, the handle colours reuse `ResizeKnob.DefaultIdleColor` / `DefaultDragColor`.

- **Debug view in a world** draws the REAL box (`Projectile.width/height` around `Center`), not a recomputed one, so it
  shows what tile collision uses; no `gfxOffY` (that offset is visual only). It draws with `Main.spriteBatch` from
  `PreDraw`, where the batch is already begun with the game's zoom matrix (the same batch `Main.EntitySpriteDraw` uses):
  works in-game (tested 2026-11-11). Without a readable sprite, Terraria draws the placeholder after PreDraw, over the box.

## Common mistakes (compile but fail in-game)
- Reading `ProjectileSprite.Hitbox` raw (null for automatic, never clamped): always go through `HitboxForFrame` / `ForFrame`.
- Writing `Projectile.width/height` for one sprite but forgetting `SetSprite`'s `Resize` (or the previewer's
  `SwitchSprite`): the box no longer changes with a Transform Block.
- Adding a draw offset (`DrawOffsetX`, `DrawOriginOffsetY`, a PreDraw position shift) to "move the hitbox": the box
  stays where `Projectile.Center` is; only the art moves, and it then rotates around the wrong point.
- Resizing a hitbox next to a wall in-game: `Resize` keeps the center, nothing pushes the projectile out of the tile it
  now overlaps (UNVERIFIED, code-generation.md). The previewer clamps back inside the box.

## The splash area overlay (2026-11-13, DRAFT, not tested in-game)
"Show damage area" (`WorkshopValues.ShowDamageArea` / `StageDefinition.ShowDamageArea`, a checkbox next to "Show
hitboxes" in both previewer-control layouts) draws each projectile's splash circle with
`Utilities.DamageAreaOverlay.Draw(spriteBatch, screenCenter, screenRadius)`, next to `HitboxOverlay`: a white disc
texture made once on first draw (FNA `new Texture2D(Main.instance.GraphicsDevice, 256, 256)` + `SetData(Color[])`,
alpha-smoothed edge) scaled and tinted (`FillColor`), and a 64-segment outline of MagicPixel strips (rotated, stretched
1 x 1 source), so the outline stays 2 px at any radius. Menu: `PlayerPreviewer` (DrawPosition, radius * zoom), before the
projectiles; world: `InterpreterProjectile.PreDraw` -> `RealProjectileFacade.DrawDamageArea` before the sprite.
Flashes (step 2): `Utilities.DamageAreaFlashes` (a list of (center, radius, age), 12 ticks, `DrawFlash` = the disc in
`FlashColor` fading out). Menu: `PreviewEffects.Flashes`; world: `DamageAreaFlashes.InWorld`, drawn by the first active
`StageDummy` in its PreDraw (`worldPosition - screenPos`), so it outlives the projectile; aged per tick by
`World.DamageAreaFlashSystem` (`ModSystem.PostUpdateEverything`, cleared in `OnWorldUnload`).

## Real examples in this repo
- Content/Workshop/ProjectileHitbox.cs, ProjectileSprite.cs (Hitbox, HitboxForFrame), WorkshopValues.cs (CustomHitbox)
- Content/Previewer/SimulatorProjectile.cs (ApplySprite, HalfHitbox, HandleImpact, KeepHitboxInsideBounds)
- Content/Projectiles/RealProjectileFacade.cs (ApplySprite)
- Content/CodeGeneration/ProjectileExportPlan.cs (ExportSprite.Hitbox), ProjectileMotionCodeGenerator.cs (InitialHitbox, SpriteHitboxWidths/Heights, SetSprite), WeaponCompiler.cs (SetDefaults)
- Content/UI/ControlPanels/SpriteBodyView.cs (BodyViewMode.Hitbox: Layout, PickHitboxTarget, ResizedHitbox, DrawHitbox), SpriteBodyEditor.cs (view toggle, CreateHitboxControls, HitboxText), ISpriteBodyTarget.cs, SpriteBodyPopup.cs; ActionBlocks/Blocks/TransformBlock.cs (TransformSpriteBody)
- Content/UI/WorkshopUIState.cs (LoadWeaponWorkshop: reset on a new image)
- Content/Utilities/HitboxOverlay.cs (the box's look); debug view: Content/Previewer/PreviewerControlPanel.cs (CreateShowHitboxesCheckbox), PlayerPreviewer.cs (DrawProjectile), Content/Projectiles/InterpreterProjectile.cs (PreDraw), RealProjectileFacade.cs (DrawHitbox)
