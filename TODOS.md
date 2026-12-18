# Release checklist (tidied 2026-11-14)

The one list of what is left before the first release, in order. Details live in the sections below; each line says
where. Post-launch items are marked POST-LAUNCH where they appear and are not listed here.

1. **Features, in this order** (each ends with an in-game test)
   1. ~~Child projectile mechanism + **Wave Block** (Ring)~~: DONE 2026-11-14, tested in-game by the user (`Plans/EffectBlocks.md`); also every export now goes into a folder named after the weapon (tested: works)
   2. **Project save / load** (moved up by the user, 2026-11-14: the most important): a JSON save file per weapon + a
      small import menu to reopen it (QA findings; it also gives the stable node ids and the one serializer the
      multiplayer and tabs plans need, "Future plan"). BUILT 2026-11-14 (`Plans/ProjectSaveLoad.md`, pattern
      `project-save-load.md`), headless checks pass, NOT tested in-game: the checklist is in the plan's step 9
   3. Wave Ground line, then the **After-death timeline**, then the **Spawn projectile** block ("Area and visuals" 2, 2b, 3)
   4. **Switch lanes** for on/off parameters ("Generic")
   5. **Screen Filter block**, vanilla filters only ("Area and visuals")
   6. **Physics rework**: Gravity Block, free spin, Stability / Launch Spin hints; Recall under rigid body; rotating
      hitboxes ("Physics and motion", "New findings")
   7. Transform into a vanilla or previously made projectile ("New findings")
   8. Imports from other mods (e.g. spawn a Calamity projectile) (QA findings; needs the Spawn projectile block)
   9. Project tabs: several isolated projects at once (QA findings; after save / load)
   10. **Animation editor** (added 2026-11-18 by the user: IN the first release, the one exception to the feature
       freeze; place in this order still to decide): a sprite-sheet animation editor that works on its own, also for
       modders who write their own code ("Next features", Animation editor)
2. **Test in-game**: the "built, not tested in-game" backlog
   - Blocks: Gravity, Orbit, Homing, Magnet, Debuff, Lifesteal, Push, Stick, Stick to enemy, Spin (Plans/NewBlocks.md
     steps 1, 2, 4-9)
   - Fixes: projectile class names from file names, OnHitNPC `netUpdate`, TimelineFit (fresh block + shorter lifetime),
     Transform's "Facing and hitbox...", the output-folder button, block config menu wrapped descriptions ("Bugs", QA findings)
   - Multiplayer: never tested anywhere (in-world spike checklist; arena subservers, Synced slots)
3. **Bugs** ("Bugs"): UI not responding until refocused (school computers); button hitboxes offset from their drawing;
   Transform back to the original sprite loses its facing / centre of mass; CS0169 / CS0649 warnings in exports without
   a Transform Block; small cleanups (misplaced doc comment, unused usings, `ResetValues` never called)
4. **Code quality**: stricter code rules and error handling everywhere; every magic number into central constants;
   comments; improve the generated code's readability ("Code generation")
5. **Final pass** (the last step): the UI / sprites / icons pass (designs in `Plans/`); a short tutorial per control
   panel; the workshop arena's music (file in `Plans/`); the arena map redesign ("Next features")
6. **Packaging**: add `Plans\*` and `*.TEdit` to `buildIgnore` in build.txt (today only `lib\*`, so `Plans/` is packed
   into the .tmod)
7. **Decide** (open release questions, "Release decisions"): ship the graph view as work in progress? Multiplayer
   editing at launch? Ranged / Magic / Summon classes ("Coming soon" cards today)? The mod status / upcoming features
   button? Translations (only en-US today)?

# Next features

- **Animation editor** (the user, 2026-11-18: in the first release). Why: showing the mod on the Terraria Discord,
  beginners liked it but advanced modders said they'd rather write code with ExampleMod (and use hot reload); the one
  tool they said they would use themselves is an out-of-the-box animation editor. It should win that side over from
  launch, so it has to be useful WITHOUT the weapon workflow: give it a sprite sheet, set up the frames and their
  timing, watch it play, and take the result into a hand-written mod. Builds on what exists: the sprite cutter
  (`SpriteSheetCut`), animated sheets on the projectile and the Transform / Wave sprites, `SpriteSheetExporter`, frame
  drawing in the generated `PreDraw`. To design before building (a plan in `Plans/`, new area: `tmod-expert`):
  - Where it opens: its own card in the creation menu, a tab in the workshop, or both? Main menu and arena?
  - What it makes: per-frame durations, loops / ping-pong, several animations per sheet (idle / attack...)?
  - What it gives a coder: generated C# (FindFrame-style frame code), a copy-to-clipboard snippet, exported data?
  - How the workshop's own projectile uses the same animation (one rule for preview, world and export, as usual)
  - Its pattern(s), and where it sits in the F4 folder layout (Docs/Architecture/Review.md)
