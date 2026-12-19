# Pattern: In-world interpreter (a real ModProjectile running the behaviour graph, the weapon that shoots it)

Status: VERIFIED (except `RealWorld`, the world effects added 2026-11-12, Plans/NewBlocks.md step 3: NOT tested in-game yet)
Tested in-game 2026-11-08 by the user (singleplayer, tML 2026.9): `/zlw item`, the RuntimeItem shooting the workshop projectile, impacts on the arena's slopes, half blocks and platforms: all work. Multiplayer: still untested.

Verified on: NOT tested in-game. Written 2026-11-08 (in-world spike, steps 1 + 2), compiles on tModLoader TML_2026_09
with no new warnings. What IS verified:
- The hook order, read from tModLoader's IL with Mono.Cecil (tModLoader.dll, `Terraria.Projectile.Update` /
  `HandleMovement` / `Kill`, `Terraria.Player.ItemCheck_Inner`) and from Projectile.cs.patch / ProjectileLoader.cs
  (see "Why it works").
- Headless (scratchpad `worldharness`): all 9 previewer harness scenarios, walls removed, run on a real
  `Terraria.Projectile` + `InterpreterProjectile` in `Projectile.Update`'s order (AI, `position += velocity`,
  `timeLeft--`, `Kill()` at 0; real `Projectile.Kill` -> `OnKill`, real `Main.player[0]` as the owner). Against
  `SimulatorProjectile`: every ElapsedTicks, active flag, RotationFollowsMotion and death tick is identical. Velocity,
  rotation, spin and position agree to float rounding (max 2e-5 px without steering; with Recall up to 0.007 px at the
  origin and 0.2 px at world (1000, 2000), because Terraria integrates `position` (top-left) and the previewer the
  center, and Recall steers from the position). One harmless difference: after a kill in AI the previewer still adds
  1 to its counter for that tick, the facade keeps the age at death.
- NOT covered headless: real tile collision (`HandleMovement`, slopes, half blocks), NPC hits, drawing, the item use.

## Use when
- Running the workshop's projectile in a real world without a rebuild: `InterpreterProjectile` (one ModProjectile
  type) + `RealProjectileFacade` (`IBehaviorProjectile` + `IMotionBody` over a `Projectile`).
- Giving the workshop weapon (`RuntimeItem`) its stats at run time, between uses (`CanUseItem`).
- Reading the user's work from world code: `WorkshopProject.Current` (`.Weapon`, `.Projectile`), never `WorkshopValues`.

## Don't use when
- The menu previewer: `SimulatorProjectile` (previewer-simulation.md). Same runner, different host.
- Changing how the graph runs: `BehaviorRunner` + its generated twin (behavior-runner.md).
- Exported mods: generated code (code-generation.md). The interpreter mirrors it, it doesn't replace it.
- The world to test in (the workshop arena subworld, entering/leaving it): subworld-arena.md.

