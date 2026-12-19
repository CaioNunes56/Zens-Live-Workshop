# Codebase overview: the mental model

**Drawn at commit `e11a6a8` (2026-11-18)**, branch `polish/pre-release`.

Open `CodebaseOverview.excalidraw` at https://excalidraw.com (menu > Open) or in VS Code's Excalidraw extension. The
drawing is generated from `CodebaseOverview.spec.json` by `.claude/skills/create-diagram/excalidraw_gen.py`. Edit the
spec, never the drawing. If you rearrange boxes in Excalidraw and save, tell me, so I write the next version next to
yours instead of over it.

The edges come from scanning type references across all 272 `.cs` files (each type mapped to its folder; false hits such
as nested `Field` / `Canvas` / `Layout` types and enum members named `Dropdown` were checked by hand and removed), not
from CLAUDE.md.

Colours: domain = blue, runtime = green, codegen = violet, UI = yellow, world/arena = orange, saving = teal, red =
problems.

---

## 1. Layers and folders

The mod has three layers stacked around one shared core.

- **Domain (blue):** what the user builds, as data.
  - `Workshop` holds the user's work as statics (`WorkshopValues` plus `WeaponState`, `ProjectileStats`,
    `MotionSettings`) and the domain value types (`ProjectileSprite`, `ProjectileHitbox`, `RigidBodyPhysics`...).
  - `Parameters` makes every setting a declared descriptor with values in a `ParameterSet`. Automation lanes live there
    too.
  - `State` holds the per-projectile values blocks remember.
  - `ActionBlocks` is the registry of the 22 blocks.
- **Runtime core (green):** `Behavior`. `BehaviorGraph` is the single source of truth for what the projectile does.
  `BehaviorRunner` interprets it on one projectile. The sub-folders (`Motion`, `Targets`, `Children`, `Conditions`)
  hold the shared rules blocks call. Each rule writes its generated twin beside its runtime code (diagram 4).
- **Three consumers of the same work:**
  - `Previewer` (green): the menu's simulation, host 1 of the runner.
  - `Projectiles` + `World` + `Items` (orange): the in-world interpreter and the arena, host 2 of the runner.
  - `CodeGeneration` (violet): the export.
- **Around them:**
  - `UI` (yellow): one `WorkshopUIState` shown by two hosts (menu, arena).
  - `Saving` (teal): `ProjectState` captures and applies the same statics.
  - `Utilities` (grey): leaf helpers that depend on nothing of ours.

**Rules each part owns:**

| Part | Rule it owns |
|---|---|
| `BehaviorGraph.CanConnect` | what may connect |
| `BehaviorGraph.LinksInRunOrder` + `BehaviorStateOwners.InRunOrder` | THE walk / state / sync order |
| `TickRule` | seconds -> ticks and the wait rule |
| `TimelineRepeat.Schedule` | when a repeating block runs |
| `MotionPipeline` | the stage order, claims and holds |
| `GeneratedParameterValue` | how any setting's value is written in code |
| `ProjectileHitbox.ForFrame` | the collision box |
| `WorkshopProject.Current` | world code's only door (decision 5) |
| `ProjectWriter` / `ProjectReader` | the one serializer |

**Known and by design (not smells):**
- `Behavior` <-> `ActionBlocks` reference each other: the graph holds blocks, and blocks use the facade and `TickRule`.
- Domain -> `CodeGeneration`: blocks, conditions and targets own their generated code, so the rule and its twin stay
  in one class (ARCHITECTURE_REVIEW 4.5).

## 2. Where the user's work lives

The data moves in one direction:

1. The UI panels edit parameters on `WorkshopValues` and its parts. `WorkshopValues.Behavior` is the graph; the
   timeline lanes, event strips and graph view are all views of it.
2. Three consumers read that state, in two different ways:
   - The **menu previewer** reads `WorkshopValues` directly (e.g. `SimulatorProjectile` takes `WorkshopValues.AirDrag`).
   - **World code** (`RuntimeItem`, `InterpreterProjectile`, `StagePlayer`, `StageDummy`, `StageCamera`) reads only
     `WorkshopProject.Current`. Today that is a set of live views of the same statics; later it becomes the synced
     project document.
   - The **export** (`WeaponCompiler`) reads `WorkshopValues` mostly. It reads `WorkshopProject.Current.Weapon` /
     `.Projectile` for the item stats, splash and pierce, on purpose ("from the same source as the in-world weapon",
     `WeaponCompiler.cs:140`).