- Ranged and Magic classes: since the selection cards (2026-11-12, `Plans/SelectionCards.md` decision 2) they are upcoming cards (black, "Coming soon", not clickable; Summon too) although their folders exist and since item stats step 3 (2026-11-11) the class sets the damage type (`WeaponState.Class` from `WorkshopValues.SelectedWeaponClass`: `Item.DamageType` in world and in the generated item). To turn one on: drop its `upcoming` in `CreationCatalog` and give it `weaponClass`. Still the same otherwise: ammo, mana cost, use style (always Swing) and the class's own stats are not built yet
- Multi-layer sprite rendering
- Translation engine (only en-US localization exists, UI text isn't localized)
- Redesign the arena map (`Content/World/WorkshopArena.wld`, TEdit, save as 1.4.4.9; spawn = stage spot). The camera now holds the floor at 2/3 of the view (`ArenaLayout.StageFloorScreenFraction`). Previewer (right half) is at most 60 tiles wide (1080p and up; 40 at 720p; the zoom setting is ignored in the arena since 2026-11-12): essentials within stage ±20 tiles and ~20 tiles above the floor, nice-to-have out to ±30 and ~45 above; 90 tiles left of the stage sit behind the UI (keep plain). Room needed around the spawn for the camera clamp: >= 131 left, 72 right, 86 above, 64 below (numbers in pattern `stage-lock-camera.md`). Also add `*.TEdit` to `buildIgnore`

# Bugs

- Custom UI doesn't respond until the game is unfocused and refocused (happens on school computers)
- Some button hitboxes are shifted from where the button is drawn
- ~~Generated class names lose their inner capitals~~: fixed in item stats step 3 (2026-11-11, tested in-game: works): `CodeGeneration.GeneratedIdentifiers.ToClassName` keeps inner capitals ("MyWeapon" -> `MyWeapon`, "sword of doom" -> `SwordOfDoom`), drops accents and apostrophes inside words, prefixes a leading digit, ASCII only
- ~~The generated projectile's class name is the sprite's file name as is (`WorkshopValues.RuntimeProjectileName`): a file name with spaces or a leading digit gives code that doesn't compile. Fix: `GeneratedIdentifiers.ToClassName` for it too, AND copy the texture under that name (the default ModProjectile.Texture is namespace path + class name)~~: fixed 2026-11-12, not tested in-game: `WeaponCompiler.ProjectileClassName()` (ToClassName of the file name; + "Projectile" when it equals the item's class name), used for the class, its .cs, the main .png and the Transform/Sound files' prefix
- ~~Multiplayer: actions run from `OnHitNPC` (owner only, e.g. Speed) don't set `Projectile.netUpdate`, so other clients only see the change at the next sync~~: fixed 2026-11-13, not tested in-game (Plans/NewBlocks.md step 5): when an action reached from On hit NPC changes the motion (`MotionPipeline.ChangesMotionOn`), the generated OnHitNPC ends with `Projectile.netUpdate = true;` and `InterpreterProjectile.OnHitNPC` sets it too
- Generated projectiles without a Transform Block get compiler warnings CS0169 (`SpriteTextures` never used) and CS0649 (`_spriteIndex` never assigned): harmless, but they show in the user's build
- ~~Generated `OnKill` reads the age as `(LifeTime - Projectile.timeLeft)`, but `Projectile.Kill` sets `timeLeft = 0` before calling OnKill, so a Death-event Branch on "elapsed at least" always sees the full lifetime (previewer and in-world interpreter use the real age). Fix: use OnKill's `timeLeft` parameter there (`GeneratedCodeConstants.ElapsedTicksInAnyHook` is wrong only in OnKill)~~: fixed in item stats step 3 (2026-11-11, tested in-game: works): conditions read the age through `BehaviorCondition.ElapsedTicksExpression`, which BehaviorCodeGenerator sets to `GeneratedCodeConstants.ElapsedTicksInOnKill` (`(LifeTime - timeLeft)`, OnKill's parameter) in OnKill, the same age the interpreter uses (RealProjectileFacade.MarkKilled)
- ~~Stick to enemy breaks the splash (the user, 2026-11-14): a Splash Burst while the projectile is stuck in an enemy does 1 damage. Cause: `StickToEnemyBlock` stops the contact hits by setting the damage to 0 (`StopDealingDamage`: `Projectile.damage = 0`), and Splash Burst uses the projectile's damage as its base, so every splash falls to the minimum `SplashDamage.MinSplashDamage` = 1 (Full style: 0). Fix: stop contact hits without losing the damage value (keep the damage for the splash, or stop the hits another way), menu, arena and export together~~: fixed 2026-11-14, tested in-game 2026-11-14: Stick to enemy saves the damage first (`MotionPipeline.HeldDamageSlot`, Local) and Splash Burst strikes with `MotionPipeline.StrikeDamage` (generated: `(Projectile.damage > 0 ? Projectile.damage : <held>)`, only when the enemy-hold fields exist, so other weapons export unchanged). A damage lane while stuck uses the damage at the moment it stuck
- Small cleanups: a doc comment in `GeneratedCodeConstants.cs` sits above the wrong constant; unused usings in `WeaponCompiler.cs`; `WorkshopValues.ResetValues` is never called (so `SpeedMultiplier` starts at 0 until the motion panel writes it)