## Code
```csharp
// Content/Projectiles/InterpreterProjectile.cs (namespace ZensLiveWorkshop.Content.Projectiles)
public class InterpreterProjectile : ModProjectile
{
    private RealProjectileFacade _facade;   // facade + motion body + StateStore, one per projectile
    private BehaviorRunner _runner;         // one per projectile
    private bool _launched;

    public override string Texture => PlaceholderTexture;   // an existing mod texture (RuntimeItem): drawn only without a readable user sprite

    public override void SetDefaults()      // every new projectile, every machine (and the template at load)
    {
        ProjectileDefinition definition = WorkshopProject.Current.Projectile;   // ONE access point (decision 5)
        int lifetimeTicks = definition.LifetimeTicks;                           // WeaponCompiler.LifetimeTicks, like the generated LifeTime
        Projectile.width = Projectile.height = ProjectileHitbox.DefaultSize;    // real size on the first AI tick (Resize keeps the center)
        Projectile.aiStyle = -1; Projectile.friendly = true; Projectile.hostile = false;
        Projectile.penetrate = definition.Penetrate;                            // pierce (Stats panel); -1 = infinite
        Projectile.tileCollide = definition.CollidesWithTiles;                  // Stats "Collides with tiles"; generated only when false
        if (definition.UsesLocalNPCImmunity) { Projectile.usesLocalNPCImmunity = true; Projectile.localNPCHitCooldown = -1; }  // each NPC once
        Projectile.timeLeft = lifetimeTicks;
        _facade = new RealProjectileFacade(Projectile, definition, lifetimeTicks);
        _runner = new BehaviorRunner(definition.Behavior, _facade, _facade);   // no listener in a world
    }
    public override void OnSpawn(IEntitySource source) => _runner.OnSpawn();   // only reports the Spawn event
    public override void AI()
    {
        if (!_launched) { _launched = true; _facade.Launch(); }  // own sprite + hitbox, launch rotation, spin (generated AppendAIStart)
        _facade.AdvanceAnimation();
        _runner.AI();
    }
    public override bool OnTileCollide(Vector2 oldVelocity) { _facade.ImpactOldVelocity = oldVelocity; return _runner.OnTileCollide(); }
    public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone)    // 2026-11-13: hit context + netUpdate
    {
        _facade.BeginHit(target.whoAmI, damageDone);
        try { _runner.OnHitNPC(); } finally { _facade.EndHit(); }
        if (MotionPipeline.ChangesMotionOn(graph, GraphEventType.HitNPC)) Projectile.netUpdate = true;
    }
    public override void OnKill(int timeLeft) { _facade.MarkKilled(timeLeft); _runner.OnKill(); }   // MarkKilled FIRST
    public override bool PreDraw(ref Color lightColor) => !_facade.TryDraw(lightColor);
}

// Content/Projectiles/RealProjectileFacade.cs: the projectile-facade table's "real Projectile" column, plus
//   ElapsedTicks => lifetimeTicks - (timeLeftAtKill ?? Projectile.timeLeft)
//   IMotionBody: Simple  velocity.X *= AirDrag; if (gravityOn) velocity.Y += Gravity;
//                rigid   RigidBodyPhysics.Step(ref Projectile.velocity, ref Projectile.rotation, ref _spin, ...)
//   rotation:    if (MotionPipeline.RotationFollowsVelocity(this)) Projectile.rotation = velocity.ToRotation() - facing (Simple)
//   sprite:      PreviewTextureCache.Get(path) (client only), cut = sprite.AnimatedCutFor(w, h), Projectile.Resize(hitbox)
//   drawing:     Main.EntitySpriteDraw(texture, Center - Main.screenPosition + (0, gfxOffY), frameRect,
//                    GetAlpha(lightColor), rotation, centerOfMass * frameSize, scale, SpriteEffects.None, 0)

// Content/Items/RuntimeItem.cs: stats applied between uses (SetDefaults keeps what the previewer needs)
public override bool CanUseItem(Player player)
{
    ApplyWorkshopStats(WorkshopProject.Current.Weapon);   // damage, knockBack, crit, DamageType, Swing, useTime/useAnimation,
    return base.CanUseItem(player);                       // autoReuse, noMelee, scale, UseSound Item1, shoot = InterpreterProjectile,
}                                                         // shootSpeed, + the display stats below
// Display-only stats follow the Stats panel at once (2026-11-11, step 2, tested in-game 2026-11-11: works):
public override void UpdateInventory(Player player) => ApplyDisplayStats(WorkshopProject.Current.Weapon);  // rare, value
// ApplyDisplayStats also does Item.SetNameOverride(weapon.Name) (the typed name; 2026-11-11, step 3, tested in-game 2026-11-11: works).
// SetDefaults also calls ApplyDisplayStats (it used to set White / 0 while the generated item had Green / 1 gold).

// Content/Commands/WorkshopCommand.cs: "/zlw item" (ExampleMod's ExampleItemCommand shape; same command also has
//   "/zlw arena" / "/zlw leave": the test world, pattern subworld-arena.md)
caller.Player.QuickSpawnItem(new EntitySource_DebugCommand("..."), ModContent.ItemType<RuntimeItem>(), 1);
```

## Why it works / undocumented details
- Automation (2026-11-14, automation-tracks.md): `AI()` calls `_facade.ApplyAutomatedStats()` after the animation and
  before `_runner.AI()`: the splash radius, `Projectile.damage` and `Projectile.knockBack` from their lanes at the
  projectile's age (damage / knockback scaled from the values `Launch()` kept on the first AI tick), as the generated
  AI() does. Physics reads (`ProjectileDefinition.Gravity`...) are automated by the runner's clock.
