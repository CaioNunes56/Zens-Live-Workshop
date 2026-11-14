# Effect blocks: child projectiles + the Wave Block (shape Ring)

Status: approved by the user 2026-11-14 (all five questions answered with the recommendation, see "Decisions");
item 1 BUILT 2026-11-14 (commits b23da70 onwards), compiles, headless checks pass; NOT tested in-game (step 9's
checklist). "As built" below lists where the build differs from the design.
Background: TODOS.md "Area and visuals" > "Child projectiles + Wave block", items 1, 2, 2b, 3. Branch `feature/new-blocks`.

The step: a block can spawn **another projectile** (a child). The first use is the **Wave Block**: a ring that grows
from where it was spawned and fades, and hits each enemy once when its edge reaches it. It is always a real projectile
(only projectiles deal damage); with "Deals damage" off it is a visual only.

## What the user sees

**Wave Block** (Effects group, instant, all four events: Timeline (default, start 0.5 s, can repeat like any timeline
block), On impact, On hit NPC, On death). Info: "Sends out a ring that grows and fades, hitting each enemy once as its
edge reaches it." Config menu (Options section, after the Label):

| Control | Label | Default | Range / options | Automatable |
|---|---|---|---|---|
| Slider | Start radius (px) | 16 | 0..600 | yes |
| Slider | End radius (px) | 160 | 0..600 (smaller than the start = a ring closing in) | yes |
| Slider | Duration (s) | 0.5 | 0.05..5 (ticks: `TickRule.RoundedTicks`, at least 1) | yes |
| OptionToggle | Growth | Steady | Steady / Fast then slow (ease-out) | no (option) |
| Slider | Fades from (%) | 50 | 0..100 of its life, then fades linearly to 0 | no (Q1) |
| Slider | Edge width (px) | 24 | 2..200: the band that hits, and the built-in ring's line | no (Q1) |
| Note + buttons | "Sprite: the built-in ring..." / "Sprite: name (4 frame(s))..." + "Choose sprite...", "Use built-in ring" | built-in ring | the Transform Block's picker + cutter (animated sheets); "Use built-in ring" only once a sprite is chosen | no |
| Dropdown | Colour | White | White, Gold, Orange, Red, Pink, Purple, Blue, Cyan, Green (tints an own sprite too; White = as drawn) | no |
| Checkbox | Deals damage | on | | no |
| Slider (int) | Damage (%) | 50 | 1..300 of the projectile's damage; hint says so. Shown when Deals damage | yes |
| Slider (int) | Knockback (%) | 100 | 0..300 of the projectile's knockback. Shown when Deals damage | yes |

Hints (hover) explain each one; "Own sprite" without a chosen sprite draws the built-in ring (the note says so).
Automated values are read **when the wave is spawned**, at the projectile's age (a repeating wave can grow from pulse to
pulse); a wave never changes after it left.

**Menu previewer:** the ring appears at the projectile's position when the block runs and grows there (it does not
follow the projectile), drawn over the box like the projectiles; with "Show damage area" its edge band is drawn in the
damage-area orange. No enemies in the menu: nothing is hit. **Arena:** the same ring in the world; each stage dummy shows
one damage number per wave when the edge passes over it; "Show damage area" draws the band there too.

**Hit rule (one rule, `WaveRing.Touches`):** an enemy is touched when its hitbox reaches into the band swept by the
edge since the last tick: from `min(previous, current radius) - edge / 2` to `max(...) + edge / 2` (the nearest point
of its hitbox inside the outer circle, its farthest corner outside the inner one). So a fast ring skips nobody, and an
enemy wholly inside the start radius is never hit (a wave On hit NPC with a start radius bigger than the enemy hit
leaves that enemy alone, as the splash does). Each enemy once per wave (local NPC immunity, cooldown -1); two waves =
two hits. Knockback pushes away from the wave's centre. A wave's hits are its own: they don't run the projectile's
On hit NPC actions or its splash area.

## Architecture

### The mechanism (shared by every child kind)