- ~~The stage dummy's hitbox is bigger than its sprite (the user, 2026-11-11): the hitbox is the size of a real Target Dummy (`StageDummy.HitboxWidth/Height` = 32 x 48) but the sprite is smaller than usual. Likely cause: `StageDummy.Texture` is the Target Dummy *item* icon (`Item_{ItemID.TargetDummy}`), not the placed dummy's art. Fix: draw the real dummy art, or size the hitbox to the sprite~~: fixed 2026-11-12, tested in-game: works: `StageDummy.PreDraw` draws the placed dummy tile's cells (sizes from its TileObjectData)
- ~~Any block with a range is applies the effect indefinietly instead of within the selected time frame~~: fixed (checked by the user, 2026-11-12)
- Sprite block has no options for orientation of the sprite so if i switch back to my original sprite it doesnt have the correct rotoation or center of mass

# UI / UX

- Improve sprites, UI icons and the overall look
- Drag and drop weapon sprites into the workshop, if possible

# Behavior graph

- Repeat / Delay usable from the timeline (the user only uses the timeline, never the graph view): Repeat built 2026-11-13, tested in-game by the user (any timeline block repeats: config menu "Repeats", Plans/TimelineRepeat.md). Delay on the timeline: POST-LAUNCH, only if needed (the user, 2026-11-13: the timeline repeat covers what it was for; Delay stays in the graph view)

- ~~Repeater~~: done as the Repeat flow node (phase 1 step 8): put it in front of any block or chain; runs it now, then every interval, N times or until the projectile dies, without a loop in the graph
- More Branch conditions (e.g. "hit an enemy", "touching a tile", distance to owner) on top of first N times, age and speed. Since phase 1 step 8 each one is a single `BehaviorCondition` class (pattern `conditions.md`); "hit an enemy" / "touching a tile" need a new facade member first
- Conditions for other nodes ("Repeat until", "Sticky until", "Homing only within range"): give the node an `ActiveCondition` like Branch

# New action blocks

Movement (since phase 1 step 9 each movement block declares its stage in the per-tick motion pipeline, pattern `motion-pipeline.md`)
- Homing toward the nearest enemy: built 2026-11-13, not tested in-game (`HomingBlock`, timed Steering, nearest enemy only, "Flies on its own" = `ReplacesDefaultForces`; targets from `Behavior.Targets.TargetSelector`; the stage dummies are chaseable now: no longer `immortal`, they refill their life)
- Home toward the cursor: now the Follow Cursor Block (2026-11-13, tested in-game by the user 2026-11-14; Plans/NewBlocks.md step 10): Magic Missile's feel, Follow / Circle around, only while holding the button; the Homing Block lost its Cursor target (a fixed turn rate orbited the cursor)
- Orbit a point or the owner: built 2026-11-12, not tested in-game (`OrbitBlock`, timed Override: Owner / Where it started / Cursor (2026-11-13))
- Magnet: pull every projectile onto a target: built 2026-11-13, not tested in-game (`MagnetBlock`, timed Steering, Owner / Nearest enemy / Cursor, Repel; several pulls and gravity add up)
- Gravity on/off switch at a point in the timeline: built 2026-11-12, NEEDS REWORK with the physics rework below, not tested in-game (`GravityBlock`: Off / On / Toggle, Timeline + On impact; placeholder icon)