- **One update of a projectile** (tModLoader.dll IL, `Terraria.Projectile.Update(int)`, extraUpdates loop
  `while (numUpdates >= 0)`): `oldVelocity = velocity` (IL_0402) -> `AI()` (IL_0499; Projectile.cs.patch `AI()` ->
  `ProjectileLoader.ProjectileAI`: PreAI, VanillaAI (aiStyle -1: nothing), AI, PostAI, ProjectileLoader.cs:142-157) ->
  `HandleMovement` (IL_1221) -> `Damage()` (IL_1575, NPC hits -> `OnHitNPC`) -> `timeLeft--` (IL_1cf4..1d09; a second
  decrement only for DD2 turrets) -> `if (timeLeft <= 0) Kill()` (IL_1d18), `if (penetrate == 0) Kill()` (IL_1d26) ->
  net sync. So `LifeTime - timeLeft` is the same in AI, OnTileCollide and OnHitNPC of one tick, and goes up after:
  exactly the previewer's `ElapsedTicks` and the generated `elapsedTicks`. 0 on the first AI tick.
- **HandleMovement**: `lastVelocity = velocity` at its start (IL_0053, i.e. after AI), tile collision (TileCollision /
  SlopeCollision), collided = `lastVelocity != velocity` (IL_155e..1570), then `ProjectileLoader.OnTileCollide(this,
  lastVelocity)` (IL_1951; patch line 1351). For aiStyle -1, a true return ends in `position += velocity; Kill();`
  (IL_50e0..50f8), then `UpdatePosition` (IL_50ff: `position += velocity` when ShouldUpdatePosition). The generated
  OnTileCollide returns the same value, so dying on impact is Terraria's own code in both.
- **Kill** (`Terraria.Projectile.Kill`, IL_0001 `if (!active) return;`): saves timeLeft, **sets `timeLeft = 0`**, then
  PreKill, vanilla effects, `ProjectileLoader.OnKill(this, savedTimeLeft)` (patch line 1995), `active = false`. So
  `LifeTime - Projectile.timeLeft` is the full lifetime inside OnKill and after a kill in mid-AI: the facade takes the
  age from OnKill's parameter (`MarkKilled`, called before the runner). "Once" is Terraria's guard.
- **OnSpawn** (`Projectile.NewProjectile`, patch line ~750): last, after velocity, owner and `ApplyStatsFromSource`;
  only on the machine that spawns it (ModProjectile.cs doc). So launch setup is done on the first AI tick (every
  machine), and OnSpawn only reports the Spawn event.
- **One ModProjectile instance per projectile**: `ProjectileLoader.SetDefaults` -> `NewInstance(projectile)` ->
  `Activator.CreateInstance` (ModType.cs:130-138, CloneNewInstances false), then `SetDefaults()` on it. Field
  initializers run per projectile; projectiles aren't cloned.
- **Item stats between uses** (`Terraria.Player.ItemCheck_Inner` IL): `ItemCheck_CheckCanUse` (-> CombinedHooks.CanUseItem
  -> ModItem.CanUseItem, IL_02f1) is only reached when `controlUseItem && releaseUseItem && itemAnimation == 0 &&
  useStyle != 0` (IL_02a1..02c7), and comes before `ItemCheck_StartActualUse` (IL_0424: ApplyItemAnimation reads
  useAnimation, then UseSound) and `ItemCheck_OwnerOnlyCode` -> `ItemCheck_Shoot` (reads shoot, shootSpeed, then
  NewProjectile). So stats set in CanUseItem never change mid-swing. Precedent for runtime stat changes: ExampleMod
  Old/ExampleDualUseWeapon (CanUseItem), UseStyleShowcase (UseItem + NetSend/NetReceive + `Item.NetStateChanged()`).