- **`Behavior/Children/`** (no Terraria, UI or WorkshopValues, like `Targets/` and `Motion/`):
  - `IChildSpawner`: what a spawning block implements: `ChildBehavior CreateChild()`.
  - `ChildSpawn`: one spawn request: the spawner, centre, velocity, damage, knockback, and `Ai0..Ai2` (the three
    values the generated child reads from `Projectile.ai[]`; for the Wave: start radius, end radius, duration ticks).
  - `ChildBehavior` (abstract, one instance per child projectile): `Begin(IChildBody)`, `Tick(IChildBody)`,
    `Touches(IChildBody, Rectangle enemyHitbox)`, `HitDirection(...)`, `Draw(IChildBody, IChildCanvas)`.
  - `IChildBody`: the child seen by its behaviour (Center, AgeTicks, LifetimeTicks settable once in Begin, `Ai(i)`,
    `Resize`, `World`, `Kill`). `IChildCanvas`: "draw this texture here" in the body's space (menu: zoom + spawn-relative;
    world: minus `Main.screenPosition`).
  - `ChildSpawners.InRunOrder(graph)`: the connected spawner blocks in `BehaviorGraph.LinksInRunOrder()` order; an
    index into it is how another machine finds a child's spawner.
- **Spawning:** `IBehaviorWorld.SpawnChild(ChildSpawn)` (new world member, named after `Projectile.NewProjectile`). The
  block calls it only where `World.IsOwnerMachine` (AI, OnTileCollide and OnKill run on every machine; vanilla spawns
  on the owner, ExampleExplosive.OnKill). New facade member `IBehaviorProjectile.Knockback` (`Projectile.knockBack`;
  menu: the Stats panel's Knockback), so the block computes damage and knockback in one place: damage =
  `Math.Max(1, MotionPipeline.StrikeDamage(projectile) * percent / 100)` (int, as Lifesteal; the held damage when stuck,
  as Splash Burst), 0 when Deals damage is off.
- **Menu host:** `Previewer/PreviewChildren` (the previewer's list, owned by `PlayerPreviewer` like `PreviewEffects`,
  given to `PreviewWorld`): `PreviewChild` = an `IChildBody` in simulation space with its own `ElapsedTicks`. A child
  spawned during a tick takes its first tick on the next one (pending list), is stepped in the same fixed 1/60 loop
  after the projectiles, removed at its lifetime, and outlives its parent. `PreviewWorld.Detached` discards spawns.
- **World host:** `Projectiles/ChildProjectile` (ONE ModProjectile type for every interpreted child) +
  `Projectiles/RealChildBody`. SetDefaults: aiStyle -1, friendly, penetrate -1, `usesLocalNPCImmunity` +
  `localNPCHitCooldown = -1`, tileCollide false, a placeholder timeLeft. OnSpawn (spawning machine only): its source is a
  `ChildSpawnSource : EntitySource_Parent` carrying the spawner; copies the parent's `DamageType`. First AI tick (every
  machine): resolve the behaviour (the source's spawner, or the received index; unresolved = `Kill()` quietly, no
  exception), `Begin` (sets timeLeft = the lifetime), then `Tick` every AI. `Colliding` -> `Touches`,
  `ModifyHitNPC` -> `HitDirectionOverride`, `CanDamage` false when it deals no damage, `CanCutTiles` false (no broken
  grass or pots), PreDraw -> `Draw`. `RealWorld.SpawnChild` = `Projectile.NewProjectile(new ChildSpawnSource(parent,
  spawner), center, velocity, ModContent.ProjectileType<ChildProjectile>(), damage, knockback, parent.owner, ai0, ai1,
  ai2)`. Its hitbox comes from the radius, never from a texture: works on a dedicated server.