On hit / combat
- Sticky: the projectile sticks instead of dying on collision: tiles built 2026-11-13, not tested in-game (`StickBlock`, Collision group: for N seconds then falls / disappears, or until its lifetime ends; the motion pipeline's hold); "Sticky until" a condition still waits for conditions on other nodes; sticking in an enemy built 2026-11-13, not tested in-game (`StickToEnemyBlock`, On hit NPC: rides along, then disappears)
- Apply buff or debuff (type, duration): built 2026-11-13, not tested in-game (`DebuffBlock`, Combat group: 12 vanilla debuffs on the enemy hit or every enemy nearby; buffs on the owner not offered, Plans/NewBlocks.md Q15)
- Heal the owner or the target: the owner built 2026-11-13, not tested in-game (`LifestealBlock`: a fixed amount, or a share of the damage dealt); the target left out (Plans/NewBlocks.md Q8)
- Knockback override: covered by the Push Block (built 2026-11-13, not tested in-game; Plans/NewBlocks.md Q7): a push on hit with a direction and speed; the weapon's knockback stays a stat
- Pull enemies in or push them away: built 2026-11-13, not tested in-game (`PushBlock`, Combat group; test with "Dummies can be pushed" in the arena; singleplayer / host only)

Area and visuals
- Black hole weapon (the user, 2026-11-13; Plans/BlackHole.md): 1. splash area stat: built 2026-11-13, tested in-game (Stats > Projectile > Splash radius + Splash damage Full / Part of the hit / Falls off; "Show damage area" toggle); 2. Splash Burst (+ a timeline repeat = damage pulses; the Damage Pulse Block was removed for it): built 2026-11-13, tested in-game; 3. automation tracks to grow values: done and tested 2026-11-14 (Plans/AutomationTracks.md). All three DONE
- Child projectiles + Wave block (the user, 2026-11-14, brainstorm; designed in `Plans/EffectBlocks.md`, approved 2026-11-14; item 1 (the mechanism + Wave Block, shape Ring) built 2026-11-14, NOT tested in-game: checklist in the plan): effects that make projectiles feel alive and can hurt enemies instead of the splash zone. Always a projectile, never a do-nothing sprite (only projectiles deal damage in Terraria; a "Deals damage" switch off = pure visual). Particles and Screen shake stay as they are (client-only visuals). Order:
  1. The child projectile mechanism (a block spawns another projectile: previewer host, one shared interpreter type that reads its spawning block's settings, a second generated class per weapon, multiplayer), with the **Wave block** (Effects group, all events) as its first use: shape **Ring** = grows from a start to an end radius over its duration and fades, for the black hole's pulse; sprite = a built-in ring or the user's own (Transform block's picker + cutter, animated sheets); damage none / % of the projectile's damage + knockback, each enemy hit once when the ring's edge band reaches it (`Colliding`), unlike Splash Burst's all-at-once. Decided (the user, 2026-11-14): it stays centred where it spawned (one origin point, no "follows" option); it behaves like a piercing projectile: each enemy is hit ONCE per wave, continuous hits are the Splash Burst block's job; the name is **Wave Block**
     - POST-LAUNCH (the user, 2026-11-14): automate the Wave's Edge width and Fades from too. Today only the radii, duration, damage % and knockback % are automatable, because the generated child gets its per-spawn values through `ai[0..2]` (plus the damage / knockback arguments). Way to do it: the generated child's `OnSpawn` finds its parent through `EntitySource_Parent`, works out the extra values from the parent's age, and sends them with `SendExtraAI` (OnSpawn runs before the creation packet, verified in Plans/EffectBlocks.md); the interpreter side already sends extra data this way
  2. Wave block shape **Ground line**: a row of sprites marching along the floor, one or both ways, each popping up a bit later and further (like Deerclops' ice spikes, which vanilla builds from separate spike projectiles)
  2b. **After-death timeline** (the user, 2026-11-14, design agreed): a final effect with time-based actions whatever the death's cause (e.g. bounce 3 times then die: you can't know when on the flight timeline). Terraria can't cancel a kill (`Projectile.Kill` always deactivates, pattern `in-world-interpreter.md`), so the dying projectile's OnKill spawns a child projectile (step 1's mechanism) that runs it; the On death strip stays as it is. Behaviour panel: a **Flight | After death** switch on the timeline view (not stacked lanes); its own length (e.g. 0.1 to 10 s); it behaves like any other timeline (same blocks where they make sense, repeats, automation lanes). What's left behind: "Nothing visible" / "The projectile stays where it died" / "Keeps falling". No contact damage, only through blocks (Splash Burst, Wave...). Fading is left to future Fade in / Fade out blocks placed before the death
  3. **Spawn projectile** block on the same mechanism: children the user designs fully (own sprite, stats, timeline), e.g. split arrows, fragments. Later: a "Customize..." button turning a Wave into a full child
- Area: configure a sprite and an effect over an area
- Particle spawner: built 2026-11-12, tested in-game 2026-11-13 (`ParticlesBlock`, Effects group: vanilla dust from a curated list; continuous = a Repeat node in front of it; the menu draws an approximation)
- Screen shake within a radius of the player: built 2026-11-12, tested in-game 2026-11-13 (`ScreenShakeBlock`; in the arena through StageCamera's own camera-modifier stack)
- **Screen Filter block** (the user, 2026-11-14; after the Wave block, not designed yet): a timed Effects block that tints / distorts the screen for its window, e.g. together with Screen shake. Option 1 = vanilla's registered scene filters only (`Filters.Scene`: dropdown of the usable ones, colour, strength, fade in / out); client-only like Screen shake, through `IBehaviorWorld`; the menu previewer fakes it over its box (colour overlay, like `PreviewEffects`). All UNVERIFIED: which filters vanilla registers and their names, how a mod activates / deactivates them, whether Retro / Trippy lighting disables them (no pattern yet, check vanilla / ExampleMod first). POST-LAUNCH: our own compiled shaders (RGB split "3D" look during a shake, vignette, wobble, scanlines), which need a shader-compile step and exporting the effect file with the weapon

Generic
- Effect: change an entity property from a list of options
- ~~Tween: change any slider value over time (automate sliders)~~: DONE as the automation tracks, tested in-game 2026-11-14 (e8c1e8a)
  - Automation tracks prototype built 2026-11-14 (Plans/AutomationTracks.md); retested on WIP a125391 (2026-11-14), fixes for
    items 2-6 and 9/11 built (bigger scrolling config menu, wider needles, damage lane while stuck, splash percent shown in
    its own Stats group, controls hidden by an automated value now shown, bundle colour strip + colour choice): retested 2026-11-14, all good
  - **Switch lanes** for on/off parameters (the user, 2026-11-14, agreed): the same lane and 5 points, but for a bool parameter each point snaps to the top (on) or bottom (off), dragging past the middle flips it, drawn as a square wave (holds until the next point, so every switch is a point you can see and drag); the helper returns the last passed point's value. Later: dropdown / option parameters as step lanes with one level per option

# Physics and motion

- Make the physics much more intuitive
- REWORK physics, starting with the Gravity Block (the user, 2026-11-13): when gravity is switched off mid-flight the
  projectile just translates along its last direction without rotating. That is the current model working as built:
  the rigid body does have an angular velocity (`spin` in `RigidBodyPhysics.Step`: started by Launch Spin, damped by
  Stability, and drag torque turns the sprite into the airflow like a weathervane), and with no gravity the path is
  straight, so drag lines the sprite up with it and nothing turns it after that. Launch Spin + low Stability already
  gives a tumbling projectile (the user: "kind of works better"). The rework is about making this intuitive: a Spin
  block (set / add spin at a point or on impact, e.g. together with Gravity Off), a "free spin" option for axes /
  shurikens (no spin damping, no weathervane), and UI hints on what Stability and Launch Spin do. (2026-11-13: a first
  Spin Block is built, not tested in-game: `SpinBlock` adds spin on the timeline or on hit NPC, rigid body only;
  Plans/NewBlocks.md step 9.) Also ties in with
  Recall under rigid body (bugs below) and rotating hitboxes. Design it before coding (previewer, interpreter and
  generated code together).
- Mirror rigid-body physics with the player's direction, so it behaves the same both ways (hook point: one direction multiplier applied in `MotionPipeline` to what the steering and override stages compute, not in every block)
- Setting to enable, disable or customize collision

# Code generation

- Improve the generated code's readability and efficiency

# Timeline design

- ~~Timer-based code (as seen in game dev class)~~: covered by Delay and Repeat on the Spawn event (phase 1 step 8); say if something else was meant
- Make the block buttons also act as a filter that lifts their lanes to the top of the timeline
- Pin lanes to the top of the timeline (lanes the user edits often)

# Needs detail

- "Use UI checkbox to create new configurations in ..." (the note was cut off: what should the checkboxes configure?)



# In-world spike checklist (prove before building on it)

Where the spike stands (2026-11-08, branch `spike/in-world`):
- Done in code: step 1 (shared `BehaviorRunner`), step 2 (`InterpreterProjectile` fired by `RuntimeItem` in a world, `/zlw item`), step 3a (workshop arena, `/zlw arena` / `/zlw leave`), step 3b first cut (workshop UI in a world, `/zlw ui`)
- Next, in order: 1. step 3c, stage mode: build it in the order written in `Plans/StageMode.md` (decisions there; sketch `Plans/ArenaUIDesign.PNG`)
- Tested in-game 2026-11-08 (singleplayer): steps 2, 3a and 3b all work, including the arena opening the UI on entry and closing it on exit. Multiplayer is still untested everywhere

- Two different `RuntimeItem` weapons held at once show their own sprites (the slot pool above, or custom drawing)
- Changing item stats (e.g. `useTime`) in the middle of a swing: safe, or apply between uses. Spike step 2: applied between uses, in `RuntimeItem.CanUseItem`, which `Player.ItemCheck_Inner` only reaches when `itemAnimation == 0`, before the use starts (useAnimation, UseSound) and before the shot (shoot, shootSpeed): verified in tModLoader's IL, not tested in-game. Changing stats mid-swing itself is still untested
- Per-type data Terraria keeps (`ItemID.Sets`, `ProjectileID.Sets`, `Main.projFrames`) and what it limits
- User sounds (`AudioFileLoader`) playing inside a world
- The workshop UI shown inside a world. Spike step 3b: `WorkshopWorldUISystem` (interface layer before vanilla mouse text, pattern `in-game-ui.md`), `/zlw ui` toggles it, Escape closes it. Not tested in-game: check the previewer player draws in the right place (`Main.PlayerRenderer.DrawPlayer` inside a UI layer), clicks on the UI don't swing the weapon, Escape vs the inventory, movement keys while typing, edits applying on the next shot. Later: the arena opens it by force on entry and closes it on exit
- A `RuntimeItem` saved in an inventory remembers its project and definition
- The same `ExecuteBehavior` behaves the same on a real projectile; impact blocks on real tiles (slopes, half blocks). Spike steps 1 + 2: hook order verified in tModLoader's IL (pattern `in-world-interpreter.md`); headless, without tiles, a real `Projectile` + `InterpreterProjectile` matches the previewer in all 9 harness scenarios (same ticks, deaths, flags; motion to float rounding). Real tiles, slopes and half blocks: still to test in-game: the workshop arena (step 3a) has each of them next to the stage
- A world to test in. Spike step 3a: the workshop arena, a SubworldLibrary subworld (`Content/World/`, pattern `subworld-arena.md`), `/zlw arena` from any world, `/zlw leave` back; generated fresh on every entry by our own pass only (floor, walls, ceiling with sloped corners, platforms, slope hill, half-block steps, pillar, water pool, a stage the player spawns on), fully lit, no enemy spawns, the player saved normally. Verified in SubworldLibrary's IL, not tested in-game (also check client.log for SubworldLibrary `FAILED:` lines on tML 2026.9: it targets 2025.9)
- Spike step 3c: a "real player" stage mode in the arena: design in `Plans/StageMode.md`. Steps 1-2 tested in-game 2026-11-11 (work); steps 3 (HUD button, Escape cancels popups), 4 (own dummy NPC, controls strip at the top of the right half), 5 (auto-swing toggle, aim with the angle slider), 6-7 (the map, its dummy spots, the camera centred on the scene) tested in-game 2026-11-12 (work)
  - The arena UI layout is very messed up at half the screen width (clipped text, cramped panels): redesign it once stage mode works (deferred by the user 2026-11-11). On `feature/ui-redesign`, all tested in-game 2026-11-12 (works): selection cards + sprite menu; the Behaviour panel (`Plans/BehaviourControlPanel.md`: block groups, growing event strips, bigger lanes, needles + counters); the output-folder Back button + ModSources start; the motion panel's "Flight" box and switch labels; no pots in the arena map
- Arena follow-ups:
  - ~~The stage dummy shows up in the Bestiary (tModLoader gives every ModNPC an entry): hide it~~: done 2026-11-12, tested in-game (works): `NPCID.Sets.NPCBestiaryDrawOffset[Type]` with `Hide = true` in `StageDummy.SetStaticDefaults` (read by the Bestiary populator, checked in the IL)
  - The zoom setting in the arena (the user, 2026-11-12): the arena is drawn at the default zoom so everyone sees the same frame, restored on leaving. Done, tested in-game 2026-11-12 (works): `StageCamera.ModifyTransformMatrix` overrides only the drawn zoom; the setting itself (`Main.GameZoomTarget`, saved to the config) is never changed
  - The UI scale setting in the arena (the user, 2026-11-12: a higher scale breaks the arena UI): 100% in the arena, the player's own scale back on leaving. Done, tested in-game 2026-11-12 (works): `UI/ArenaUIScale` (Enter before the UI opens, Leave after it closes, also on world/mod unload). Unlike the zoom it has to change the setting itself (`Main.UIScale`; the fields behind it are private), so it is put back by hand. Longer term the arena UI should work at any scale (part of the arena UI redesign)
  - Target dummies (decided 2026-11-11: our own `StageDummy` NPC, built; kept for the record): vanilla's is a tile entity (`TETrainingDummy`). Placement in a gen pass would be `WorldGen.PlaceObject(x, y, TileID.TargetDummy, ...)` + `TETrainingDummy.Place(x, y)` (both exist; origin/top-left and doing it during gen: UNVERIFIED), but tile entities only update in `WorldGen.UpdateWorld_Inner`, which SubworldLibrary skips with `NormalUpdates = false`: run `TileEntity.UpdateStart/Update/UpdateEnd` from `WorkshopArena.Update`, or set `NormalUpdates = true` (also unfreezes time, liquids, wiring, tile growth), or use our own dummy ModNPC
  - Enter the arena from the main-menu workshop: not directly (SubworldLibrary saves the loaded player and world when switching, and returns to the world it came from): needs a player picked + a host world loaded first, then `Enter` on world entry (UNVERIFIED flow, pattern `subworld-arena.md`)
  - `/zlw arena` inside the arena to rebuild it fresh (SubworldLibrary supports subworld -> subworld; today it just says you're already there)
  - Daytime in the arena: SubworldLibrary's `SpawnPlayer` restores the main world's time after generation (`WorldFile.SetOngoingToTemps`), so the arena's sky follows the main world (the tiles are lit anyway)
  - Multiplayer: each player enters on their own and the arena runs as a separate subserver process: the workshop project must be synced there too (decision 5)

## Future plan

- **Main goal: multiplayer co-creation.** Host a server in the custom test world; in edit mode every player gets
  the workshop UI on their own client, and every change they make updates the server's state of the runtime item,
  which then updates it for everyone else. Friends can design, test and build a mod together in real time.
  What it needs (builds on the in-world spike, ARCHITECTURE_REVIEW.md section 6 Path B):
  - Server-authoritative project state: the server holds the one true project (graph, parameters, sprites, physics);
    clients send edits, the server validates them (`CanConnect`, parameter ranges) and broadcasts them.
  - Edits as operations ("set parameter X on node Y to Z", "add link A -> B"), not whole-state copies. The same
    operations drive undo/redo and the change history, so design undo/redo this way from the start.
  - Stable ids for graph nodes and links (they have none today): an operation names "node 3", never an object
    reference, because references mean nothing on another computer. Save/load needs the same ids.
  - One serializer for save/load and the network: the versioned project JSON (section 7) is also what a player
    joining mid-session receives.
  - `WorkshopValues` statics -> a project document (section 7) that can be replaced from the network.
  - User files (sprites, sounds) exist only on one player's disk: upload them to the server in chunks and send them
    to every client (size limits of ModPacket: UNVERIFIED, research first).
  - Conflicts: two players editing the same node (last write wins first; later maybe a "being edited by X" lock
    shown in the UI), plus presence (who is editing what).
  - The interpreter projectile reads the synced project, so every client simulates the same behaviour; state slots
    already carry Synced values.
  - Export: who receives the generated files (the host, or whoever clicks export).
- **Several items and projectiles at once** (e.g. player A's weapon spawns a projectile player B is making):
  - The project holds a list of definitions with stable ids and names (`ItemDefinition`, `ProjectileDefinition`):
    stats, sprite, behaviour graph. A selector in the workshop UI picks the one you edit (local per player; the
    server only shows who is editing what).
  - A pool of pre-registered item types lends a slot to a definition: one `RuntimeItem(int slot)` class registered
    N times (verified pattern: ExampleMod `ExampleTrap`, an `ILoadable` calling `mod.AddContent(new X(i))`, unique
    `Name`, non-default constructor). Each slot is a real type with its own `TextureAssets.Item[type]`, so two
    weapons can have different sprites. A cap of 16-32 slots; a slot costs little until a sprite is assigned.
  - The definition -> slot binding is runtime-only, but it is saved with the project because players and worlds save
    items by type name. Slot 0 keeps the name `RuntimeItem` (save identity, CLAUDE.md).
  - Each item instance stores its definition id, so a reused slot doesn't turn an old item into someone else's weapon.
  - Projectiles: probably one interpreter type carrying its definition id (passed through `ai[]` at spawn so other
    clients get it); a pool only if per-type data matters (frame count, trail sets). The spike decides.
  - A "Spawn projectile" block picks a definition (`ChoiceParameter`); export turns it into
    `ModContent.ProjectileType<Name>()`.
  - Unused slots probably show as blank items in item browsers (HEROsMod, Journey research): hiding them is UNVERIFIED.

- The main idea is to have a full mod creator where you could theoretically be able to make anythign you need for a mod and to visualize it with accuracy with intuitive UIs and features.
We have a starter for projectiles giving them full customizability and offering the service to directly create a ready to use file in their repo. The mod will therefore have to extend in the future to essentially have the features of a working "game engine" to allow boss animation, cross mod compaitbility (for example to create a boss for a specific mod as an addon), creation of new weapons, classes, maps biomes and dungeons (using tedit or something).
The idea will also to have some sort of AI in the mod to allow users to input what they want and the AI tweaks all the settings for a given item/entity to give them an aproximation, but allow the user to use that as a starter to then tweak it further manually.



Results of manual QA tests done concerning the main functionality of the app while token usage resets (these will have to be fixed before release to ensure a quality product):

 - Findings (might already be on this todo list somewhere please verify)
  - DONE 2026-11-12 (stage mode step 3, tested in-game: the HUD "Enter workshop" button; Escape cancels popups only): Add a menu visible at all times in the players HUD to replace commands (leave and enter workshop) -> if player is in overworld button will display a enter workshop. There should be no commands to open the UI sonce while in the workshop it will always be open (already decided in this spike). Make the escape key only close ui elements in the previewer and not close the entire UI itself/leave the arena
  - Timelines have very wide (must be thinner) segments and the time string is very small (make it a bit larger for players to see it better). DONE 2026-11-12 with the Behaviour panel redesign (2 px / 1 px ticks, labels and counters scaled up with `BehaviourPanelLayout.LaneScale`), tested in-game: works
  - Allow imports from other existing mods (like a projectile that spawns a calamity projectile)
  - Make a separate JSON save file with all the configs to allow the weapon to be reloaded in the mod editor if the user wants to change it in the future
  - With the previous comes A little import menu to load a current weapon
  - If we are continuing the multiplayer, there should be a list of "tabs" that contain their own isolated projects (not even multiplayer but would allow either a singleplayer to work on multiple items at once or many players to work on many items at once)
  - Run a pass to improve the UI (last step before release) all the sprites and design plans will be added to the /Plans folder at the root of the project
  - DONE 2026-11-11 (item stats step 2, tested in-game): Remove the full previewer control pnale(useless now with the new design): the None and Temp tabs are gone, the Stats tab took their place and Export is a permanent button in the selector
  - DONE 2026-11-11 (item stats steps 1-3, all tested in-game): Stats tab with Combat / Use / Item / Shop / Projectile groups (GroupBox), typed damage and coin price, rarity dropdown, name, class, pierce. Original note: Still missing controls for anything that isnt motion related (ex. damage textbox, cost textbox, rarity (dropmenu) etc.) All should maybe be in a new menu (replace full previewer menu maybe) 
    where all the checkboxes should be organized in groups for good UX. (maybe create a table organizational component that has a header in a colored background and a stackpanel/row or just use the existing components)
  - Already in the todos but add more action blocks (the step before the final UI revamp pass before release). 
  - DONE 2026-11-11 (tested in-game: works): Improve collision/projectile hitbox because right now for the test sprite the hitbox is so big it triggers a collision with the floor when i shoot it in a straight line in front of the player. Maybe add a resizable square for the hitbox in the physics panel -> motion panel, Hitbox mode of the sprite view: a resizable W x H box centred on the centre of mass (drag to move, edge handles to resize, Auto / Full frame buttons), used by the previewer, the arena interpreter and the generated code (pattern `projectile-hitbox.md`). Debug view added 2026-11-11 (tested: works): "Show hitboxes" in the previewer controls outlines the box on projectiles in flight, menu previewer and arena.
  - Add a small tutorial for each control panel (wanted to do animation/video examples bu tnot sure how doable that is)
  - Add a song that plays when int the workshop subworld (music will be provided in the /Plans folder)
  - DONE 2026-11-12 as the Particles Block (vanilla dust, tested in-game 2026-11-13; imported particles not offered): Add particles support (unsure if imprted particles or if we provide a template)
  - The transform block currently uses a circular slider for something points?. The text is being clipped and its not clear what it does. DONE 2026-11-12, not tested in-game: the dial is gone; "Facing and hitbox..." opens the motion panel's sprite editor (`SpriteBodyEditor` in a `SpriteBodyPopup`) on the Transform sprite: facing, center of mass and hitbox
  - A lot of text is being clipped, for example in the action block creation panel when you select the OnHitNPC option the description is being clipped. DONE 2026-11-12 for the block config menu, not tested in-game: its description lines wrap (`ActionBlockConfigMenu.WrappedText`, IsWrapped + full width); say if other places still clip
  - Add a way to reopen the file explorer after selection in case the user accidently chooses the wrong location. Next to whatever button maybe display the mods name and its full path. DONE 2026-11-12, not tested in-game: `ControlPanels/OutputFolderButton` just left of Export shows "MyMod/Content/Items" (orange folder name outside ModSources), the full path on hover; clicking opens the file explorer as a popup in the current folder ("<" or Escape keeps the old one)
  - The icon of the current block of a timeline is clipping out of the box. DONE 2026-11-12 with the Behaviour panel redesign (the lane's "active: N" box, the icon in a padded cell), tested in-game: works
  - DONE 2026-11-12, tested in-game: works (`Plans/SpriteSelectionMenu.md`): the sprite list is 80 px rows (`SpritePicker/SpriteFileRow`), the name at the config menus' text size in its own column, the sheet drawn 1:1 from the top-left and cropped to the row by the draw call's source rectangle (x2 for small sheets), "W x H px" under the name, Refresh button, empty-folder and unreadable-file states, textures shared through `PreviewTextureCache` (no more leak per card). Original note: large sprites are overflowing in the sprite selection menu. Cut them instead if they are bigger than their container.The names of the files are very tiny too. Their design will be in /Plans
  - FIXED 2026-11-11 (item stats step 3, tested in-game 2026-11-11: works): both generated files use the output folder's path inside ModSources as the namespace (`GeneratedIdentifiers.NamespaceForFolder`, e.g. `MyMod.Content.Items`), a warning in the log for a folder outside ModSources or with a name that isn't an identifier. Original note: Namespace in the generated porjectile file is "ArsTest" which is a test mod i was using. Make it match the selected mod which is good for the Test.cs sword.
  
 
 
Release decisions (what im not sure should be in the first release or as an update)
  - Maybe add the editing graph as a work in progress item and leave it to be updated in future versions.
  - DONE 2026-11-14 (automation tracks, in the release): FL studio like automation track/LFO like tool to automate parameter changes in the timeline view (ex fluctuating gravity force, any values that are input not in the timeline such as damage (increasing damage over time) or speed.
  - (moot: the automation tracks were built) An alternative to the automation track would be a new special type of action block that you can bind to any paramter on creation and define with slider how they change over time
  - Multiplayer editing (project is being built with that in mind but not sure if it should be available on first launch)
  - A flashy but small button to display mod status and up and coming features
  - DONE 2026-11-14 (timeline bundles, Plans/Bundles.md, tested in-game): Add a way to bundle effects maybe? This might only add more confusion but instead of dragging many action blocks tp trigger at the exact same time add some sort of bundle action block that hold a list. 
    Maybe instead just add a feature when creating an action block to set the start/end times as part of a bundle which would clip it to the appropriate (not essential but might be nice)
    - The user, 2026-11-14: start this soon (after the automation UI step). Two purposes: 1. stacking effects that start together without setting the same start time on each (a bundle dropdown next to the start time in the config menu sets it to the bundle's); 2. clean exported code: blocks firing on the same tick share one guard instead of one `if (elapsedTicks == N)` each (today every timeline block gets its own guard, `ActionBlock.TimelineGuard`). Design being discussed: write `Plans/Bundles.md`



  New findings:
  - Transform blocks needs its own version of the sprite and hitbox controls since the projectile technically becomes anothe rprojectile. Add the a dropdown for the transformation to be into a vanilla/previously created projectile instead? Sprite and hitbox controls: DONE 2026-11-12, not tested in-game ("Facing and hitbox..." in the block's settings, the same editor as the motion panel). Still open: transforming into a vanilla / previously created projectile
  - When the lifetime of a projectile is smaller than the blocks defulats the timeline slider is off view and cant be dragged back: built 2026-11-13, not tested in-game (`Behavior/TimelineFit.FitBlock`: a freshly picked block whose default times reach past the lifetime is shrunk to fit)
  - Return block doesnt really work with rigid body physics (seems to change the position towards the player instead of adding velocxity towrads the player which should create rotation on the projectile)
  - Hitboxes must rotate with the prjectile because if the hitbox is rectangular and the projectiles spins the hitbox does not match it anymore
  - If players enter arena with full inventory they cannot pick up the runtime sword that is dropped: fixed 2026-11-18, not tested in-game (`StagePlayer`: never dropped; a full inventory sets the selected slot's item aside, saved with the player, and puts it back on leaving)
  - When you change projectiles lifetime while a time lane exists, the slider (or the end time if it is a interval block) hsould clamp to the lifetime becausew right now it stays off screen: built 2026-11-13, not tested in-game, as the user chose: a lifetime shorter than the blocks reach shrinks them ALL in proportion, the latest one ending at the new lifetime (`TimelineFit.FitTimeline`, from the Stats panel); a longer one leaves them; the Lifetime slider's hover hint warns about it. Max lifetime raised to 60 s