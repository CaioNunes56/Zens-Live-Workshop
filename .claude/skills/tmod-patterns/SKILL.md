---
name: tmod-patterns
description: Verified code patterns for Zen's Live Workshop and tModLoader (action blocks, UI elements, previewer simulation, code generation, textures/assets, mod lifecycle, hooks/detours). Use before writing or changing any tModLoader or mod code.
---

# Zen's Live Workshop pattern library

This is the source of truth for how code is written in this mod. tModLoader's public docs are
incomplete and this mod relies on undocumented APIs, so **patterns here beat your training data.**

## Rules

1. Before writing code, find the scenario below and read its pattern file.
2. Only files marked `Status: VERIFIED` are proven in-game. Copy their structure, API calls and
   ordering exactly. Change names and values, not the approach.
3. `Status: DRAFT` means "probably right, not tested in-game". You may use it but must say so.
4. `Status: EMPTY` or no matching scenario: **stop and tell the user** before inventing an approach.
   Propose one, clearly labelled UNVERIFIED, and list every API you are not sure exists.
5. Never invent tModLoader / Terraria members. If you can't point to a pattern file, existing code
   in this repo, or tModLoader source that contains the member, treat it as unconfirmed.
6. Each pattern's "Common mistakes" section lists things that compile but fail in-game. Check it.
7. **UI text must fit its box** (pattern ui-text-fit.md): sentences wrap, labels go in controls that size or cut them,
   fixed-height areas with growing content scroll. Never pick a width or height for text by eye.
8. Patterns follow the code. A change to anything a pattern describes updates that pattern in the same
   change, and a new reusable mechanism gets a new DRAFT pattern + index row. If a pattern disagrees with
   the code, the code wins: fix the pattern, then continue.

## Scenario index