- **Export:** one generated ModProjectile class per Wave block (Q4), `{ProjectileClassName}Wave{n}` (n from 1 in run
  order; the block's label in its comment), its own `.cs` and `.png` next to the projectile's. `ProjectileExportPlan`
  gets `Children` (connected Wave blocks, chained ones included, like `BuildSounds`), and sets
  `WaveBlock.ExportClassName` before code is written (like `TransformBlock.ExportSpriteIndex`). A new
  `CodeGeneration/ChildCodeGenerator` writes the class; `WeaponCompiler.ExportWeapon` saves it (own sprite: copied, or
  re-packed with `SpriteSheetExporter.WriteVerticalStrip` + `Main.projFrames[Type]`; built-in ring:
  `ModAssetExporter.WriteTextureAsPng`). A weapon without a Wave block exports byte-identical (gencheck).

### The Wave Block on it

- `ActionBlocks/Blocks/WaveBlock.cs` (+ `WaveBlock.png`), `IChildSpawner`. `ExecuteBehavior`: owner machine only,
  `World.SpawnChild` with Ai0..2 = start radius, end radius, duration ticks read now (the runner's AutomationClock is
  the parent's age). `CreateChild()` = a `RingWave` holding the non-automatable settings (edge, fade, growth, colour,
  sprite). Sprite choice: Transform's picker code moves into a shared helper (`UI/SpritePicker/SpriteChoice`) both
  blocks call; the sprite is a `CustomParameter<ProjectileSprite>` as in Transform.
- `Behavior/Children/RingWave.cs` (the behaviour) + `Behavior/Children/WaveRing.cs` (the one rule, written for both
  sides like `SplashDamage`): `RadiusAt(age, duration, start, end, growth)` (Steady = linear over `duration - 1` ticks,
  ends exactly on the end radius; Fast then slow = `1 - (1 - t)^2`), `OpacityAt(age, duration, fadeStart)`,
  `Touches`, `HitDirection` (the enemy's side of the centre), and their generated text. Each tick: radius, opacity,
  `Resize` to the outer square (the hitbox covers the ring, so `Projectile.Damage` reaches `Colliding` even if it
  pre-filters by rectangles; UNVERIFIED that it doesn't).
- **Drawing:** built-in ring = a small soft segment texture (`Content/Projectiles/WaveRingSegment.png`) drawn around the
  circle, one per ~8 px of circumference (capped), each as long as its chord and exactly the edge width thick, so the line
  you see is the band that hits at every size (Q5). Own sprite = the current frame scaled so its width is the outer
  diameter, unrotated, frames advanced by the cut's timing (SimulatorProjectile's rule). Colour x opacity, full bright.
  The menu draws only the segments inside the previewer area; an own sprite larger than the box may draw past it
  (scissor clipping is UNVERIFIED).

### Generated code sketch

Spawning statement (every hook; `Projectile.damage` becomes the held-damage expression when Stick to enemy is in the file,
values through `Code(parameter)`, so automated ones are lane calls):
```csharp
// Wave Block "Pulse": a ring from 16 to 160 px over 0.5 s, 50 % of the damage
if (Projectile.owner == Main.myPlayer)
    Projectile.NewProjectile(Projectile.GetSource_FromThis(), Projectile.Center, Vector2.Zero,
        ModContent.ProjectileType<MySwordWave1>(), Math.Max(1, Projectile.damage * 50 / 100), Projectile.knockBack * 1f,
        Projectile.owner, 16f, 160f, 30f);
```
The child (MySwordWave1.cs):
```csharp
// Wave Block "Pulse" of MySword: a ring that grows where it was spawned and fades, hitting each enemy once.
public class MySwordWave1 : ModProjectile
{
    private const float EdgeWidth = 24f;      // px: the band that hits (and the ring's line)
    private const float FadeStart = 0.5f;     // starts fading at 50 % of its life
    private static readonly Color RingColor = Color.White;
    // From the spawning projectile (NewProjectile's ai0..ai2), so every client gets them:
    private float StartRadius => Projectile.ai[0];
    private float EndRadius => Projectile.ai[1];
    private int Duration => Math.Max(1, (int)Projectile.ai[2]);   // ticks
    private int Age => Duration - Projectile.timeLeft;
    private bool started;

    public override void SetDefaults()
    {
        Projectile.width = 2;
        Projectile.height = 2;
        Projectile.aiStyle = -1;
        Projectile.friendly = true;
        Projectile.penetrate = -1;               // never used up
        Projectile.usesLocalNPCImmunity = true;  // each enemy once per wave
        Projectile.localNPCHitCooldown = -1;
        Projectile.tileCollide = false;          // stays where it was spawned
        Projectile.timeLeft = 2;                 // set from Duration on the first tick
    }

    public override void OnSpawn(IEntitySource source)
    {
        if (source is EntitySource_Parent { Entity: Projectile parent })
            Projectile.DamageType = parent.DamageType;
    }

    public override void AI()
    {
        if (!started) { started = true; Projectile.timeLeft = Duration; }
        Projectile.velocity = Vector2.Zero;
        int size = (int)(2f * (RadiusAt(Age) + EdgeWidth / 2f));
        Projectile.Resize(size, size);           // the hitbox covers the ring
    }

    private float RadiusAt(int age) => MathHelper.Lerp(StartRadius, EndRadius, Math.Min(1f, age / (float)Math.Max(1, Duration - 1)));
    public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox) => /* WaveRing.Touches, written out */;
    public override void ModifyHitNPC(NPC target, ref NPC.HitModifiers modifiers) =>
        modifiers.HitDirectionOverride = target.Center.X < Projectile.Center.X ? -1 : 1;   // pushed away from the centre
    public override bool? CanCutTiles() => false;
    public override bool PreDraw(ref Color lightColor) { /* segments around the circle (or the scaled frame) */ return false; }
}
```
"Deals damage" off: the statement passes `0, 0f` and the class adds `public override bool? CanDamage() => false;`.
Fast then slow: `RadiusAt` with the ease-out written in. Usings: System, Microsoft.Xna.Framework(.Graphics), Terraria,
Terraria.DataStructures, Terraria.GameContent, Terraria.ModLoader.

### How each side runs it

| | Spawn | The child each tick | Hits |
|---|---|---|---|
| Runner (both hosts) | `WaveBlock.ExecuteBehavior` -> `World.SpawnChild` (owner machine) | | |
| Menu | `PreviewWorld` -> `PreviewChildren.Add` | `PreviewChild`: Begin / Tick / Draw, `ElapsedTicks++`, removed at its lifetime | none (no NPCs) |
| World | `RealWorld` -> `Projectile.NewProjectile(ChildSpawnSource, ...)` | `ChildProjectile`: Projectile.Update's order (AI, move, Damage, timeLeft--) | `Colliding` -> `WaveRing.Touches`, owner only |
| Export | the statement above | `MySwordWave1.AI()` | `Colliding`, the same formula |

## Multiplayer

- **Who spawns:** the owner's machine only; `NewProjectile` sends the new child to everyone (SyncProjectile, message 27).
- **Values:** the three per-spawn values travel in `ai[0..2]` (message 27 carries ai[]): the same layout in the export
  and the interpreter, so both children read them the same way, on every machine, on their first AI tick (never in
  SetDefaults, where a received projectile has no ai[] yet).
- **Which spawner (interpreter only; a generated child knows by its class):** `ChildProjectile.SendExtraAI` writes the
  spawner's index in `ChildSpawners.InRunOrder(graph)` (an int, -1 = unknown). The owner knows the spawner from
  OnSpawn's source, and `NewProjectile` calls OnSpawn BEFORE it sends message 27, so the creation packet already holds
  the index (ExampleMod `ExampleProjectileNetSync`: OnSpawn source -> SendExtraAI). Other machines look it up in their
  graph; same caveat as today: every machine must run the same graph (the project isn't synced yet). An index that
  doesn't resolve kills the child quietly. Later (several definitions, TODOS): the definition id goes with it.
- **Hits:** OnHitNPC / Colliding damage only on the owner (vanilla); the strikes are vanilla's, synced as usual.
- **No state slots:** the Wave has none; the child's age is each machine's own count from when it received it, like
  the main projectile.

## How the later steps plug in

- **2. Ground line:** a `Shape` option (Ring / Ground line; the ring settings get `VisibleWhen` Ring). The block spawns N
  spike children at once, each a `SpikeWave` behaviour with ai = (step, direction, delay): hidden until its delay, then
  finds the floor under its spot (tile scan, UNVERIFIED API; menu: the box's floor) and pops up. "Each enemy once per
  wave" across several projectiles needs a shared hit list on the owner (keyed by a wave id): decide in that step.
- **2b. After-death timeline:** the runner's OnKill (owner) spawns a child whose behaviour hosts a `BehaviorRunner` on
  the graph's after-death timeline (its own lifetime, "what's left behind" = its sprite and gravity). Menu: that child is
  a `SimulatorProjectile` on the other timeline (already a runner host); world: `ChildProjectile` with a graph
  behaviour over a `RealProjectileFacade` (it already takes a definition); export: a second class
  `{Projectile}AfterDeath` with its own generated AI, spawned from the generated OnKill. Spawner = the graph's
  after-death owner instead of a block.
- **3. Spawn projectile:** an `IChildSpawner` block whose child is a whole `ProjectileDefinition`: the InterpreterProjectile
  body (facade + runner + hooks) moves into a reusable host both types use; the id of the definition is its ai value;
  export = that definition's own generated class, `ModContent.ProjectileType<Name>()` in the statement (TODOS "several
  items and projectiles"). "Customize..." on a Wave = copy its settings into such a definition.

## tModLoader APIs it relies on

VERIFIED (source read in `ModSources/TmodRepo/tModLoader`, or already used in this repo):
- `Projectile.NewProjectile(IEntitySource, Vector2 position, Vector2 velocity, int Type, int Damage, float KnockBack, int
  Owner = -1, float ai0 = 0, float ai1 = 0, float ai2 = 0)`: Projectile.cs.patch:672. Children spawned on the owner in
  OnKill: ExampleMod ExampleExplosive.cs:136-141, ExampleCloneProjectile.cs:44.
- NewProjectile's end: `ApplyStatsFromSource` -> `ProjectileLoader.OnSpawn` -> `NetMessage.SendData(27)` on the owner
  (Projectile.cs.patch, NewProjectile's last hunk); OnSpawn source + SendExtraAI: ExampleMod
  Common/GlobalProjectiles/ExampleProjectileNetSync.cs.
- `Entity.GetSource_FromThis()` = `new EntitySource_Parent(this, context)` (Entity.TML.Sources.cs:11);
  `EntitySource_Parent` is a public, unsealed class with `(Entity, string context = null)` (EntitySource_Parent.cs.patch);
  `source is EntitySource_Parent { Entity: ... }` (ExampleProjectileNetSync, ExampleSourceDependentTweaks).
- `ApplyStatsFromSource` with a parent projectile adds its CritChance / ArmorPenetration to the child
  (Projectile.TML.cs:146-160). `Projectile.DamageType` get/set (Projectile.TML.cs:64).
- `ModProjectile.Colliding(Rectangle, Rectangle)` -> `bool?` (ModProjectile.cs:316), asked through
  `ProjectileLoader.Colliding` before vanilla's `Intersects` (Projectile.cs.patch:1253); ExampleSwingingEnergySword:118.
- `ModProjectile.CanDamage()` (ModProjectile.cs:224), `CanCutTiles()` (186), `ModifyHitNPC(NPC, ref NPC.HitModifiers)`
  (259) + `HitModifiers.HitDirectionOverride` (NPC.TML.Hit.cs:177; ExampleAdvancedFlailProjectile:423).
- `usesLocalNPCImmunity` + `localNPCHitCooldown = -1` = each NPC once (Projectile.cs.patch:364; InterpreterProjectile).
- `Projectile.Resize`, `OnSpawn`, `SendExtraAI` / `ReceiveExtraAI`, `PreDraw`, `Main.EntitySpriteDraw` (float scale),
  `ModContent.ProjectileType<T>()`, `Main.projFrames[Type]`, `ModContent.Request<Texture2D>` (repo:
  in-world-interpreter.md, state-slots.md, generated code); `TextureAssets.Projectile[Type].Value` (ExampleBullet:65);
  `Color * float` (ExampleSwingingEnergySword:214); `ModAssetExporter.WriteTextureAsPng` (mod-asset-export.md, DRAFT).

Resolved while building (2026-11-14; scratchpad tools: reflection `refl`, Cecil `ildump` on tModLoader.dll):
- `Main.EntitySpriteDraw(Texture2D, Vector2, Rectangle?, Color, float, Vector2 origin, Vector2 scale, SpriteEffects,
  float)` EXISTS (reflection): the segments use it, no fallback needed.
- `Projectile.Damage` (IL): no rectangle test before `Colliding(Damage_GetHitbox(), npc.getRect())`: VERIFIED, so the
  child's hitbox is NOT resized (it stays 2 x 2 at the centre; the plan's Resize was dropped).
- `NewProjectile` (IL): first free slot from 0, `SetDefaults` -> ai[] -> ... -> `ProjectileLoader.OnSpawn` ->
  `SendData(27)`: VERIFIED (ai[] is read on the first AI tick; the spawner OnSpawn stores is in the creation packet).
- Slot order: `Main.projectile` is updated in index order (IL): a child in a higher slot than its parent runs the same
  tick, a lower one the next. The menu uses "next tick": in a world a wave may start one tick earlier. Accepted.
- Clipping an own-sprite ring to the menu box: done without a scissor (the frame's source rectangle is cropped to the
  box, the ui-texture-fit-overlay pattern's idea); the built-in ring's segments outside the box are skipped.

- `Asset<T>.Value` (ReLogic IL) returns the default (null) until the asset is loaded: the ring segment is requested with
  `AssetRequestMode.ImmediateLoad` (`ModContent.Request(string, AssetRequestMode)`, reflection; ExampleMod CornerElement)
  in `Utilities/ChildTextures`, from drawing code only.

Still UNVERIFIED:
- Ground line's floor scan (step 2, not now).

## New and updated patterns (with the build)

- New DRAFT `child-projectiles.md`: a block spawning a projectile (owner only, `IBehaviorWorld.SpawnChild`), the
  `ChildProjectile` host, identity and values (ai[] + OnSpawn source + SendExtraAI), the previewer's children list, the
  generated second class. New DRAFT `custom-collision.md`: `Colliding` with a shape (the swept ring band), hit direction
  override, once per NPC, `CanDamage` / `CanCutTiles`. Two SKILL.md index rows.
- Updated: behavior-world.md (SpawnChild), projectile-facade.md (Knockback), code-generation.md (extra generated
  classes, ExportPlan children), in-world-interpreter.md (second interpreter type, multiplayer), previewer-simulation.md
  (children), action-blocks.md (spawner blocks, shared sprite choice); CLAUDE.md architecture lines.

## Room check (config menu, as built)

The block config menu is the same 480 px popup in both hosts (menu: full screen; arena: inside the left half, 960 px at
1920x1080; it fits while the left half is at least 480 + 2 x 10 px margin = a 1000 px wide screen at the arena's 100 %
UI scale). Options column: 480 minus the panel's padding (12 each side) = 456 px, 435 px with the scrollbar (15 + 6).
- **Widths** (estimated: fonts can't load headless, so `TextShortener.Width` wasn't run; ~8.75 px per character at scale
  1, from ui-text-fit.md's "~7 px at 0.8"): the sliders keep their 200 px default width (as every block's), leaving
  200 - widest value (~27 px for "600", ~36 for "0.05") - 8 = 156..165 px for the label at scale 1, and LinearSlider
  shrinks it down to 0.7 before cutting. Longest: "Start radius (px)" 17 chars ~149 px (fits at 1.0); "End radius (px)" /
  "Edge width (px)" ~131; "Fades from (%)" ~123 (renamed from "Starts fading at (%)", which would have been shrunk).
  Growth toggle "Fast then slow" ~98 px at 0.8 (OptionToggle widens its options). Colour dropdown 110 px for "Orange" /
  "Purple" (~42 px at 0.8). Buttons 160 px each (`LabeledButton.WidthFor` ~135 / ~142 px for "Choose sprite..." /
  "Use built-in ring" at 0.85): a 330 px row < 435. The sprite note (~55 chars at 0.85, ~410 px) is a WrappedText: one
  or two lines.
- **Heights** (the controls' constants, summed like StackPanel.ContentHeight): 7 sliders x 42 + toggle 30 + note ~20 (40
  if wrapped) + buttons 32 + dropdown 28 + checkbox 24 = 428; 10 spacers x 6 = 60; 21 child gaps x 5 = 105: about 593 px
  with every control shown (477 with "Deals damage" off). The Options section is the menu's filling child with
  `EnableScrolling` and the menu is 540..760 px tall, so the options scroll at every height (like Particles').
- **To look at in-game:** no slider label shrunk to unreadable or cut with "..."; the note wraps cleanly.

## Decisions (the user, 2026-11-14: the recommendation on all five)

1. **Automation:** radii, duration, damage % and knockback % are automatable (read when the wave spawns); edge width and
   fade start are not, since the export passes only three per-spawn values (ai[0..2]) and those two would need a custom
   entity source in the user's code. **Decided: as listed.**
2. **Crit:** a wave is a real projectile hit, so it can crit like the projectile (tModLoader passes the parent's crit
   chance to its children); the splash never crits. **Decided: it can crit.**
3. **On hit NPC:** the wave is centred on the projectile (one rule for every event), not on the enemy hit.
   **Decided: the projectile.**
4. **Export:** one generated class per Wave block (`MySwordWave1`, its own constants and texture), not one shared class
   switching on ai[]. **Decided: one per block.**
5. **Built-in ring look:** drawn as segments so its line is exactly the edge width at every size, rather than one ring
   image that gets thicker as it grows (and stops matching the band). **Decided: segments.**

## As built (differences from the design above, 2026-11-14)

- No hitbox resize: `Projectile.Damage` asks Colliding for every NPC without a rectangle test (IL), so the child keeps a
  2 x 2 hitbox at its centre (the sketch's `Projectile.Resize` line is not generated).
- The Sprite toggle became buttons: "Choose sprite..." and "Use built-in ring" (no sprite chosen = the built-in ring), so
  a toggle and the chosen sprite can never disagree. The config section is built by hand (`ParameterControls.Create` per
  visible setting + the sprite rows, rebuilt when "Deals damage" changes), since ParameterEditor owns its whole panel.
- "Starts fading at (%)" is "Fades from (%)" (fits the 200 px slider without shrinking).
- The duration's ticks are `TickRule.WaitTicks` (rounded, at least 1), generated `Math.Max(1, (int)MathF.Round(s * 60))`.
- Opacity counts age / duration (the last drawn tick is still faintly visible); the radius counts age / (duration - 1),
  so it ends exactly on the end radius.
- Checks (scratchpad `wavecheck`, `gencheck`): 4 scenarios (default; a closing fast-then-slow ring without fade or damage
  + a 3-tick ring on death; automated radii / duration / damage % with Stick to enemy; an own 4-frame sprite on impact)
  compile with Roslyn against tModLoader.dll; each compiled child matches the PreviewChild on every tick (lifetime,
  radius, opacity, animation frame, Colliding for 549 hitboxes): 0 mismatches; the runner's automated spawn values match
  the lanes at the projectile's age; the hit rule's meaning (inside the start radius, 300 px per tick, a closing ring,
  beyond the end radius) passes; a weapon without a Wave Block exports byte-identical (gencheck, 1730 lines).

## Deferred / uncertain

- Big rings (600 px) in the small menu box; many repeating waves (each is a projectile; vanilla's limit is 1000).
- The Shape option is not shown until Ground line exists (its key defaults to Ring, so saves stay compatible).
- Save/load later: by key like every block; the sprite like Transform's.

## Build order / what's left

- [x] 1. This plan.
- [x] 2. Model: `Behavior/Children/` (IChildSpawner, ChildSpawn, ChildBehavior, IChildBody, IChildCanvas,
  ChildSpawners, WaveRing, RingWave); `IBehaviorWorld.SpawnChild`; `IBehaviorProjectile.Knockback` (both facades).
- [x] 3. WaveBlock (parameters and hints, events, icon), the shared sprite choice extracted from TransformBlock, the
  built-in segment texture; room numbers measured.
- [x] 4. Menu host: PreviewChildren / PreviewChild, PreviewWorld.SpawnChild, PlayerPreviewer step + draw, band with
  "Show damage area".
- [x] 5. World host: ChildProjectile, RealChildBody, ChildSpawnSource, RealWorld.SpawnChild; check the UNVERIFIED draw
  overload by reflection.
- [x] 6. Export: ProjectileExportPlan.Children, ChildCodeGenerator, the spawn statement, WeaponCompiler saving the child
  .cs + .png; gencheck byte-identical without waves; Roslyn compile of a weapon with two waves (one automated, one own
  animated sprite, one with damage off).
- [x] 7. Headless checks: menu child vs ChildProjectile vs compiled child, radius / opacity / lifetime per tick; Touches
  cases (fast ring, enemy inside the start radius, shrinking ring).
- [x] 8. Docs: the two DRAFT patterns + SKILL.md rows, the pattern updates above, CLAUDE.md, TODOS.md, this status.
- [ ] 9. The user's in-game test (arena): each dummy hit once per wave, knockback outwards, repeat pulses, damage off,
  own animated sprite, the export compiling in a real mod.