3. **Saving** sits beside the consumers:
   - `ProjectSession` compares `ProjectState.Capture()` with the last save every 0.5 s while a window shows.
   - It autosaves 30 s after the first unsaved change.
   - It saves on Escape, on leaving the arena, on Export (`ControlPanelSelector.cs:92`, then `ExportWeapon`), on
     open / new, and on unload.
   - Opening a project = `ProjectReader` -> `ProjectState.Apply`. The UI hosts then see `Revision` change and rebuild.

## 3. One projectile tick

Both hosts drive `BehaviorRunner` in `Projectile.Update` order, and the generated `ModProjectile` writes the same order
out:

1. **`AI()`**, in this order:
   1. The automation clock (`AutomationClock.At(age, lifetime)`) is set for the whole hook.
   2. The tick's flags reset (no velocity claim, rotation follows the motion).
   3. On the first tick, the flow nodes linked from Spawn run.
   4. `RunDueWaits`: the delays and repeats whose stored fire tick is this tick, in `LinksInRunOrder`.
   5. `RunTimeline`: the timeline-pass blocks on their ticks (`Schedule.RunsOn`). A timed block's cycle end runs on
      the tick after its window.
   6. The motion pipeline:
      - `UpdateHold` / `UpdateEnemyHold` (a hold's end can kill the projectile).
      - Stage 1, default forces (`IMotionBody.ApplyDefaultForces`). Skipped when the tick is claimed, when a replacer
        runs, or while held.
      - Stage 2, steering. Not on a claimed or held tick.
      - Stage 3, overrides. Freeze always runs last.
      - While held: `FollowEnemy`, or zero velocity.
      - Stage 4, rotation.
2. **The host moves the projectile and collides it with tiles.** A tile hit calls `OnTileCollide`: impact links,
   trigger limits and votes. It returns true to kill.
3. **`OnHitNPC`**, on the owner's machine only. The host sets `World.HitEnemy` / `HitDamage` around it. The menu never
   calls it.
4. **The age advances:** `timeLeft--` in the world, `ElapsedTicks++` in the menu.
5. **When the lifetime ends or the projectile is killed:** `Kill` -> `OnKill` (Death links). In the world, the age
   comes from OnKill's `timeLeft` parameter.

Bundles do not exist at run time. `SyncBundles` has already copied each bundle's start and repeat onto its members.

The runner sees only `IBehaviorProjectile` (with `StateStore` behind `GetState` / `SetState`), `IMotionBody` and
`IBehaviorWorld`:

| Interface | Menu | World |
|---|---|---|
| `IBehaviorProjectile` + `IMotionBody` | `SimulatorProjectile` | `RealProjectileFacade` |
| `IBehaviorWorld` | `PreviewWorld` | `RealWorld` |

## 4. Previewer vs generated code

There are two kinds of sync pairs:

- **One class writes both sides.** The runtime rule and its code sit next to each other, which is the safe kind:
  - `ActionBlock`: `ExecuteBehavior` | `ActionStatements` / `ToString`
  - `BehaviorCondition`: `Evaluate` | `GenerateExpression`
  - `TimelineRepeat.Schedule`: `RunsOn` | `Condition`
  - `TargetSelector`: `TryResolve` | `Statements`
  - `EnemyScope`: `ForEach` | `Wrap`
  - `SplashDamage`: `Strike` | `SplashAround`
  - `AutomationCurve`: `ValueAt` | `RawValueAt` (= the generated `AutomationAt`)
  - `ProjectileHitbox.ForFrame`
- **Twins in two classes,** kept in sync by hand and by the cross-reference comments in both:

  | Runtime | Generated |
  |---|---|
  | `BehaviorRunner.RunNode` | `BehaviorCodeGenerator.EmitNode` |
  | `RunDueWaits` | `AppendAIFlow` |
  | `RunTimeline` | `MotionPipelineCodeGenerator.AppendTimelinePass` |
  | `RunCycleEnd` | `CycleEndCode` |
  | `RunMotionPipeline` | `AppendStages` |
  | `RigidBodyPhysics.Step` | the generated `StepRigidBody` |
  | `StateStore` | `GeneratedStateFields` |
  | `StatAutomation` | `StatAutomationCodeGenerator` |
  | `RingWave` / `WaveRing` | `ChildCodeGenerator` |

  These twins are where a behaviour change can silently diverge from the export. Each needs a matching edit and the
  scratchpad `gencheck`.

## 5. Extension points

| New... | Where it plugs in (in order) | Pattern |
|---|---|---|
| action block | `Blocks/<Name>Block.cs` + `.png` -> `ActionBlockLoader` (autoload, `Group`) -> `DeclaredParameters` -> `ExecuteBehavior` + `ActionStatements` / `ToString` -> `MotionStage` / `ReplacesDefaultForces` | `action-blocks.md`, `action-blocks-impact.md`, `motion-pipeline.md` |
| Branch condition | `Conditions/<Name>Condition.cs` -> `BehaviorConditionLoader` (key = class name) -> `Evaluate` + `GenerateExpression` | `conditions.md` |
| setting | `static readonly XParameter` -> owner's `ParameterSet` -> `ParameterControls` -> `Code(parameter)` -> `Automatable` / `AutomationTargets` | `parameters.md`, `automation-tracks.md` |
| state | `static readonly StateSlot<T>` -> `IStateOwner.StateSlots` -> `BehaviorStateOwners.InRunOrder` -> `GeneratedStateFields` (+ `SendExtraAI` when Synced) | `state-slots.md` |
| child spawner | `IChildSpawner.CreateChild` -> `ChildBehavior` -> `ChildSpawners.InRunOrder` -> `PreviewChildren` / `ChildProjectile` -> `ProjectileExportPlan.Children` -> `ChildCodeGenerator` | `child-projectiles.md` |
| world call | `IBehaviorWorld` member -> `PreviewWorld` (approximation or nothing) + `RealWorld` + the generated call of the same name | `behavior-world.md` |
| projectile member | `IBehaviorProjectile` -> `SimulatorProjectile` + `RealProjectileFacade` | `projectile-facade.md` |
| saved-format change | `ProjectKeys` -> `ProjectMigrations` -> `SettingsCodec` / `SpriteCodec` | `project-save-load.md` |

---

## Open questions the drawing raised (input for the review, nothing changed yet)

Ranked by impact. "Smell" = a dependency that goes the wrong way or a rule in the wrong place. "Question" = a decision
for the user.

### Smells

1. **S4. Simple physics is written three times.**
   - **Where:** stage 1 (`velocity.X *= AirDrag; if (gravityOn) velocity.Y += Gravity`) and stage 4 (face the
     velocity) are written separately in `SimulatorProjectile.cs:351-364`, `RealProjectileFacade.cs:193-226` and
     `ProjectileMotionCodeGenerator.cs:229`.
   - **Problem:** the simulator's version is written differently (it drags both axes, then puts the pre-drag Y back),
     and the two hosts read different sources (`WorkshopValues` vs `ProjectileDefinition`). This is the one physics rule
     that isn't a shared helper; `RigidBodyPhysics.Step` already is one.
   - **Possible fix:** a `SimplePhysics` step (or `MotionPipeline.ApplySimpleForces`) both hosts call, next to its
     generated twin.
2. **S1. Domain code reads the globals instead of being given its input.**
   - **Where:** `SoundBlock.cs:200,230` (`WorkshopValues.SelectedWeaponClass`), `WaveBlock.cs:258`
     (`WorkshopProject.Current...FrameTicks`), `SpinBlock.cs:61` and `SplashBurstBlock.cs:56,83` (their generated code
     asks `WorkshopProject.Current`), `SplashDamage.cs:94,99`, `ElapsedAtLeastCondition.cs:16` (slider max =
     `WorkshopValues.Lifetime`), and the widget `CircularSlider.cs:30` (`WorkshopValues.PreviewerShootingAngle`).
   - **Problem:** blocks reach out to the menu's statics. They will break or need rework when the project document
     replaces them (decision 5).
   - **Possible fix:** pass the context in, e.g. a codegen context with the projectile definition, and the max given
     by the caller.
3. **S3. Rules parked in `WeaponCompiler`.**
   - **`LifetimeTicks`** (`WeaponCompiler.cs:35`) is an alias of `TickRule.RoundedTicks`, but the previewer
     (`SimulatorProjectile.cs:204`), `ProjectileDefinition.cs:20` and `BehaviorCodeGenerator.cs:303` call it through the
     export class.
   - **The workshop folder paths** (`WorkshopFolder`, `InputFolder`, `WeaponCompiler.cs:401-410`) are used by
     `ProjectLibrary.cs:47`, `SoundBlock.cs:230` and `ZensLiveWorkshop.cs`, while `ZensLiveWorkshop.cs` itself still
     hard-codes `"GeneratedWeapons"`.
   - **Possible fix:** `TickRule.LifetimeTicks`, and one `WorkshopPaths`.
4. **S2. Domain -> UI.**
   - **Where:** `ActionBlock.BuildConfigSection(StackPanel, IPopupHost)` (`ActionBlock.cs:293-310`). `Sound`,
     `Transform` and `Wave` build their config UI by hand (`LabeledButton`, `Row`, `SpriteChoice`, `SpriteBodyPopup`).
   - **Problem:** the domain can't compile without the UI.
   - **Decision for you:** this is a known trade-off (most blocks have no UI code thanks to `ParameterControls`). Keep
     it, or move the hand-built sections to a UI-side registry keyed by block type.
5. **S5. World code uses a previewer class.** `RealProjectileFacade.cs:368` and `RealChildBody.cs:41` load textures
   through `Previewer.PreviewTextureCache`. It's a general cache of the user's PNGs, so it belongs in `Utilities`
   (beside `TextureFileLoader`).
6. **S7. Dead code.** `PlayerPreviewer.cs:49-50` (`_currentActionBlock`, `_currentActionBlockIndex`) are declared and
   never used. They are the only reason `Previewer` references `UI/BlockPicker`. `ZensLiveWorkshop.cs` has unused
   usings (`Mono.Cecil.Cil`, `MonoMod.Cil`, `Newtonsoft.Json.Serialization`, `Terraria.UI`, ...).
7. **S6. World -> UI.** `StageCamera.cs:69` asks `WorkshopWorldUISystem.IsOpen` to frame the stage. This is small, and
   arguably fine since both are client-side presentation. It could also be a flag the UI system sets on the camera.
8. **The sync order is derived twice.**
   - **Where:** `BehaviorStateOwners.SyncedSlots` (`BehaviorStateOwners.cs:52`, the interpreter's
     `SendExtraAI` / `ReceiveExtraAI`) and `GeneratedStateFields` (its own dedup + Synced filter, `:126`, the generated
     `SendExtraAI`).
   - **Status:** the order is the same today, but it's written twice. A multiplayer desync would be silent if one
     changed.

### Questions for you

9. **ARCHITECTURE_REVIEW decision 2 vs the code.** Decision 2 says exported mods depend on a shared Zen's Live Workshop
   runtime and call its helpers. The export today is standalone: `GeneratedHelper` writes each helper into the file. Does
   decision 2 still hold, or should it be updated to "standalone"?
10. **Two weapon-class enums** (`WeaponClass`, `SupportedWeaponClass`). This is ARCHITECTURE_REVIEW §3 item 6, still
    open.
11. **The two hosts duplicate their non-physics facade parts** (sprite, frames, Transform sprite, silhouette, hitbox;
    `SimulatorProjectile` 509 lines, `RealProjectileFacade` 387). Is that partly by design (arena first: the menu is the
    approximation), or worth a shared "projectile body" piece?

### CLAUDE.md vs the code (small)

- `Saving/ProjectFileIds.cs` holds `FileIdTable` and `FileResolver`: the file name matches neither class.
- "decision 7" (CLAUDE.md World section, `StageDummy.cs:14`) means Plans/StageMode.md's decision 7, not
  ARCHITECTURE_REVIEW §10, which has five.
- The Previewer entry doesn't list `PreviewTextureCache`. `ZensLiveWorkshop.cs` also creates `Projects/`
  (`ProjectLibrary.RootFolder`).