| Scenario | File | Status |
|---|---|---|
| Behaviour graph: events -> actions/chains/Delay/Branch/Repeat (repeat every N, N times or until death), validation, previewer walk + codegen, trigger limits, views, checking codegen and previewer-vs-generated firing ticks | [patterns/behavior-graph.md](patterns/behavior-graph.md) | DRAFT |
| Timeline repeat: any timeline block runs again every N seconds (N times or until death), stored on the Spawn link, one stateless schedule for runner + generated guards, the end moment and state reset per cycle, lane ghosts | [patterns/timeline-repeat.md](patterns/timeline-repeat.md) | DRAFT |
| Automation tracks: a parameter's value over the projectile's age (lanes of points under the timeline, `Parameter.Automatable`, `AutomationCurve` in the owner's ParameterSet, `AutomationClock` per projectile, the ONE generated-code emitter `GeneratedParameterValue` / `ActionBlock.Code(...)` for every parameter value, generated helpers, automated stats the projectile owns: splash radius, damage, knockback, the greyed bound control) | [patterns/automation-tracks.md](patterns/automation-tracks.md) | DRAFT |
| Timeline bundles (several timeline blocks sharing one start time and repeat: BehaviorGraph.Bundles, GraphLink.Bundle, SyncBundles, the config menu's bundle dropdown, lane drag of a bundle, the Bundles popup) and merged timeline guards in the export (blocks on identical ticks share one `if`, the order check, plain-words comments); compiling and running generated code headless (Roslyn + a real Projectile) | [patterns/timeline-bundles.md](patterns/timeline-bundles.md) | DRAFT |
| Adding a Branch condition (registered type: texts, parameters, state, previewer check + generated expression), condition keys for save/load | [patterns/conditions.md](patterns/conditions.md) | DRAFT |
| Per-projectile state (counters, timers, flags, stored values) for blocks, flow nodes, conditions, links; multiplayer sync (SendExtraAI / ReceiveExtraAI, netUpdate; the in-world interpreter's sync order, BehaviorStateOwners) | [patterns/state-slots.md](patterns/state-slots.md) | DRAFT |
| Creating a new action block (instant / timed / impact), adding a block category | [patterns/action-blocks.md](patterns/action-blocks.md) | DRAFT |
| Saving and opening a project: the versioned project JSON (one serializer: ProjectWriter / ProjectReader, Newtonsoft), every ParameterSet by key (SettingsCodec), blocks and conditions by key, stable node / link / bundle ids, BehaviorGraph.Restore, user files copied into the project (ProjectFiles), migrations, autosave and the open project (ProjectSession), the projects list, what a new setting / block / field needs to be saved | [patterns/project-save-load.md](patterns/project-save-load.md) | DRAFT |
| Settings as parameters: declaring a block / flow node / condition / trigger-limit setting, run-time option lists (ChoiceParameter), generated config controls, visibility rules, clone, get/set by key, change notification, one source per setting (a setting's control built from its Parameter, defaults/ranges as named constants in the owner) | [patterns/parameters.md](patterns/parameters.md) | DRAFT |
| Action block that runs on impact (ModProjectile.OnTileCollide, previewer floor) | [patterns/action-blocks-impact.md](patterns/action-blocks-impact.md) | DRAFT |
| Custom UI elements, layout, UIState, input | [patterns/ui-elements.md](patterns/ui-elements.md) | EMPTY |
| UI: a UIState shown inside a world (ModSystem.UpdateUI + ModifyInterfaceLayers, LegacyGameInterfaceLayer, mouseInterface so clicks don't use the item), the workshop UI in a world (always open in the arena), an always-visible HUD button, a UI covering only part of the screen (the arena's left part: which clicks reach the game, `WorkshopUILayout`) | [patterns/in-game-ui.md](patterns/in-game-ui.md) | VERIFIED |
| UI: creating and laying out elements (UIFactory + Dim: size, offsets, alignment, padding) | [patterns/ui-factory-layout.md](patterns/ui-factory-layout.md) | DRAFT |
| UI: any text in the UI must fit its box: wrapped sentences (UIFactory.WrappedText), buttons / option toggles / dropdowns / checkboxes that size or cut their labels, fixed-height areas that scroll (StackPanel.EnableScrolling) | [patterns/ui-text-fit.md](patterns/ui-text-fit.md) | VERIFIED |
| UI: draw a texture scaled to fit with an overlay (grid, tints, nearest-neighbour) | [patterns/ui-texture-fit-overlay.md](patterns/ui-texture-fit-overlay.md) | DRAFT |
| UI: collapsible sections, each opened/closed on its own and sized to its content, in one scrolling list (the block-group picker) | [patterns/ui-accordion.md](patterns/ui-accordion.md) | VERIFIED |
| UI: integer input with - / + buttons (IntStepper) | [patterns/ui-int-stepper.md](patterns/ui-int-stepper.md) | DRAFT |
| UI: a titled section of controls with a coloured header (GroupBox), sizing a StackPanel to its content (ContentHeight, ChildGap) | [patterns/ui-group-box.md](patterns/ui-group-box.md) | VERIFIED |
| UI: a hand-drawn box border from a strip image (corner + side pieces mirrored and repeated, ArtBorderStyle / ArtBorderPanel, Content/Assets/CustomBorders) | [patterns/ui-art-border.md](patterns/ui-art-border.md) | DRAFT |
| UI: choosing one of many options from a list (Dropdown, anchored popup via IPopupHost.ShowPopupAt, option colours such as rarities) | [patterns/ui-dropdown.md](patterns/ui-dropdown.md) | VERIFIED |
| UI: typing text or a number into a box (vanilla UISearchBar: Main.GetInputText, PlayerInput.WritingText, IME), NumberField / IntControl.Field, Escape and hotkeys while typing (TextInputFocus) | [patterns/ui-text-input.md](patterns/ui-text-input.md) | VERIFIED |
| UI: dragging a handle/knob with the mouse | [patterns/ui-drag-handle.md](patterns/ui-drag-handle.md) | DRAFT |
| UI: fixed clipping frame + sliding inner panel ("car window") | [patterns/ui-clip-viewport.md](patterns/ui-clip-viewport.md) | DRAFT |
| UI: child element notifying its owner (events, not Parent casts) | [patterns/ui-child-events.md](patterns/ui-child-events.md) | DRAFT |
| UI: when GetDimensions/GetInnerDimensions are valid (Recalculate override) | [patterns/ui-dimension-timing.md](patterns/ui-dimension-timing.md) | DRAFT |
| UI: limiting which area receives the mouse (ContainsPoint override) | [patterns/ui-hit-testing.md](patterns/ui-hit-testing.md) | DRAFT |
| UI: containers with internal trees (InsertChild + obsolete Append) | [patterns/ui-container-insertchild.md](patterns/ui-container-insertchild.md) | DRAFT |
| UI: scrollable multi-column grid (UIGrid + UIScrollbar) | [patterns/ui-scroll-grid.md](patterns/ui-scroll-grid.md) | DRAFT |
| UI: modal popup over a window (backdrop blocks input) | [patterns/ui-modal-popup.md](patterns/ui-modal-popup.md) | DRAFT |
| UI: pan/zoom canvas drawing boxes, wires and text with SpriteBatch; node editing gestures (graph view) | [patterns/ui-graph-canvas.md](patterns/ui-graph-canvas.md) | DRAFT |
| UI: double-click on a draggable element | [patterns/ui-double-click.md](patterns/ui-double-click.md) | DRAFT |
| UI: icon button with left click = settings, right click = delete | [patterns/ui-item-button-clicks.md](patterns/ui-item-button-clicks.md) | DRAFT |
| UI: selection cards (a tree of choices as data, `CreationCatalog`; levels of picture cards with upcoming "Coming soon" cards, breadcrumb + Back, a leaf opening the next step in place; `CreationSelectionWindow`) | [patterns/ui-selection-cards.md](patterns/ui-selection-cards.md) | DRAFT |
| Running the behaviour graph on a projectile from its hooks (BehaviorRunner: OnSpawn / AI / OnTileCollide / OnHitNPC / OnKill, call order per tick, IMotionBody physics, activity listener); hosting it in the previewer or an in-world ModProjectile | [patterns/behavior-runner.md](patterns/behavior-runner.md) | VERIFIED |
| In-world interpreter: one ModProjectile running the workshop's projectile in a real world (Projectile.Update hook order, real-Projectile facade + physics, drawing the user's sprite), the workshop weapon's stats at run time (CanUseItem between uses), `/zlw item` ModCommand, reading the project through `WorkshopProject` | [patterns/in-world-interpreter.md](patterns/in-world-interpreter.md) | VERIFIED |
| A test world the player enters and leaves (SubworldLibrary subworld: modReferences + compiling against another mod, Subworld flags ShouldSave / NoPlayerSaving / NormalUpdates, own gen passes building tiles/slopes/half blocks/platforms/water, spawn point, full light, no enemy spawns, `/zlw arena` / `/zlw leave`, main-menu entry, multiplayer subservers) | [patterns/subworld-arena.md](patterns/subworld-arena.md) | VERIFIED |
| Stage lock and camera: freezing the player's controls (ModPlayer.SetControls / CanUseItem), pinning them on a spot (PreUpdateMovement), framing the camera off the player (ModSystem.ModifyScreenPosition, zoom), screen shake in the arena (own CameraModifierStack; changed 2026-11-12, re-test), hiding vanilla HUD layers (GameInterfaceLayer.Active, layer names), the arena's stage mode | [patterns/stage-lock-camera.md](patterns/stage-lock-camera.md) | VERIFIED |
| A prebuilt map (TEdit .wld shipped in the mod) as a subworld's tiles: reading the world header by hand (size, spawn, layers), WorldFile.LoadFileFormatHeader + LoadWorldTiles, world version limits (Main.curRelease) | [patterns/arena-map.md](patterns/arena-map.md) | VERIFIED |
| Target dummy NPC: never dies (life refilled, CheckDead; not immortal so homing can chase it: changed 2026-11-13, re-test), still, never despawns, no health bar (ModNPC); keeping NPCs on spots from a setting (ModSystem.PostUpdateNPCs reconcile, NewNPC, SyncNPC), the arena's stage dummies, pushable dummies (gravity / tile collision toggled in AI, back on the spot after standing still) | [patterns/stage-dummy-npc.md](patterns/stage-dummy-npc.md) | VERIFIED |
| Previewer simulation (SimulatorProjectile, Y-down conventions, fixed timestep, collision box, drawing) | [patterns/previewer-simulation.md](patterns/previewer-simulation.md) | DRAFT |
| The world around the projectile (IBehaviorWorld behind `projectile.World`): particles (Dust.NewDustPerfect), screen shake (PunchCameraModifier, CameraModifierStack), menu PreviewWorld vs arena RealWorld, adding a world member | [patterns/behavior-world.md](patterns/behavior-world.md) | DRAFT |
| Effects on enemies and the owner: the On hit NPC hit context (target, damageDone), "The enemy hit" / "Enemies nearby" scope (EnemyScope), NPC.AddBuff, Player.Heal, pushing NPCs (SetEnemyVelocity, knockBackResist), the splash area (striking other NPCs from OnHitNPC: NPC.SimpleStrikeNPC, synced; SplashDamage), hook-dependent generated code (ActionStatements(eventType)), netUpdate after On hit NPC | [patterns/enemy-effects.md](patterns/enemy-effects.md) | DRAFT |
| A block's target point (owner, nearest enemy, cursor: TargetSelector, the owner's use button held (controlUseItem, synced), NPC.CanBeChasedBy, Main.MouseWorld in Synced aim slots), generated helper methods written once per file (GeneratedHelper, FindNearestEnemy) | [patterns/targets.md](patterns/targets.md) | DRAFT |
| Child projectiles: a block spawns another projectile (IChildSpawner, IBehaviorWorld.SpawnChild on the owner's machine, ChildSpawn's ai0..ai2 per-spawn values, the one in-world ChildProjectile type, OnSpawn source + SendExtraAI for the spawner's index, the menu's PreviewChildren, one generated class per spawner), the Wave Block's ring | [patterns/child-projectiles.md](patterns/child-projectiles.md) | DRAFT |
| A projectile hitting by a custom shape (ModProjectile.Colliding: a ring's swept edge band), once per NPC (local immunity, cooldown -1), knockback away from a point (HitModifiers.HitDirectionOverride), CanDamage false (visual only), CanCutTiles false | [patterns/custom-collision.md](patterns/custom-collision.md) | DRAFT |
| Menu previewer stand-ins for world-only effects: approximate particles from the vanilla dust sheet, shaking the previewer's drawing (PreviewEffects, stepped with the simulation) | [patterns/preview-effects.md](patterns/preview-effects.md) | DRAFT |
| Projectile facade: what blocks' ExecuteBehavior and flow conditions act on (IBehaviorProjectile), adding a member | [patterns/projectile-facade.md](patterns/projectile-facade.md) | DRAFT |
| Movement: motion stages per tick (default forces / steering / overrides / rotation), a block's MotionStage, gravity on/off (Gravity Block), the motion hold (Stick: held still from an event until an end tick), the enemy hold (Stick to enemy: rides along with an enemy), a timed block's window end moment (HasWindowEnd: Follow Cursor), RotationFollowsMotion, mirroring hook point | [patterns/motion-pipeline.md](patterns/motion-pipeline.md) | DRAFT |
| Generating mod source code (WeaponCompiler: physics, rotation, hitbox, PreDraw) | [patterns/code-generation.md](patterns/code-generation.md) | DRAFT |
| Projectile hitbox (and the "Show damage area" splash circle overlay, DamageAreaOverlay: DRAFT part): the collision box (custom W x H or the automatic square, centred on the centre of mass, clamped to the frame) used identically by the previewer, the in-world interpreter and the generated code; the motion panel's Hitbox editor (drag to move, edge handles to resize), reset on a new sprite | [patterns/projectile-hitbox.md](patterns/projectile-hitbox.md) | VERIFIED |
| Extra textures for a generated ModProjectile (Texture + suffix, Load/Unload) | [patterns/extra-textures.md](patterns/extra-textures.md) | DRAFT |
| Loading/injecting textures and assets at runtime | [patterns/assets-textures.md](patterns/assets-textures.md) | EMPTY |
| Image files on disk: load a Texture2D, read RGBA pixels, save a PNG | [patterns/texture-file-io.md](patterns/texture-file-io.md) | DRAFT |
| Sound files on disk: play a user's .wav/.ogg/.mp3 in the previewer, export it with the generated mod (SoundStyle from Texture + suffix) | [patterns/audio-files.md](patterns/audio-files.md) | DRAFT |
| Exporting one of this mod's own textures as a PNG (.rawimg in the .tmod) | [patterns/mod-asset-export.md](patterns/mod-asset-export.md) | DRAFT |
| Mod lifecycle: Load/Unload, ModSystem, custom loaders | [patterns/mod-lifecycle.md](patterns/mod-lifecycle.md) | EMPTY |
| IL edits, detours, On_/IL_ hooks | [patterns/hooks-detours.md](patterns/hooks-detours.md) | EMPTY |

To add a scenario: copy [patterns/_TEMPLATE.md](patterns/_TEMPLATE.md), fill it in, and add a row here.
Keep the Status column in sync with the file.
