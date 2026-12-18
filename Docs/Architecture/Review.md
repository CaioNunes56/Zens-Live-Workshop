# Pre-release code review

Branch `polish/pre-release`. One area at a time, the user's pick. Findings are ranked by impact, each with the
standard it breaks and the user's decision. Nothing is refactored before the user approves it.

Map: `CodebaseOverview.excalidraw` + `CodebaseOverview.md` (drawn at `e11a6a8`, 2026-11-18). Its "Open questions" are
the first candidate findings: S1-S7, the sync order, and questions 9-11.

## Areas

Proposed order: domain core -> runtime -> codegen -> UI -> world -> saving.

| Area | Folders | Status | Commit |
|---|---|---|---|
| Domain core | Workshop, Workshop/Definitions, Parameters, State, ActionBlocks | not reviewed | |
| Runtime | Behavior (+ Motion, Targets, Children, Conditions), Previewer, Projectiles | not reviewed | |
| Codegen | CodeGeneration | not reviewed | |
| UI | UI/** | not reviewed | |
| World | World, Items, Commands | not reviewed | |
| Saving | Saving | not reviewed | |
| Cross-cutting | Utilities, ZensLiveWorkshop.cs | not reviewed | |

## Findings

### F1. The Motion panel copied its parameters' ranges (UI, 2026-11-18): approved, done (`bc6b991`)
- **Problem:** `ProjectileMotionPanel.cs:83-92` built its six sliders with hand-written ranges, labels and decimals
  (`new LinearSlider(0f, 0f, -0.5f, 0.5f, "Launch Spin")`). It set them from `WorkshopValues` (`SetSliderDefaults`) and
  wrote them back every frame in `Update`. Raising `MotionSettings.MaxLaunchSpin` to 20 didn't reach the slider.
- **Standard broken:** one source per setting. No magic numbers (CLAUDE.md).
- **Options discussed:**
  - (a) A `BoundInput` factory polled in `Update`. Rejected: polling makes the control the value's owner, and it
    overwrites undo/redo or another player's edit one frame later. It would also be a second binding mechanism next to
    `ParameterControls`.
  - (b) Pass the constants into `new LinearSlider`. Rejected: it only fixes the range; the label, decimals, starting
    value, write-back and locks stay duplicated.
  - Chosen: the existing `ParameterControls.Create`, which writes on change.
- **Done:**
  - The sliders come from `ParameterControls.Create`, through `CreateSlider` (a cast to `LinearSlider` keeps
    `ApplyMode`'s `.Enabled`).
  - Removed: `SetSliderDefaults`, the six per-frame write-backs, the four hand-attached `AutomationLock`s, and the
    commented-out `HAlign`/`VAlign` block (dead code, approved).
  - Updated the `MotionSettings` doc comment, `parameters.md`, the SKILL.md index row and the CLAUDE.md Motion phrase.
- **Behaviour:** the same labels, widths and decimals. The ranges now come from the parameters, so Launch Spin is ±20.
  Values are written when a slider is dragged, not every frame. The export is not touched.
- **Room:** each slider still fills its fixed 180 px column (`SliderColumnWidth`), in the same panel in both hosts.
  Launch Spin's widest value text grows from "-0.5" to "-19.99". `LinearSlider` reserves room for the widest value of
  its range and shrinks the label otherwise. "Launch Spin" (~95 px) + "-19.99" (~50 px) ≈ 145 px < 180 px: estimated
  from the font's average glyph width, not measured.

### F1 side findings (2026-11-18): open
- **F1a.** `WorkshopValues.SpeedMultiplier` is the property behind the `Speed` parameter (`MotionSettings.Speed`). The
  name doesn't match. Not approved yet; the panel no longer uses it.
- **F1b.** Launch Spin's new max of 20 is above `RigidBodyPhysics.MaxSpin` = 0.6 rad/tick, which every physics step
  clamps the spin to (`RigidBodyPhysics.cs:33,95`). Above 0.6 the slider has no further effect. Your call: lower the
  max, raise `MaxSpin`, or make one follow the other. `SpinBlock.MaxSpinKick` = 0.5 says it is "the Launch Spin slider's
  range", a copy of the old number.

### F3. A rigid body can never spin forever (runtime + codegen, 2026-11-18): logged, not to fix yet
- **Found by:** the user's question: with Stability 0, why does it lose spin? How can it spin forever "as if in a 0g
  space"?
- **Problem:** `RigidBodyPhysics.SpinDamping` = `BaseSpinDamping` (0.01) + stability × 0.25, so even Stability 0 loses
  1% of the spin per tick (half after ~69 ticks, ~1.15 s). Gravity 0 + Air Drag 1 (`DragCoefficient` = 0, so no drag and
  no drag torque) + Stability 0 is the closest to space today, and it still slows down. Its cap is F1b (`MaxSpin` 0.6).
- **Why it's there:** `9ad8b02` (2026-10-14, the first rigid-body commit), commented "even an unstable body slowly
  settles". The drag torque is a restoring force (a spring towards tip-first) and removes no energy, so without some
  damping an arrow in air would wobble forever.
- **Options:**
  - (A) Stability 0 = no damping (no floor). Simple, but an arrow in air at Stability 0 wobbles forever.
  - (B) Recommended: the floor applies only when there is air, scaled by the airflow (e.g. by `DragCoefficient` or
    only above `MinAirflowSpeed`). Vacuum (Air Drag 1) at Stability 0 then spins forever, up to the cap, and arrows in
    air still settle. Stability stays as extra damping on top.
- **Blast radius:**
  - `RigidBodyPhysics.Step` / `SpinDamping`, used by both hosts.
  - The generated `SpinDamping` member (`ProjectileMotionCodeGenerator.cs:105-107`): the export changes on purpose,
    and the runtime and the export must change together.
  - `motion-pipeline.md` / `code-generation.md` where they state the formula.
  - Saved projects at Stability 0 feel different.
- **Do together with F1b** (both are about the spin).

### F2. Parameter declarations with inline numbers (domain, 2026-11-18): proposed
- **Problem:** about 55 defaults and bounds are written as literals inside `new(...)` declarations instead of named
  constants at the top of their owner:
  - The blocks: Wave 7, ScreenShake 4, Particles 4, Orbit 3, FollowCursor 3, StickToEnemy 2, Speed 2, Recall 2,
    Magnet 2, Lifesteal 2, Homing 2, and one each in Teleport, Stick, Spin, Push, Debuff, Bounce.
  - `GraphNodes` 3, `EnemyScope` 1, the three conditions 1 each.
  - `ControlPanelSettings` (Motion 4, ProjectileStats 2, WeaponState 3).
- **Standard broken:** the 2026-11-18 standard below, and no magic numbers.
- **Open question:** does a natural zero bound or default (`min: 0f`, "0 = none") need a name too, or only real tuning
  values?
- **Proposed fix:** a mechanical rename in each file with no value changes. Byte-identical export (gencheck).

### F4. Four root folders instead of everything under `Content/` (cross-cutting, 2026-11-18): logged, decide before the domain core review
- **Source:** a mod maker's organisation tips (Terraria Discord, see "Outside advice" below): roots Core / Common /
  Content / Utilities, namespaces of at most 3 elements.
- **Problem:** all 267 namespaces start with `ZensLiveWorkshop.Content.`, a segment that says nothing (all the code is in
  it), and the depth reaches 5 (`ZensLiveWorkshop.Content.UI.Components.Layout`). Nothing in the layout says which
  folders are the engine, so the dependency direction (S1, S5, S6 in the overview) has no folder to enforce it.
- **Proposed layout:** Core = Behavior, Parameters, State, CodeGeneration, Saving (the engine); Common = Projectiles,
  World, Previewer (how it runs inside Terraria); Content = the blocks and conditions themselves (what mod makers copy);
  UI; Utilities. Rule: Core never references Common or UI.
- **Why now:** this is a framework, so the namespaces become a public API at release. Renaming them now is free;
  after release it breaks every mod that builds on it.
- **Blast radius:** every namespace and `using`, and each block's texture path (it comes from the namespace: the PNG
  moves with its .cs). Check first: `RuntimeItem` keeps its path (its save identity), saved projects store blocks by
  `ActionBlock.Key` (believed to be the class name, not the namespace: confirm), the export stays byte-identical.
  Mechanical, but the biggest refactor on the list: if done, do it first, so later findings land in the new layout.

### F5. `Utilities/` holds features, not utilities (cross-cutting, 2026-11-18): logged
- **Source:** the same tips ("Utilities split by what references they use: Xna, Terraria, tModLoader").
- **Problem:** `DamageAreaOverlay`, `HitboxOverlay`, `DamageAreaFlashes` and `ChildTextures` are drawing features of
  specific areas; only `TextureFileLoader`, `AudioFileLoader` and `LogCollector` are real utilities.
- **Proposed fix:** move each feature next to the area it draws for; split what stays by the references it uses. Small.
  Fold into F4 if F4 is done.

### F6. Runtime classes and their code generators live in different folders (cross-cutting, 2026-11-18): logged, discuss with F4
- **Source:** the same tips ("organise by mechanic, not by type").
- **Observation:** the code mostly already groups by mechanic (Motion, Children, Targets, Saving). The exception is
  deliberate: each runtime class and its generator are split by layer (`MotionPipeline` in Behavior,
  `MotionPipelineCodeGenerator` in CodeGeneration; `RingWave` / `ChildCodeGenerator`; ...). Putting each pair side by
  side would help the "previewer and export stay in sync" rule, but it mixes the engine with the C# writer, and the
  standalone export may need to stay separate (overview question on decision 2).

### F7. Args structs for long public signatures (all areas, 2026-11-18): logged, check per area
- **Source:** the same tips ("Args structs to avoid long / volatile method signatures, especially for an API").
- **Observation:** `ChildSpawn` already is one. Other mods will call the framework, so check each area's public
  methods for long parameter lists during its review.

### F8. Instant / Timed / Impact as subclasses of `ActionBlock` (domain core, 2026-11-18): question for the ActionBlocks review
- **Source:** the same tips ("avoid inheritance more than once").
- **Observation:** `ModTexturedType -> ActionBlock -> InstantActionBlock -> SpeedBlock`. The base class itself stays
  (see below), but whether the timing kind should be a subclass or a setting of one block type is worth a look:
  `ActionBlock.cs` is 522 lines and the sealed `ToString` / `ActionStatements` split is the kind of thing the warning
  is about. Not a refactor now.

### F9. CLAUDE.md lags the `ControlPanelSettings` move (docs, 2026-11-18): logged
- The user moved `MotionSettings`, `WeaponState` and `ProjectileStats` into `Content/Workshop/ControlPanelSettings/`
  and renamed the last two `WeaponStateSettings` / `ProjectileStatsSettings`. CLAUDE.md's `Content/Workshop/` line and
  the patterns that name them still use the old names and folder. Fix with the next docs pass (and the overview
  diagram on its next update).

### Outside advice (a mod maker on the Terraria Discord, 2026-11-18): what doesn't apply, and why
- **"Avoid inheritance more than once, no abstract classes for content."** Aimed at content mods (`BaseSword` ->
  `BaseFireSword`). Here `ActionBlock` and `BehaviorCondition` are the framework's extension points, the way
  tModLoader gives `ModItem`: subclass and get registered. Keep them (F8 is the one part worth a look).
- **"No `<ModName>Item` / `<ModName>Projectile` god classes."** `RuntimeItem` and `InterpreterProjectile` have to
  exist: the users' weapons can't be their own types without a rebuild, which is what the mod removes. They hold little
  logic (`BehaviorRunner` does the work). The real god class is `WorkshopValues` (overview smell S1).
- **"Stackable components with an Enabled boolean"** and **"instance fields to customise behaviours"**: already the
  design (action blocks wired as data in a graph; `Parameter` / `ParameterSet`).
- **"Don't split every type into its own file; order types small to big."** Taste; the code mixes both
  (`ActionBlock.cs` has four classes, `GraphNodes.cs` the nodes). Open: does the user want a house rule?

## Temporary changes for the demo (2026-11-18, all reverted the same day)

For a demo the user asked to switch off the custom borders and the block icons, and to hide their user name in the
paths the UI shows (a `ScreenPath` helper in the file explorer header and two hovers). After the demo all three were
reverted at the user's request: the code is back as it was at `e11a6a8`, and the switches, `ScreenPath` and its pattern
are gone.

## Scope decisions

- **The animation editor goes into the first release** (the user, 2026-11-18): the one exception to the feature
  freeze, so the advanced modders who prefer writing code have a tool they'd use from launch (Discord feedback). In
  TODOS.md (release checklist 1.10 + "Next features"); needs a design plan first. Keep the sprite / animation code
  separable during the review (F4) so the editor can stand on its own.

## Standards the user stated

- **One source per setting** (the user, 2026-11-18, F1): a setting's label, default, range and decimals live only in
  its `Parameter`, as named constants at the top of the class that owns it. Every control for it is built from the
  parameter (`ParameterControls.Create` / `ParameterEditor`) and writes on change, never by polling. Recorded in
  `parameters.md` ("One source per setting").
