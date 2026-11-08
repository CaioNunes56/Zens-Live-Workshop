# Architecture review: can the code take the TODOS.md roadmap?

Date: 2026-10-23. Branch: `feature/behavior-graph` (after merging `feature/sprite-cutter`).
Scope: every item in TODOS.md, including "Future plan" (full mod creator, bosses, cross-mod, AI-assisted tuning),
checked against this repo, the pattern library (`.claude/skills/tmod-patterns`) and the local tModLoader source
(`ModSources/TmodRepo/tModLoader`, including ExampleMod).

---

## 1. Short answer

**It holds up well for adding one more block at a time. It won't hold up for the next ~20 blocks plus the "mod creator" vision.**

The behaviour graph is the strongest part of the codebase. Events, actions, flow nodes and validation are
cleanly separated, it is the single source of truth, and the views never change it directly. Keep it.

The weak spots aren't inside any one class. They are **cross-cutting concerns that every planned feature needs**,
and right now each block solves them by hand:

| Concern | Today | Planned features that need it |
|---|---|---|
| Block settings | Hand-written properties + hand-built UI (`BuildConfigSection`) + hand-written constants + hardcoded English labels, in every block | every new block, Tween, translation, save/load, AI tuning |
| Per-projectile state | 3 separate hand-made mechanisms (trigger counts, delay timers, branch counters), each mirrored in codegen with its own field prefix | Repeater, Homing (target), Orbit (angle), Sticky (stuck NPC + offset), Particle spawner (interval), Tween (start value), multiplayer sync |
| "Who/where" (targets) | Hardcoded "owner" inside Recall and Teleport | Homing, cursor homing, Orbit, Magnet, buffs, heal, knockback, pull/push, Area |
| Motion ownership | One global flag: "any block active = turn off gravity and drag" | Homing + gravity, Orbit, Magnet, gravity switch, Recall, physics rework |
| Logic written twice | `ExecuteBehavior` (previewer, Y up) and `ActionStatements` (generated, Y down), kept in sync by hand | every block and every Branch condition |
| Global state | `WorkshopValues` static fields, used from 28 files; exactly one projectile | multiple projectiles, items, NPCs/bosses, save/load, AI tuning |

Each new block today costs **140 to 190 lines** (Teleport 184, Speed 165, Recall 141). Most of that is UI
boilerplate, constants, labels, a Y flip and rounding. About 20 blocks are planned, so that is ~3,500 lines, and
every one of them repeats the same 6 concerns. That is the bloat to prevent.

**Recommendation:** before adding the next batch of blocks, build the **five foundations in section 4** (each one
has at least 3 planned users in TODOS.md, so none of them is speculative). Then look at the **strategic fork in
section 6** before going past projectiles.

---

## 2. What is already solid (keep it)

- **BehaviorGraph** (`Content/Behavior/`): one source of truth, validated by `CanConnect` (no loops, one parent per
  node, actions only on events they support), drafts never run. Lanes, strips and the graph view are views of it.
  This is the right backbone for a "game engine"-style tool.
- **Category base classes** (`InstantActionBlock` / `TimedActionBlock` / `ImpactActionBlock`) with
  `SupportedEvents`. The sealed `ToString()` + `ActionStatements()` split (instant blocks no longer write their own
  time guard) is exactly the kind of "write the shared part once" move the rest of the code needs more of.
- **RigidBodyPhysics** is kept free of previewer types so it can be transliterated into generated code. That is
  the model the blocks should follow (see 4.5).
- **ProjectileExportPlan** collects everything that gets exported (sprites, Transform textures) in one place.
- **UIFactory / Dim, StackPanel / Row, IPopupHost, ModalPopup**: a small, consistent UI toolkit.
- **Codegen harness** (described in `behavior-graph.md`): loads the built DLL and diffs generated code before and
  after a change. This is the base for automated tests (section 7).

---

## 3. Bugs and drift found during the scan

These are worth fixing before any refactor, because the refactor would otherwise carry them along.

1. **The generated weapon probably shoots a projectile that doesn't move.** The generated `ModItem` sets
   `Item.shoot` but never `Item.shootSpeed`, and the generated projectile never sets a launch velocity
   (`ProjectileMotionCodeGenerator.AppendAIStart` only sets rotation and spin). The previewer launches at
   `PreviewerShootingAngle * SpeedMultiplier`. ExampleGun sets `Item.shootSpeed = 10f` for that reason. This is
   more serious than the TODO entry suggests, and it belongs to the class-profile work (4.6). *(Read from the code,
   not tested in-game.)*
