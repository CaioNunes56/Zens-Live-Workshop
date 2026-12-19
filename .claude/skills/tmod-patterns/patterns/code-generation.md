# Pattern: Generating mod source code (projectile physics, rotation, hitbox, drawing)

Status: DRAFT
Verified on: not yet tested in-game. A hand-rendered sample of the generated projectile compiled cleanly against
tModLoader TML_2026_08 (2026-10-22). Hook signatures were checked in local tModLoader source.
Text re-checked against the current code on 2026-10-23 (Phase 0: shootSpeed, culture-safe numbers, single registration;
Phase 1 step 5: Y-down simulation, `IBehaviorProjectile`; step 9, 2026-10-24: the motion pipeline, motion-pipeline.md).

## Use when
Changing what `WeaponCompiler.GenerateProjectileCode` (or `GenerateWeaponCode`, the ModItem) writes, especially
anything the previewer simulates (motion, rotation, collision, drawing, launch speed). The rule: **the generated
weapon must behave like the previewer**, so every previewer formula gets a generated twin built from the same numbers.

## Don't use when
- Block behaviour: each block writes its own code (`ActionStatements()` for instant blocks, `ToString()` for timed /
  impact; see action-blocks.md / action-blocks-impact.md). Events, chains and flow nodes: behavior-graph.md.

## Code
```csharp
// WeaponCompiler.GenerateProjectileCode (order matters: members, SetDefaults, AI, hooks)
BehaviorCodeGenerator behavior = new BehaviorCodeGenerator(WorkshopValues.Behavior);
ProjectileExportPlan plan = ProjectileExportPlan.Build();                    // sprites, read from WorkshopValues once
ProjectileMotionCodeGenerator motion = new ProjectileMotionCodeGenerator(plan, behavior.GravityOnField);
MotionPipelineCodeGenerator pipeline = new MotionPipelineCodeGenerator(WorkshopValues.Behavior, behavior, motion);
behavior.AppendFields(codeBuilder);         // trigger counters, delay/repeat fire ticks, condition counters, GravityOn

motion.AppendMembers(codeBuilder);          // per-sprite tables, consts (Gravity, AirDrag | rigid-body values + tables), state fields
// SetDefaults: Projectile.width/height = motion.InitialHitbox.Width/.Height (ProjectileHitbox.ForFrame: the user's box or the automatic square; projectile-hitbox.md)
//   Projectile.tileCollide = false only when the Stats panel's "Collides with tiles" is off;
//   Projectile.penetrate = WorkshopProject.Current.Projectile.Penetrate (pierce; -1 = infinite); when it isn't 1 also
//   usesLocalNPCImmunity = true + localNPCHitCooldown = -1 (each NPC once), as InterpreterProjectile.SetDefaults (step 3, tested in-game 2026-11-11: works)
// AI(): animation, motion.AppendAIStart (launch rotation/spin once), elapsedTicks, pipeline.AppendTickStart
//       (velocitySet), behavior.AppendAIFlow, pipeline.AppendTimelinePass (behavior.TimelineActionCode per action),
//       pipeline.AppendStages (1. motion.AppendDefaultForces, 2. steering, 3. overrides, 4. motion.AppendRotation)
// behavior.GenerateOnTileCollide / GenerateEventMethod (OnHitNPC, OnKill), motion.AppendHelperMethods,
// behavior.AppendHelperMethods (the blocks' GeneratedHelpers, each once: FindNearestEnemy, targets.md), motion.AppendPreDraw

// WeaponCompiler.GenerateWeaponCode (the ModItem's SetDefaults): member names from GeneratedCodeConstants
codeBuilder.Append($"\t\t\t{GeneratedCodeConstants.ModItemShootSpeed} = {GeneratedCodeFormat.Float(WorkshopValues.SpeedMultiplier)};\n");
```

