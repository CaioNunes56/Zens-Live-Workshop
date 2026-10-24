# Zen's Live Workshop

tModLoader framework mod with a **live simulation previewer**: modders design weapons and
projectile behaviour in an in-game UI, preview it instantly, and export generated C# mod code.
Goal: remove the edit, rebuild, reload, test loop.

## Architecture

- `ZensLiveWorkshop.cs`: Mod entry. Creates `Main.SavePath/ZensWeaponWorkshop/{GeneratedWeapons,InputFolder}/<class>` folders.
- `Content/ActionBlocks/`: `ActionBlock` (custom `ModTexturedType`), `InstantActionBlock` / `TimedActionBlock`, and `ActionBlockLoader` (block registry, textures, factory `CreateFreshInstance`). Concrete blocks live in `ActionBlocks/Blocks/`, each `.png` next to its `.cs` (the texture path comes from the namespace, so the namespace must match the folder). Each block implements `ExecuteBehavior(IBehaviorProjectile)` for the previewer **and** its generated code: instant blocks override `ActionStatements()` (their `ToString()` is sealed and adds the timeline guard), timed and impact blocks override `ToString()`.
- `Content/Behavior/`: the behaviour graph, the single source of truth for what the projectile does and when. `BehaviorGraph` holds `EventNode`s (roots, one per `GraphEventType`: Spawn -> `AI()` timeline, TileImpact -> `OnTileCollide`, HitNPC -> `OnHitNPC` (not previewed: no NPCs), Death -> `OnKill`; `GraphEventInfo` has their names and rules), `ActionNode`s (wrapping action blocks, chainable through their "then" output), flow nodes (`DelayNode`, `BranchNode`) and `GraphLink`s (from an output pin, ordered, optional per-projectile `TriggerLimit`); `CanConnect` enforces the rules (one parent per node, no loops, actions only on events they support). Unconnected nodes are drafts that never run. Lives in `WorkshopValues.Behavior`; the timeline lanes and impact strip are views of it, and the previewer and `WeaponCompiler` run from it. `IBehaviorProjectile` is the projectile facade blocks and flow conditions act on (Terraria meanings: `Velocity`, `Center`, `OwnerCenter`, ..., Y down), so a real `Projectile` wrapper can implement it later.
- `Content/CodeGeneration/`: `WeaponCompiler` (code generation + saving output; `ExportWeapon` writes the projectile and the item), `ModAssetExporter` (this mod's textures as PNGs), `BehaviorCodeGenerator` (the behaviour graph's fields, AI flow, timeline chains and event hooks; mirrors `SimulatorProjectile.RunNode`), `ProjectileMotionCodeGenerator` (sprites, physics, rotation, PreDraw), `ProjectileExportPlan` (exported sprites incl. Transform Block textures), `GeneratedCodeConstants` (tModLoader member names written into generated code), `GeneratedCodeFormat`, `SpriteSheetExporter`.
- `Content/Workshop/`: `WorkshopValues` (shared static state) and the domain types `WeaponState`, `WeaponClass`, `SupportedWeaponClass` (its member names are the user's input/output folder names), `PlayerModelPosition`, `ProjectileSprite`, `SpriteSheetCut`, `SpriteSilhouette`, `RigidBodyPhysics`, `ProjectileHitbox`, `UserDirection` (converts user-facing counter-clockwise directions to Y down, once).
- `Content/Previewer/`: `PlayerPreviewer` (simulation and drawing, fixed 1/60 timestep), `SimulatorProjectile` (implements `IBehaviorProjectile`; Terraria conventions: Y down, px/tick, position measured from the spawn point), `MenuTimeTracker`, `PlayerPreviewerBox` (resizeable wrapper), `PreviewerControlPanel` (controls inside the previewer).
- `Content/UI/`: `WorkshopMenuSystem` (ModSystem that hooks the main menu and hosts the UI), `WorkshopUIState`, `UIFactory` + `Dim` (create and lay out elements in one call: `UIFactory.Create<T>(w, h)`, `.WithSize/.WithPosition/.WithAlign/.WithPadding`; no raw Width.Set chains for setup), `TextureFetcher` (vanilla textures used as UI icons).
  - `Windows/`: class selection, file explorer, workshop window (also the `IPopupHost`), sprite selection cards, `SpritePickerWindow` (sprite list + cutter, reusable).
  - `GraphView/`: `BehaviorGraphView` (pan/zoom canvas: wire pins, drag/click/right-click nodes, + Delay / + Branch; nodes lit while the previewer runs them via `Previewer/BehaviorActivity`), `GraphLayout`, `FlowNodeConfigMenu`, `FlowNodeText`; opened with the "Graph view" toggle under the block picker, it replaces the strips and lanes.
  - `EventStrips/`: one strip per non-timeline event above the timeline lanes (`EventActionStrip`: On impact, On hit NPC, On death; `PlacedBlockButton`). `BlockConfig/`: the block config menu and its request. `SpriteCutter/`: the sprite cutter window.
  - `ControlPanels/`: switchable panels (`ControlPanelSelector`, `ControlPanelFactory`, `ControlPanelType`, motion/timeline/temp panels).
  - `BlockPicker/`: action block buttons and picker. `Timeline/`: timeline lanes, block slider and indicators.
  - `Components/`: reusable widgets (`LinearSlider`, `CircularSlider`); `Components/Layout/`: `StackPanel` (vertical) and `Row` (horizontal) containers, `Separator`, `ResizeableSlidePanel`, `ResizeKnob` / `IResizeable`.
- `Content/Items/RuntimeItem`: ModItem held in the previewer (keep its name and path: texture, localization key and save identity depend on them).
- `Content/Utilities/`: `LogCollector` (debug logging of UI hierarchies).
- Namespaces always match folders, and no namespace segment may share a name with a class inside it.

## Rules

- **Use the `tmod-patterns` skill before writing tModLoader code.** Never invent tModLoader APIs. If no verified pattern exists, say so and ask.
- For design or coding work on this mod, prefer the `tmod-expert` subagent.
- Previewer behaviour and generated code must stay in sync: any change to a block's `ExecuteBehavior` needs the matching change in its generated code (`ActionStatements()` for instant blocks, `ToString()` for timed/impact).
- **Keep the `tmod-patterns` skill current:** any change to code a pattern describes updates that pattern in the same change; every new reusable mechanism (see ARCHITECTURE_REVIEW.md) gets a DRAFT pattern and an index row in SKILL.md.
- Architecture direction and decisions: ARCHITECTURE_REVIEW.md (section 10 has the decisions).
- No new magic numbers: put constants in a central place (see TODOS.md "Before 1st release").
- Build: `dotnet build ZensLiveWorkshop.csproj` (a hook runs this after every .cs edit). `ZensLiveWorkshop.csproj` is the only project file (the one in the .sln).
- Roadmap: TODOS.md.