2. **Culture-dependent numbers in the generated code.** `WeaponCompiler.cs:152` interpolates
   `block.StartTime * TicksPerSecond` (a float) and `:46` writes `{weapon.Knockback}f`, both with the current
   culture. On a pt-BR machine `1.5` prints as `1,5`, which doesn't compile. The pattern library already says to use
   `GeneratedCodeFormat.Float`. Separately, `BounceBlock` and `SpeedBlock` each have their own `FloatLiteral` copy.
3. **Double block registration** (already in TODOS.md). `GetTemplates()` hides it with a `GroupBy`, and it also
   logs on every call.
4. **The pattern library has drifted from the code.** This matters because the `tmod-expert` agent is told to
   copy patterns "exactly":
   - `action-blocks.md` still says instant blocks "write their own time guard" in `ToString()`, and refers to
     `WorkshopValues.SelectedActionBlocks`, which no longer exists.
   - `behavior-graph.md` names `ActionBlock.GenerateCode(eventType)`; the real member is `GenerateStatements`.
   - Concrete proof that this costs time: `TeleportBlock` was written against the old `ToString()` API on the other
     branch and broke on merge.
   - **Fix:** make "update the pattern file" part of any change to a pattern's subject, and say so in `CLAUDE.md`.
5. **Hidden assumption: `Projectile.penetrate = 1` is hardcoded.** `GraphEventInfo.CanRepeat` and the HitNPC event
   description depend on it ("pierces 1 NPC, so it then dies"). Sticky, every on-hit effect, and any piercing
   weapon need pierce count to become a real projectile setting, with the event rules derived from it.
6. **Two weapon-class enums.** `WeaponClass` (5 values, used for `DamageClass.{...}`) and `SupportedWeaponClass`
   (3 values, folder names). `WeaponState` is read-only test data (`"MyWeapon"`, 20 damage, ...).