Generated PreDraw (draws around the center of mass, like the previewer):
```csharp
public override bool PreDraw(ref Color lightColor)
{
	Texture2D texture = TextureAssets.Projectile[Type].Value;
	int frameHeight = texture.Height / Main.projFrames[Type];
	Rectangle sourceRectangle = new Rectangle(0, frameHeight * Projectile.frame, texture.Width, frameHeight);
	Vector2 origin = new Vector2(<COM_X_PX>f, <COM_Y_PX>f);
	Main.EntitySpriteDraw(texture, Projectile.Center - Main.screenPosition + new Vector2(0f, Projectile.gfxOffY),
		sourceRectangle, Projectile.GetAlpha(lightColor), Projectile.rotation, origin, Projectile.scale, SpriteEffects.None, 0);
	return false;
}
```

## Timeline guards (2026-11-14, timeline-bundles.md)
The timeline pass and each motion stage are written through `BehaviorCodeGenerator.TimelineCode(actions)`: blocks on
identical ticks share one guard with a plain-words comment, a lone block is today's `TimelineActionCode`. To check a
change that moves code: scratchpad `gencompile` (Roslyn compile against tModLoader.dll + run the generated AI() next to
the previewer).

## Parameter values (2026-11-14, automation-tracks.md)
Every parameter value written into the generated projectile goes through `GeneratedParameterValue` (blocks:
`ActionBlock.Code(...)`): the literal it wrote before, or an automation lane's call. `WeaponCompiler.GenerateProjectileCode`
runs inside `GeneratedAutomation.Begin()` (it collects the lanes and writes their helpers last), its AI section inside
`GeneratedAutomation.InHook(elapsedTicks)`, OnKill inside `InHook(ElapsedTicksInOnKill)`. Motion constants become
computed members when automated (`private float Gravity => ...`, same name). The item (`GenerateWeaponCode`) keeps
plain literals: it has no projectile age. Check byte-identity of a non-automated export after any change
(behavior-graph.md "Checking codegen", scratchpad `gencheck`).