- **Same numbers as the generated code**: lifetime (`WeaponCompiler.LifetimeTicks`), hitbox (`ProjectileSprite.HitboxForFrame`
  -> `Projectile.Resize(width, height)`; projectile-hitbox.md), rigid
  body (`RigidBodyPhysics.Step`, the formulas the generator bakes), rotation rule (`MotionPipeline.RotationFollowsVelocity`
  = the generated `velocity != Vector2.Zero`), drawing (generated PreDraw / ExampleAdvancedAnimatedProjectile), item
  stats (`ItemDefinition` = `GenerateWeaponCode`'s sources).
- **Frames without Main.projFrames**: the facade keeps its own frame index and draws the cut's rectangle from the user's
  sheet, so the per-type `Main.projFrames[Type]` (1) never matters; the generated code re-packs a vertical strip instead.
- **Placeholder texture**: `ModProjectile.Texture` must name an existing asset (AutoStaticDefaults requests it): the
  RuntimeItem sword, path built with tModLoader's default rule (namespace + name, '.' -> '/', ModProjectile.cs:55).
- **Live vs snapshot** (as the previewer): physics, facing and center of mass are read live from the definition;
  lifetime (SetDefaults) and the sprite image/cut/hitbox (first AI tick) are snapshots.

## Multiplayer (not done; what it needs, decision 3/5)
- `WorkshopProject.Current` must be the synced project document on every machine (today each reads its own statics).
- Several definitions: pass the definition id through `ai[]` at spawn so other clients pick the same one (TODOS.md).
- Synced state slots: done 2026-11-13 (Plans/NewBlocks.md step 8, headless round-trip only): `SendExtraAI` writes, and
  `ReceiveExtraAI` reads, every Synced slot of the graph in `BehaviorStateOwners.SyncedSlots(graph)` order (the order
  the generated SendExtraAI uses: links in run order, their nodes and conditions, then the motion pipeline's shared
  owners), int / float / bool / Vector2 (X then Y) as the generated code writes them, through
  `StateStore.GetBoxed` / `SetBoxed` (no netUpdate on the receiving side). Both machines must run the same graph, or
  ProjectileLoader logs a read underflow (the project isn't synced in multiplayer yet).
- OnHitNPC runs on the owner only: when an action there changes the motion the interpreter sets `netUpdate` (as the
  generated OnHitNPC does; fixed 2026-11-13, enemy-effects.md). The hit context (`World.HitEnemy` / `HitDamage`) is set
  around the runner's call.
- Sprites/sounds: user files exist on one disk; a dedicated server loads no texture (`Main.dedServ`) and reads the
  hitbox size from the file (`ProjectileHitbox.TryGetFrameSize`), which it doesn't have yet.
- Item stats: NetSend/NetReceive + `Item.NetStateChanged()` (ExampleMod UseStyleShowcase).

## Common mistakes (compile but fail in-game)
- Computing the age as `LifeTime - Projectile.timeLeft` in OnKill (or after a kill in AI): it's the full lifetime,
  because Kill zeroes timeLeft first. Use OnKill's `timeLeft` parameter (`MarkKilled` before `runner.OnKill()`).
  The generated code still has this bug (TODOS.md "Bugs").
- Doing the launch setup in OnSpawn: other clients never run it.
- Setting `shoot`/`useTime` in RuntimeItem.SetDefaults: the menu previewer's item uses SetDefaults too.
- Loading a Texture2D on a dedicated server (no graphics device), or in SetDefaults (also runs at mod load).
- Sharing a runner or StateStore between projectiles (static field): delays, repeats and limits leak across shots.
- Reading `WorkshopValues` from world code instead of `WorkshopProject.Current`: blocks the project-document swap.
- `/zlw` needs the mod reloaded after a build, like any ModCommand.

## Changed 2026-11-12 (Plans/NewBlocks.md step 3), NEEDS A RE-TEST IN-GAME
- `RealProjectileFacade.World` = a `RealWorld` (Content/Projectiles/RealWorld.cs, behavior-world.md): the Particles and
  Screen Shake blocks' `Dust.NewDustPerfect` + `noGravity` and `PunchCameraModifier` (arena: `StageCamera.AddShake`,
  stage-lock-camera.md), both skipped on a dedicated server. Nothing else in the interpreter changed; headless, the
  in-world traces of every older scenario are identical to before and the effect blocks don't change the motion.

## A second interpreter type: ChildProjectile (2026-11-14, NOT tested in-game)
Child projectiles a block spawns (the Wave Block's ring) run as `Projectiles.ChildProjectile`, one ModProjectile type for
every child, hosting the spawner's `ChildBehavior` over a `RealChildBody`; it learns its spawner from OnSpawn's
`ChildSpawnSource` (owner) or from the index in SendExtraAI (other machines), its per-spawn values from ai[0..2].
See child-projectiles.md and custom-collision.md. Later children that run a timeline (after-death, Spawn projectile)
are meant to host a BehaviorRunner over a RealProjectileFacade inside their behaviour.

## Real examples in this repo
- Content/Projectiles/InterpreterProjectile.cs, Content/Projectiles/RealProjectileFacade.cs, Content/Projectiles/RealWorld.cs
- Content/Projectiles/ChildProjectile.cs, ChildSpawnSource.cs, RealChildBody.cs (child projectiles)
- Content/Workshop/Definitions/WorkshopProject.cs, ItemDefinition.cs, ProjectileDefinition.cs
- Content/Items/RuntimeItem.cs (CanUseItem, ApplyWorkshopStats), Content/Commands/WorkshopCommand.cs
- Content/Previewer/SimulatorProjectile.cs (the other host of the same runner)