7. **Block IDs are list indices** (`ActionBlockLoader.Register` returns `Count - 1`). That's fine at runtime, but a
   saved project needs stable string IDs (the block's `FullName`), or adding a block reorders every saved file.

---

## 4. The five foundations (relationships between the TODO items)

Each one below lists the planned features that need it, so it is clear none of them are speculative.
Code shapes are **design sketches only (UNVERIFIED, not compiled)**. Per the tmod-patterns rules, each would need
its own pattern file once it is built and tested.

### 4.1 Settings as data (`Parameter` descriptors)

**Who needs it:** every new block, Branch conditions, flow nodes, physics settings, weapon stats, class profiles,
**Tween** ("automate any slider"), **translation**, **save/load**, **AI tuning**, randomize/reset, undo.

This is the most important relationship in the whole roadmap. Tween, the AI feature, translation and save/load all
ask the same question: *"what settings does this thing have, what are their ranges, and how do I read or write one
by name?"* Today nothing can answer that, because settings are plain C# properties with their UI built by hand.
There are also three parallel copy mechanisms: `ActionBlock.Clone` (MemberwiseClone), `FlowNode.CloneSettings` /
`CopyFrom`, and `TriggerLimit.Clone`.

```csharp
// Sketch: a block declares its settings once.
public sealed class FloatParameter : Parameter
{
    public string Key;            // "Distance": save/load, Tween target, AI field name, localization key
    public float Min, Max, Default;
    public int Decimals;
    public Func<bool> VisibleWhen; // e.g. only in "By offset" mode
}

internal class TeleportBlock : InstantActionBlock
{
    public readonly EnumParameter<TeleportMode> Mode = new("Mode", TeleportMode.BlinkForward);
    public readonly FloatParameter Distance = new("Distance", min: 0, max: 400, def: 80, decimals: 0);
    public readonly AngleParameter Direction = new("Direction") { VisibleWhen = ... };
    // No BuildConfigSection: the config menu builds sliders/toggles/checkboxes from the parameter list.
}
```

What this gets you:
- **Config UI for free.** Teleport's 60 lines of mode-switching UI become `VisibleWhen` conditions. Custom UI
  (Transform's sprite picker) stays possible through a `SpriteParameter` or the existing override.
- **Tween** becomes trivial: "pick any `FloatParameter` on any node, animate it from A to B over time".
- **AI tuning** gets a schema it can fill: the AI outputs `{ "Distance": 120 }`, and the parameter clamps and
  validates it. Without this, the AI can't safely touch anything.
- **Save/load** is a generic loop over parameters, not a serializer per block.
- **Translation:** the parameter key doubles as the localization key (4.7).
- **Rounding** ("round the value when storing it so previewer and codegen agree", now repeated in every block)
  moves into the parameter.

**Cost:** one parameter type per control (float, int, bool, enum, angle, sprite, target), plus refactoring the
config menu to build from the list. Existing blocks can move over one at a time.

### 4.2 Per-projectile state slots

**Who needs it:** Repeater, Delay, Branch "first N", trigger limits (already built 3 times), Homing (current
target), Orbit (angle), Sticky (stuck NPC + offset), Particle spawner (tick counter), Tween (start value),
Recall (caught flag), and **multiplayer sync** for all of them.

Today each stateful thing has its own dictionary in `SimulatorProjectile` (`_triggerCounts`, `_delayTimers`,
`_branchCounts`) and its own naming scheme in `BehaviorCodeGenerator` (`impactTriggers<i>`, `delayTimer<k>`,
`branchCount<k>`). With ~8 more stateful features, both files grow by one dictionary and one prefix for each.

```csharp
// Sketch: a node declares the state it needs; both sides allocate it generically.
public interface IStatefulNode
{
    IEnumerable<StateSlot> StateSlots { get; }   // name + type (int/float/bool/Vector2/npc index) + initial value
}
// Previewer: projectile.State(node, "angle")   -> one Dictionary<(GraphNode, string), object>
// Codegen:   ctx.Field(node, "angle")          -> unique field name, declared once, e.g. "orbit0_angle"
```

The multiplayer part matters: ExampleJavelinProjectile keeps "is sticking" and "target index" in `Projectile.ai[]`
so they sync. With slots declared as data, the generator can write `SendExtraAI` / `ReceiveExtraAI` for every slot
automatically (both hooks confirmed in `tModLoader.xml`), instead of every stateful block getting multiplayer
right by hand.

The pattern library already has the rule "keep per-projectile state on `SimulatorProjectile`, not on the block"
(blocks are shared by every projectile). Slots turn that rule into a mechanism.

### 4.3 Targets (`TargetSelector`)

**Who needs it:** Homing (nearest NPC), Home toward cursor, Orbit (a point or the owner), Magnet, Pull/push enemies,
Apply buff, Heal owner or target, Knockback override, Area, plus Recall and Teleport (today hardcoded to "owner").

At least 9 planned blocks are really *"do X relative to / to a target"*. Without a shared selector, each block
re-implements "find nearest NPC", "owner center" and "mouse position" in both previewer and codegen.

```csharp
// Sketch: a parameter type, so any block can offer "target: [Owner | Cursor | Nearest enemy | Hit NPC | Fixed point]".
public enum TargetKind { Owner, Cursor, NearestEnemy, HitNPC, FixedPoint }
// Previewer: resolves against the preview world (owner, mouse, dummy NPCs: see 4.3b).
// Codegen: emits the matching expression; NearestEnemy writes one FindClosestNPC helper, once per file.
```

Checked in tModLoader source: `Main.MouseWorld` exists (Main.cs.patch:968). In multiplayer, the cursor is only
known on the owner's client, so cursor targets need an `if (Projectile.owner == Main.myPlayer)` guard plus a
`netUpdate`. Build that into the selector once. `FindClosestNPC` is **ExampleMod's own helper** in
ExampleHomingProjectile, not a tModLoader API, so the generator has to write it.

**4.3b Preview NPCs.** The previewer has no NPCs, so HitNPC can't be previewed, and neither can Homing, Magnet,
buffs, knockback, pull/push, sticky-on-enemy or Area. That's about half the planned blocks. One **target dummy**
in the previewer (a box with a hitbox that you can drag) unlocks all of them, plus previewing the HitNPC event.
It's the highest-value single previewer feature on the list.

### 4.4 Motion composition

**Who needs it:** Homing, Orbit, Magnet, Recall, Speed, Freeze, Gravity on/off, "make physics intuitive", mirroring.

Today: "a block owns the velocity" means that while *any* timed or instant block is in its window, gravity and
drag stop (`blockIsActiveThisFrame` in the generated AI, the `_currentActionBlocks.Count > 0` branch in the
previewer). That works for one block at a time. It breaks once blocks combine:
- Homing + gravity (a homing arrow that still drops): gravity is off while homing runs.
- Gravity switch: it isn't a motion block at all; it changes the default motion.
- Two motion blocks at once: whichever runs last overwrites the velocity.

Replace the flag with an explicit per-tick motion pipeline that every movement block and the physics plug into:

```
1. default forces   (gravity, drag)            <- gravity switch toggles a state slot here
2. steering         (homing, magnet, orbit pull) add or blend toward a target velocity
3. overrides        (freeze, set velocity)     last word, explicitly
4. integrate + collide
```

Each movement block declares which stage it's in. The previewer and codegen run the stages in the same fixed order.
This is also where "mirror with the player's direction" lives: one `direction` multiplier applied in the pipeline,
not in every block.

### 4.5 Logic written once, not twice

**Who needs it:** every block and every condition.

Every block implements its behaviour twice in two dialects: `ExecuteBehavior` (C# on `SimulatorProjectile`,
**Y up**) and `ActionStatements` (C# as strings, **Y down**). The rule "previewer and codegen must stay in sync" is
enforced only by care. Bounce, Speed and Teleport each have a "flip Y for the generated code" comment. Homing,
Orbit, Magnet and cursor homing are all positional math, so they're where flip mistakes will happen.

Three steps, cheapest first:

1. **Switch the simulation to Terraria's conventions** (Y down, positions instead of offset-from-spawn). It's a
   one-time refactor of `SimulatorProjectile`, `PlayerPreviewer` drawing and the existing blocks, and it removes
   every flip from every future block. Do this **before** the movement blocks.
2. **Shared helper math**, like `RigidBodyPhysics`: put each block's non-trivial math in a static method that
   takes plain values (`Vector2 position, Vector2 velocity, ...`). The previewer calls it, and the generator writes
   the same method into the generated file (as with `StepRigidBody`). Then `ActionStatements` shrinks to "call the
   helper with these arguments", and only the call is duplicated, not the math.
3. **Parity tests** (section 7): run the previewer for N ticks and compare against expectations. The codegen
   harness already exists.

A bigger option, running the *real* code in the preview, is the strategic fork in section 6.

---

## 5. Other relationships worth an interface

### 5.1 One "repeat every N" mechanism covers 3 TODO items

**Repeater**, **timer-based code** and **Particle spawner (continuous)** are the same thing: *run what follows
every X ticks, N times (or forever)*. The graph forbids loops, but it doesn't need one: a **Repeat flow node**
(interval + count, with one state slot for its counter) behaves like a self-restarting Delay, with no cycle in the
graph. Then:
- Repeater = put a Repeat node in front of any block (no per-block setting, so no change to every block class).
- Timer-based code = Repeat on the Spawn event.
- Continuous particles = Repeat → Particle burst. The spawner block then only needs a "burst" mode.

### 5.2 Conditions as registered types (like blocks)

`BranchCondition` is an enum with two switch statements that must match (`SimulatorProjectile.EvaluateBranch` and
`BehaviorCodeGenerator.Condition`), plus UI in `FlowNodeConfigMenu`. Every new condition ("hit an enemy",
"touching a tile", "distance to owner") means 3+ edits in 3 files. Make conditions polymorphic, like action blocks:

```csharp
public abstract class Condition      // Evaluate(sim) + Emit(ctx) + Parameters + optional StateSlots
```

The same conditions could later drive "Repeat until", "Sticky until" and "Homing only within range".

### 5.3 Entity effects + area shapes

Apply buff, Heal, Knockback, Pull/push, "Effect block (change an entity property)" and Area are really two things:
- an **effect** applied to an entity (`NPC.AddBuff` exists; ExampleJavelin uses it in `OnHitNPC`), and
- **who it applies to**: the hit NPC, a target (4.3), or everything in an **area shape**.

So **Area isn't a separate block family**. It's an area shape plus a list of effects, and the same effects work
on hit. Interface: `IEntityEffect { Apply(sim target) ; Emit(ctx, targetExpr) }`. Without this, you'd write
"buff on hit", "buff in area", "heal on hit", "heal in area" and so on as separate blocks.

### 5.4 Visual layer

Multi-layer sprites, Transform, Particles, the Area sprite, screen shake and future trails or glowmasks all add
*drawing* in both the previewer and the generated `PreDraw` / `PostDraw`, and they all need textures exported.
Today blocks can't draw at all. Only `SimulatorProjectile` and `ProjectileMotionCodeGenerator` know about drawing,
and `ProjectileExportPlan` only knows about the projectile's own sprite and Transform sprites.
- Generalize `ProjectileSprite` into a reusable **sprite asset** (image + cut + facing + center of mass). It's
  already almost that, and it's immutable, which is good.
- Make **multi-layer** the base: a projectile has an ordered list of layers (sprite, offset, blend, glow).
  Transform then means "swap layer 0", and single-sprite projectiles are a one-layer list. Do this **before**
  adding more visual blocks, so they all target layers.
- Add a **preview effects layer** in `PlayerPreviewer` that blocks can add short-lived visuals to (particles, area
  circles, camera shake offset). The menu has no Terraria world, so `Dust` won't simulate there (the leftover
  `_localDustClone` in PlayerPreviewer suggests this was already tried). A small particle list that draws dust
  textures is enough.
- Screen shake: `PunchCameraModifier` exists and ExampleMod's MinionBossBody uses it. Make a pattern file before
  using it.
- Let `ProjectileExportPlan` accept textures from any block or layer.

### 5.5 Code generation as contributors

`WeaponCompiler.GenerateProjectileCode` hardcodes the order of every section, and `GenerateWeaponCode` is a fixed
melee item. Weapon classes, layers, sync code, helpers (FindClosestNPC), effects and later NPCs all need to
**add lines to the same hooks** (several features may need `OnHitNPC`, `SetDefaults`, fields, usings, Load/Unload).

```csharp
// Sketch
interface IClassContributor { void Contribute(ModClassBuilder cls); }
cls.Field("int", "orbit0_angle"); cls.Hook("SetDefaults").Add(...); cls.Hook("OnHitNPC").Add(...); cls.Using("Terraria.ID");
```

A builder that owns indentation also removes the hand-counted `\t\t\t` in the 11 files that write generated code
(every block plus the three generators). Those escapes are fragile: during the TeleportBlock merge fix, a shell
script turned them into real line breaks and the file stopped compiling. Physics, behaviour,
sprites and the class profile each become a contributor, and `WeaponCompiler` becomes a short list of them.

### 5.6 Weapon class profiles

"Ranged and Magic don't differ yet" will turn into if/else chains across codegen, the previewer and the UI unless
it's one interface:

```csharp
interface IWeaponClassProfile
{
    void ContributeItem(ModClassBuilder item);   // e.g. Item.DefaultToRangedWeapon(...) / DefaultToMagicWeapon(...)
    IEnumerable<Parameter> Parameters { get; }   // ammo type, mana cost, use style...
    PreviewPose PlayerPose { get; }              // swing vs hold-out in the previewer
}
```

Checked in tModLoader source (`Item.cs.patch`): `DefaultToRangedWeapon(baseProjType, ammoID, singleShotTime,
shotVelocity, hasAutoReuse)`, `DefaultToMagicWeapon(...)`, `DefaultToThrownWeapon`, `DefaultToWhip`, and
`DefaultToSpear` all exist. **Important for ranged:** a weapon with `useAmmo` fires the *ammo's* projectile, so
the generated item has to force its own projectile type in `ModifyShootStats` (ExampleGun overrides
`ModifyShootStats` with `ref int type`). This profile also fixes bug 3.1 (shootSpeed). Merge the two class enums.

### 5.7 Localization

All UI text is `const string` in each class (74 string constants outside codegen, plus inline literals such as
`ModeLabels` arrays). tModLoader supports custom content types:
`ILocalizedModType` (`LocalizationCategory` + `GetLocalization(suffix)`), and the docs say custom `ModType` classes
can use it (`ILocalizedModType.cs` in TmodRepo). `GetLocalization` also adds missing keys to the hjson
automatically. `ActionBlock` is a `ModTexturedType`, so it can implement it. Combined with 4.1, each parameter key
becomes `Mods.ZensLiveWorkshop.ActionBlocks.TeleportBlock.Distance.Label`, which is the whole translation engine
for blocks. Waiting until there are 30 blocks means touching every file. With parameters it comes almost for free.

---

## 6. The strategic fork: the menu simulator vs. previewing inside a world

The "Future plan" section (bosses, cross-mod add-ons, biomes, dungeons, accurate visualization) raises a question
that should be decided early, because it changes how much of section 4 is worth building.

**Path A: keep re-simulating Terraria in the main-menu UI (today).**
Good for projectiles: instant, no world needed, fully controlled. But every Terraria system you want to preview
has to be **re-implemented**: tile collision (today: box edges), NPCs (none), Dust (doesn't run), buffs, knockback,
lighting. For bosses, NPC AI, biomes or dungeons that isn't realistic. The previewer would turn into a second
Terraria.

**Path B: an in-world sandbox with a live interpreter.**
Preview inside a real, small test world. One generic `ModProjectile` (and later `ModNPC`) **interprets the
behaviour graph live** each tick, so editing a setting changes the running projectile with no rebuild. That's the
same goal of removing the edit-rebuild-reload loop, but against real Terraria. The interpreter then uses real
`Projectile`, real NPCs, real tiles, real Dust and `Main.MouseWorld`, so `ExecuteBehavior` and the generated code
become nearly the same Terraria code (which largely solves 4.5). Code generation stays for export.
Costs: the preview needs a world, and things like world switching or a "subworld" need research (nothing in the
pattern library covers them, so it's **UNVERIFIED**). The existing `RuntimeItem` ModItem is already a step in
this direction.

**Suggested approach:** don't choose yet, but **don't make A harder to leave**. Concretely:
- Write blocks against a small **projectile facade** interface (position, velocity, rotation, owner, target query,
  state slots) instead of `SimulatorProjectile` directly. Then `SimulatorProjectile` is one implementation, and a
  real-`Projectile` wrapper could be another later. That costs almost nothing now and keeps B open.
- Do the Y-down switch (4.5 step 1), which you'd need for B anyway.
- Try a **one-week spike** of B (an interpreting ModProjectile in a normal world, one block) before starting
  NPCs or bosses.

**World hosting answered (decided 2026-11-08 by the user):** the test world is a **SubworldLibrary** subworld
(`Content/World/WorkshopArena`, entered from any world with `/zlw arena`; pattern `subworld-arena.md`).

---

## 7. Project model, persistence, testing (needed for "Future plan")

- **`WorkshopValues` is a global singleton for one projectile**, used from 28 files. Items, several projectiles
  (split or child projectiles, "Magnet: pull *every* projectile"), NPCs and AI tuning all need a **project
  document**: `WorkshopProject → ItemDefinition, ProjectileDefinition[] → (sprite layers, physics, BehaviorGraph)`.
  The previewer and codegen get the definition passed in instead of reading statics. Migrate gradually: first wrap
  the statics in a `ProjectileDefinition` that `WorkshopValues` exposes, then update the readers one at a time.
- **Save/load** (not in TODOS.md, but everything in "Future plan" assumes it): a versioned JSON of the project,
  with blocks by stable `FullName` (bug 3.7) and settings via parameters (4.1). The **AI feature** is "produce or
  modify this JSON", so the schema and validation layer *is* the AI integration point.
- **Testing** (in the pre-release list): the pure model is testable without Terraria (`BehaviorGraph.CanConnect`,
  `TriggerLimit`, `RigidBodyPhysics`, and parameters). Add golden-file tests on the existing codegen harness (graph
  in → expected `.cs` out). Later, check that generated code compiles against `tModLoader.dll` (tModLoader compiles
  mods with Roslyn, so this should be possible, but it's **UNVERIFIED**). That catches every "previewer and
  generated code disagree" or "generated code doesn't compile" bug, including 3.2.

---

## 8. Are the current patterns suitable?

**At the micro level, yes.** The UI patterns (layout, clipping, hit testing, child events, modal popups) and the
action-block pattern are precise, explain their reasons, and list the mistakes that compile but fail in-game.

**At the macro level, they're missing.** Every pattern answers *"how do I add one more X"*. None answers *"how do
X and Y share something"*. The gaps match the sections above:

| Missing pattern | Section |
|---|---|
| Block parameters (declare settings; UI, clone, save, localize from them) | 4.1 |
| Per-projectile state slots + multiplayer sync | 4.2 |
| Target selection (owner / cursor / nearest NPC / hit NPC) | 4.3 |
| Motion pipeline stages | 4.4 |
| Shared helper math for a block (RigidBodyPhysics style) | 4.5 |
| Conditions | 5.2 |
| Entity effects | 5.3 |
| Code contributors / class builder | 5.5 |
| Localization of custom ModTypes (verified API, needs an in-game test) | 5.7 |
| Project model + save/load | 7 |

Also: `previewer-simulation.md`, `mod-lifecycle.md` and `assets-textures.md` are EMPTY, although the code for them
already exists and works. Filling those three in is cheap and protects the parts every feature touches.

And as noted in 3.4, the pattern files have to be **updated in the same change** as the code they describe,
or the expert agent will keep reproducing old APIs.

---

## 9. Suggested order

**Phase 0: fix and align (small, now)**
1. Launch velocity / `shootSpeed` in the generated weapon (3.1).
2. Culture-safe numbers everywhere in codegen; remove the duplicate `FloatLiteral`s (3.2).
3. Double registration (3.3).
4. Update `action-blocks.md` and `behavior-graph.md` to the current API; add the "update patterns with the code"
   rule to `CLAUDE.md` (3.4).

**Phase 1: foundations, before the next block batch**
5. Simulation in Terraria conventions (Y down) + a projectile facade interface (4.5, 6).
6. Parameters, then move the existing 8 blocks over (4.1).
7. State slots, then move trigger limits, delay and branch counters over (4.2).
8. Conditions as types (5.2) and the Repeat flow node (5.1).
9. Motion pipeline (4.4).

**Phase 2: unlock the block list**
10. Target selector + preview target dummy (4.3), then Homing, cursor homing, Orbit, Magnet, gravity switch.
11. Entity effects + area shape (5.3), then buff, heal, knockback, pull/push, Area, Sticky (needs the pierce setting, 3.5).
12. Visual layer + multi-layer sprites (5.4), then particles, screen shake.
13. Tween (needs 4.1).

**Phase 3: toward the mod creator**
14. Code contributors (5.5) + weapon class profiles (5.6), then Ranged and Magic for real.
15. Project model + save/load (7), then localization (5.7) and the AI tuning groundwork.
16. Spike of the in-world interpreter (6) before NPCs or bosses.

**Guardrail against over-engineering:** only build an abstraction once it has **3 concrete users in TODOS.md**.
Everything above meets that bar. A general entity-component system, a plugin API for other mods, or a full
expression language don't meet it yet, so leave them out.

---

## 10. Decisions (2026-10-23)

1. **Preview direction:** lean toward Path B (a small custom world). Research it with the spike first.
2. **Runtime:** generated mods depend on a shared Zen's Live Workshop runtime and call its helpers. Helper math
   is written once and used by the previewer, the future in-world interpreter and exported mods.
3. **Multiplayer:** required. Some blocks interact with other players. State slots (4.2) include sync from the
   start, and targets (4.3) include players.
4. **Save/load and undo/redo:** in scope for the 1st release, following the plan.
5. **Multiplayer co-creation is a main goal (2026-11-08):** players build together in a hosted test world; each
   client has its own UI, the server holds the one true project and broadcasts every change (TODOS.md "Future
   plan"). Consequences: undo/redo and history are built on **edit operations** (not state snapshots) from the
   start; the project document (section 7) replaces the `WorkshopValues` statics and is the one place edits enter;
   save/load and the network share one serializer. The in-world spike stays singleplayer, but its interpreter reads
   the project through that one object.

Agreed process: phase 0 + phase 1, then the in-world spike. Pattern files are updated with every change
(rule in CLAUDE.md, the tmod-expert agent and SKILL.md).

## 10b. Original questions

1. **Path A or B (section 6)?** Or should the spike decide it? This changes how much to invest in the menu previewer
   (target dummies, particles, collision).
2. **Generated mods without a dependency:** should exported code always be standalone (today's approach: every
   helper is written into the file), or is depending on a small "ZensLiveWorkshop runtime" mod acceptable? A runtime
   dependency would let generated files *call* shared helpers instead of copying them (fixes 4.5 for real), but
   users of the generated mod would need the runtime installed.
3. **Multiplayer:** is it a goal for the generated content? If yes, sync (4.2) has to be part of the state-slot
   design from the start. Adding it later means revisiting every stateful block.
4. **Undo/redo and save/load:** are they in scope for the 1st release? Both get much cheaper after 4.1.