## Extra generated classes (2026-11-14, child-projectiles.md)
An export can write more than the projectile and the item: one ModProjectile per child spawner (a Wave Block's ring,
`CodeGeneration.ChildCodeGenerator`, "{ProjectileClass}Wave{n}.cs" + ".png" in the same folder and namespace).
`ProjectileExportPlan.Build()` names them (`Children`, numbered in `ChildSpawners.InRunOrder`) and sets
`WaveBlock.ExportClassName` before the projectile's code is written, like `TransformBlock.ExportSpriteIndex`; the parent's
statement references `ModContent.ProjectileType<Name>()`. `WeaponCompiler.ExportWeapon` saves them
(`ChildCodeGenerator.SaveAll`). The child gets its per-spawn values through `NewProjectile`'s ai0..ai2 (written with
`Code(parameter)`, so automated ones are lane calls at the parent's age) and its fixed settings as constants. Check:
scratchpad `wavecheck` (Roslyn compile of parent + children, each compiled child against the previewer's PreviewChild).

## Why it works / undocumented details
- **Units:** the previewer simulation uses Terraria's conventions: px/tick at a fixed 1/60 s step, Y down
  (Terraria: px/tick at 60 ticks/s, Y down). Values carry over unchanged, gravity included (`velocity.Y += Gravity`
  in both), with no Y flips anywhere. Angles are screen/world space (Y down, clockwise) in both, the same as
  SpriteBatch rotation and `Projectile.rotation`. The only conversion is a direction the user enters as a
  counter-clockwise angle (CircularSlider: Speed/Teleport direction, the previewer's shooting angle): it goes through
  `UserDirection.ToScreen` once, where the block computes its vector, and that vector is written as is.
- **Rotation:** both use `velocityAngle - WorkshopValues.SpriteFacing`, both at launch and every tick in Simple mode
  while the projectile moves (`velocity != Vector2.Zero`; previewer: `RotationFollowsVelocity`, motion-pipeline.md).
  The old hard-coded `+ MathHelper.PiOver2` was only right for the default facing (-pi/2, art pointing up).
- **Simple mode:** the previewer drags only X (it saves the falling speed before the drag) and then adds gravity.
  The generator matches that: `velocity.X *= AirDrag; velocity.Y += Gravity;`.
- **Rigid body:** `RigidBodyPhysics.Step` is transliterated into the generated `StepRigidBody`. Values that only
  depend on the sprite and the sliders are baked in through the same helpers Step uses (`DragCoefficient`, `Mass`,
  `Inertia`, `SpinDamping`). The silhouette's 64 shadow samples are written as `float[]` tables, and the
  interpolation is `SpriteSilhouette.Lerp` copied verbatim. If you change Step or Lerp, change the generator.
- **Hitbox** (projectile-hitbox.md): Terraria hitboxes are axis-aligned and don't rotate, so the box is always centred
  on the center of mass (the draw origin, the only point that stays put when the sprite turns) and has no draw offset.
  `ExportSprite.Hitbox = sprite.HitboxForFrame(frameWidth, frameHeight)` = the user's custom W x H clamped to the frame,
  else the automatic square (side = the frame's smaller dimension). The previewer collision resolves the same box from
  the frame it draws, so impacts line up. With no readable sprite, `ProjectileHitbox.Default` (the old 16 px) is used.
- **Drawing:** the default ModProjectile drawing (`Main.DrawProj_DrawNormalProjs`) rotates around an origin built
  from vanilla locals (`num138`) plus `DrawOffsetX` / `DrawOriginOffsetY` / `DrawOriginOffsetX`, applied in
  `ProjectileLoader.DrawOffset`. The initial value of `num138` is unpatched vanilla code that isn't in the local
  checkout, so getting a center-of-mass origin out of those fields would mean guessing. PreDraw draws explicitly
  instead.
  - The PreDraw body follows ExampleMod's `ExampleAdvancedAnimatedProjectile.PreDraw`.
  - The signature `public virtual bool PreDraw(ref Color lightColor)` is in `ModProjectile.cs` ("Return false to
    stop the vanilla projectile drawing code").
- **Per-projectile state** (`_spin`, `_motionInitialized`, the graph's counters and timers): tModLoader creates a new
  ModProjectile per projectile (`ModType.NewInstance`: `Activator.CreateInstance(GetType(), true)`, ModType.cs), so
  plain instance fields with initializers work. The graph's state is declared as state slots and
  `BehaviorCodeGenerator` allocates its fields generically (`GeneratedStateFields`: `{base}{n}{Key}`, e.g.
  `delay0FireTick`, `branch0Count`, `repeat0NextRunTick`, `tileImpactLink0Triggers`, in `BehaviorGraph.LinksInRunOrder()` order), and writes
  `SendExtraAI` / `ReceiveExtraAI` after OnKill when a slot is Synced (state-slots.md).
- **Ticks:** every seconds-to-ticks conversion is `TickRule` (behavior-graph.md "Tick rule"). The timeline's numbers
  come from the block (`ActionBlock.StartTick`, `TimedActionBlock.EndTick`, `TimedActionBlock.TimelineWindowCondition`
  for the window test, which the pipeline's default-forces check reuses), the lifetime from `WeaponCompiler.LifetimeTicks`, the "after N seconds"
  threshold from `ElapsedAtLeastCondition.ThresholdTicks`, Delay/Repeat waits from `DelayNode.DelayTicks` /
  `RepeatNode.IntervalTicks`; the previewer compares its `ElapsedTicks` with the same members. Elapsed ticks outside
  AI(): `GeneratedCodeConstants.ElapsedTicksInAnyHook`, in OnKill `ElapsedTicksInOnKill` (OnKill's `timeLeft` parameter:
  Projectile.Kill zeroes Projectile.timeLeft first; conditions use `BehaviorCondition.ElapsedTicksExpression`).
- **Numbers:** never interpolate a number with the current culture. Floats: `GeneratedCodeFormat.Float` (invariant
  culture, shortest round-trip form, `f` suffix, no `-0f`). Ints (tick counts, sizes):
  `value.ToString(CultureInfo.InvariantCulture)`.
- **Launch speed (ModItem):** the previewer launches at `PreviewerShootingAngle * SpeedMultiplier`
  (`PlayerPreviewer.DrawProjectile`), and `PreviewerShootingAngle` is a unit vector (`PreviewerControlPanel.Update`
  sets it to `(cos, sin)` of the angle slider every frame), so the launch speed is `SpeedMultiplier` px/tick.
  `GenerateWeaponCode` writes it as `Item.shootSpeed` (`GeneratedCodeConstants.ModItemShootSpeed`). Terraria reads
  it in `Player.ItemCheck_Shoot` (`float speed = sItem.shootSpeed;`, in `TmodRepo/.../patches/tModLoader/Terraria/Player.cs.patch`),
  and divides it by `inverseMeleeSpeed` (= `1 / GetTotalAttackSpeed(DamageClass.Melee)`) for melee items, so melee
  speed bonuses make the in-game shot faster than the previewer. ExampleGun: "measured in pixels per frame". Only the
  speed is exported: the previewer's shooting angle is preview-only aim.
- **Export (what the Create button writes):** `WeaponCompiler.ExportWeapon()` writes every generated file into
  `WeaponCompiler.ExportFolder()`: a folder named after the item's class inside `WorkshopValues.OutputPath` (the folder
  chosen in the file explorer), e.g. ".../MyMod/Content/Items/SwordOfDoom/", not nested again when the chosen folder already
  has that name (the user, 2026-11-14: a weapon's files grow with its blocks; temporary until the weapon and the
  projectile are created separately; DRAFT, not tested in-game). All files use `WeaponCompiler.GeneratedNamespace()` so the
  item's `ModContent.ProjectileType<...>` resolves. The namespace is the export folder's path inside ModSources
  (`GeneratedIdentifiers.NamespaceForFolder`: "..../ModSources/MyMod/Content/Items/SwordOfDoom" -> `MyMod.Content.Items.SwordOfDoom`): tModLoader's
  default `Texture` is namespace path + class name, so only then the PNGs next to the .cs load. A folder outside
  ModSources gets its own name, a folder name that isn't an identifier is cleaned up; both log a warning (2026-11-11,
  item stats step 3, tested in-game 2026-11-11: works; it used to be the fixed `ArsTest.Content.Items`):
  - the projectile: `<ProjectileClassName()>.cs` + its texture(s) (`SaveGeneratedWeaponCode`): the class name is the
    sprite's file name through `GeneratedIdentifiers.ToClassName` (+ "Projectile" if it equals the item's), and every
    exported file is named after it, never after the user's file (Texture = namespace path + class name);
  - the item: `<ItemClassName>.cs` + `<ItemClassName>.png` (`SaveGeneratedItemCode`). `ItemClassName` =
    `GeneratedIdentifiers.ToClassName(weapon.Name, WeaponState.DefaultName)`: words split at non-letters/digits, first
    letter of each made upper case, the rest kept ("MyWeapon" -> `MyWeapon`, "sword of doom" -> `SwordOfDoom`), accents and
    apostrophes dropped, ASCII only, a leading digit prefixed. A comment above the class says the typed in-game name (the
    in-world weapon shows it with SetNameOverride; a real mod's name comes from its localization file). tModLoader's default
    `ModItem.Texture` is the namespace path + class name, so the PNG sits next to the .cs. For now the sprite is always
    the previewer's sword, `RuntimeItem.png`, exported from the .tmod with [mod-asset-export.md](mod-asset-export.md);
    sword creation isn't part of the workshop yet. Item stats come from `WorkshopProject.Current.Weapon`
    (`ItemDefinition` over `WeaponState`'s parameters, the Stats panel), the same object the in-world RuntimeItem
    applies, so the exported item = the one tested in the arena (2026-11-11, step 2, tested in-game 2026-11-11: works):
    `damage`, `knockBack`, `useTime`/`useAnimation` (`UseTicks`), `crit`, `DamageType` (`DamageClass.{Class}`),
    `autoReuse = true` / `noMelee = true` / `scale` written only when they differ from Item.SetDefaults' (false,
    false, 1), `value = Item.sellPrice(p, g, s, c)` (`ItemDefinition.SellPrice`; the in-world item calls the same
    method), `DamageType = DamageClass.{Class}` (the class picked with the selection cards, `WorkshopValues.SelectedWeaponClass`), `rare = ItemRarityID.{WeaponRarity member}` (member names = the `ItemRarityID` field names; in world
    `WeaponRarity.ToItemRare()` = `ItemRarityID.Gray + index`). With the defaults the output is byte-identical to before.

### Sound files (Sound Block, file source)
- `ProjectileExportPlan.Build()` also lists the sound files: one per distinct readable file chosen by a SoundBlock
  that runs (any event, chained ones too; drafts skipped), and sets `SoundBlock.ExportSoundSuffix` ("_Sound<i>").
  `SaveSounds` copies them as `<Class>_Sound<i>.<ext>` next to the main texture; the block writes
  `SoundEngine.PlaySound(new SoundStyle(Texture + "_Sound<i>"), Projectile.position);` (audio-files.md).

### Several sprites (Transform Block)
- `ProjectileExportPlan.Build()` lists the sprites: index 0 is the projectile's own sprite, then one per
  TransformBlock with a readable sprite, in timeline order. It also sets `TransformBlock.ExportSpriteIndex`. The code
  (`GenerateProjectileCode`) and the files (`SaveGeneratedWeaponCode`) each build it the same way, so indices and
  file names agree.
- Everything per sprite is an array indexed by `_spriteIndex`: `SpriteFrameCounts`, `SpriteHitboxWidths`,
  `SpriteHitboxHeights`, `SpriteFacings`, `SpriteOrigins`, plus the rigid-body `SpriteUsesRigidBody`, `BodyMasses`,
  `BodyInertias`, `CenterOfMassOffsets`, `ShadowWidths[][]` and `ShadowCenters[][]`.
- Textures: `<Class>_Transform<i>.png` next to the main texture (vertical strip when animated), loaded with
  `ModContent.Request<Texture2D>(Texture + suffix)` in `Load()` (see extra-textures.md).
- The generated `SetSprite(index)` mirrors `SimulatorProjectile.SwitchSprite`: index, `frame = frameCounter = 0`,
  and `Projectile.Resize(SpriteHitboxWidths[index], SpriteHitboxHeights[index])`. Resize is vanilla; tModLoader's doc comment in `Projectile.cs.patch` says
  it "Changes the width and height of the projectile while preserving the Center".
- UNVERIFIED in-game: a hitbox that grows next to a wall. The previewer clamps the projectile back inside the box
  (`KeepHitboxInsideBounds`); in-game, `Resize` keeps the center and nothing pushes the projectile out of a tile it
  now overlaps.

## Common mistakes (compile but fail in-game)
- Adding a previewer physics tweak without the generated twin: the exported weapon flies differently.
- Writing floats with `$"{value}f"`: on a pt-BR machine that is `0,99f`, which does not compile.
- Removing `return false` from PreDraw: the sprite is drawn twice, once around the wrong origin.
- Writing a block's velocity change outside its motion stage (e.g. a steering block whose generated code sits in the
  timeline pass): the default forces then run after it in one place and before it in the other (motion-pipeline.md).
- UNVERIFIED approximations:
  - The launch direction in-game comes from Terraria's aiming (towards the cursor for a normal shooting item; the
    vanilla direction code isn't in the local checkout), not from the previewer's angle. Only the speed matches.

## Real examples in this repo
- Content/CodeGeneration/WeaponCompiler.cs, BehaviorCodeGenerator.cs, MotionPipelineCodeGenerator.cs, ProjectileMotionCodeGenerator.cs, ProjectileExportPlan.cs, GeneratedCodeFormat.cs, GeneratedCodeConstants.cs
- Content/CodeGeneration/ChildCodeGenerator.cs (a second ModProjectile class per Wave Block)
- Content/Workshop/RigidBodyPhysics.cs, SpriteSilhouette.cs, ProjectileHitbox.cs, ProjectileSprite.cs
- Content/Previewer/SimulatorProjectile.cs (the formulas being mirrored), PlayerPreviewer.cs (DrawProjectile: launch)
- Block code in Content/ActionBlocks/Blocks/ (`ActionStatements()` / `ToString()` overrides)
