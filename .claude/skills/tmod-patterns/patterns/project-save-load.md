# Pattern: Saving and opening a project (versioned JSON, one serializer, user files, autosave)

Status: DRAFT
Verified on: not yet tested in-game (compiles on tModLoader TML_2026_09, 2026-11-14). Headless (scratchpad
`sl/roundtrip`, reflection over the built dll like gencheck): save -> load -> save byte-identical, the generated code
identical after Apply, en-US and pt-BR give the same file, 39 error / library / session checks pass. Built from
Plans/ProjectSaveLoad.md.

## Use when
- Anything the user makes must survive closing the game: a new setting, a new block, a new kind of node, a new
  per-project value (a stage setting), a new user file type.
- Something must be sent or stored as "the project" later (the network, project tabs, AI edits): use the same
  writer/reader, never a second format.

## Don't use when
- Per-user preferences (debug toggles, UI layout, the open panel): not part of a project (decision 6). Keep them out
  of `ProjectState`.
- Per-projectile run-time state (StateSlots): never saved, it starts fresh on every projectile.

## Code
```csharp
// Content/Saving/. The one way in and out (ProjectSession uses it; the network later will):
FileIdTable files = new FileIdTable();
JObject content = ProjectWriter.WriteContent(ProjectState.Capture(ProjectSession.ProjectId), files); // the same project = the same content
JObject filesSection = ProjectFiles.Store(folder, files, originalsOfCopies);   // copies user files into <folder>/Files (SHA-256)
JObject root = ProjectWriter.Compose(content, filesSection, modVersion, DateTime.UtcNow);
ProjectFiles.WriteAtomically(ProjectLibrary.ProjectFile(folder), ProjectJson.ToText(root));   // .tmp, then File.Move(overwrite)

if (ProjectJson.TryParse(text, out JObject read, out string error)                  // dates never parsed, floats as double
    && ProjectReader.TryRead(read, folder, out ProjectReadResult result, out error)) // false only for "not a project"
{
    result.State.Apply();          // every WorkshopValues object assigned at once; result.Report = what was skipped
}

// A NEW SETTING needs nothing: declare the Parameter (parameters.md); SettingsCodec writes every ParameterSet by key.
// A NEW BLOCK needs nothing: saved by ActionBlock.Key (class name), made by ActionBlockLoader.TryCreate(key).
// A block field that is NOT a parameter (like StartTime, Duration, DisplayColor) must be added to
// ProjectWriter.WriteNode + ProjectReader.ReadNode by hand: prefer a parameter.
// A NEW CustomParameter<T> type: add its case to SettingsCodec.TryWriteValue / ReadValue (as ProjectileSprite ->
// SpriteCodec), else it is silently not saved. A string that is a user file: CustomParameter<string> { HoldsFilePath = true }.
// A NEW WorkshopValues field that belongs to the weapon: add it to ProjectState (Capture, Apply, Fresh default),
// ProjectWriter.WriteContent and ProjectReader.TryRead, with a ProjectKeys constant.
// A NEW flow node kind: add it to ProjectReader.FlowNodeKinds (saved by class name).
```

## Why it works / undocumented details
- **Newtonsoft.Json 13.0.3** ships with tModLoader (`Libraries/Newtonsoft.Json`, a dependency in tModLoader.deps.json);
  the in-game build references every Libraries dll (`ModCompile.GetTerrariaReferences`, local tModLoader source) and
  `dotnet build` gets them through tMLMod.targets' `Libraries/**/*.dll`; tModLoader's own ConfigManager uses it.
  `new JValue(float)` exists (ctor list checked by reflection) and writes the shortest text that reads back as the
  same float ("0.1", "-1.5707964", "1E-07"), culture-invariant (checked under pt-BR). Parsed numbers come back as
  double / long; the parameters' own `TryConvert` accepts both (`NumberConversion.TryToDouble`).
- **Determinism** is what makes "changed?" cheap: `WriteContent` has no time, version or file hashes, and keeps every
  order (nodes in `_nodes` order, links in `_links` order = sibling run order, bundles, parameters in declaration
  order, conditions by key). `ProjectSession` compares the content text with the last save every 0.5 s; no edit has
  to report itself. Autosave = 30 s after the first unsaved change; flushed on Escape (menu), leaving the arena,
  `ModSystem.PreSaveAndQuit` (ProjectSaveSystem), Export, opening / starting another project and `Mod.Unload`.
- **Stable ids**: `GraphNode.Id`, `GraphLink.Id`, `TimelineBundle.Id` from one counter per graph (`NextId`, saved;
  `Clear` restarts it). Links name nodes by id, a link names its bundle by id. A re-wired link gets a new id.
- **Automation lanes** are saved inside their ParameterSet with a `rank` (their place in `AutomationCurve.Order`
  order); `ReadContext.BindLanes` creates them at the end, by rank, with `AutomationCurve.FromPoints` (MovePoint can't
  restore points one by one: it holds each time between its current neighbours).
- **The graph** is rebuilt by `BehaviorGraph.Restore`, not `Connect`: a chain wired before its parent reached an
  event fails "connect to an event first" in saved order. Restore checks the structure, then CanConnect's placement
  rules from each event, drops what fails (target = draft) and reports it; then `SyncTimelineRepeats` (bundles win).
  The saved `nextBundleColor` is kept as is (the user may have picked colours).
- **User files** (decision 3): the files section has `copy` ("Files/Star.png", always "/"), `original` (absolute) and
  `sha256`. Open: the original while it exists, else the copy (`ProjectFiles.CopyPath`), else unset; a sprite whose
  size changed is cut again (same columns x rows) and its hitbox clamped (both reported). A copy in use keeps its
  true original on the next save (`ProjectReadResult.OriginalsOfCopies`). Unreferenced copies are deleted on save.
- **Where**: `Main.SavePath/ZensWeaponWorkshop/Projects/<ClassName>/project.json` + `Files/` + `project.opened.json`
  (the file as last opened; "Open the backup" when the file is damaged). Never in the mod folder: tModLoader packs
  every non-source file of a mod folder into the .tmod (`ModCompile.IgnoreResource` / `IgnoreCompletely`).
- **Versions**: `formatVersion` int; `ProjectMigrations.Steps[i]` turns version i+1 into i+2 (JObject edits) before
  reading. A file from a newer version opens as a copy (decision 4: new id, name + " copy", no folder until a change).
- **The UI refresh** is one rule: `ProjectSession.Revision` changes when another project becomes the open one; each
  host (menu, arena) rebuilds its WorkshopWindow (and the arena strip) when it sees a new revision. Every panel reads
  WorkshopValues when built, so no panel has reload code. In a world, `WorkshopProjectiles.KillLocalPlayers` ends
  the old project's projectiles in flight.
- **Headless harness**: set `Terraria.Program.SavePath` before anything touches `Main`; register block and condition
  templates by reflection into `ActionBlockLoader._registeredBlocks` / `BehaviorConditionLoader._templates`;
  `AudioFileLoader` can't decode a sound headless (switch File sounds to Vanilla around code generation).

## Common mistakes (compile but fail in-game)
- `ToString()` / `float.Parse` on numbers for the file: pt-BR writes "0,1". Only JValue and `ProjectJson` helpers.
- Saving `ActionBlock.Type` (load-order index) or a list index instead of a key / id: wrong block after an update.
- Renaming a block or condition class, a parameter key, a flow node class or an enum member that shipped, without a
  `ProjectMigrations` step: that value or node is skipped on open (reported, but lost).
- Reading through `GetValue` while saving: inside an AutomationClock it returns the lane's value. Use `GetBaseValue`.
- A new user-visible field kept outside `ProjectState` (or a new CustomParameter type without a codec): it silently
  resets to its default after a restart. The round-trip harness catches it only if the scenario sets it: extend it.
- Building UI from `ProjectSession.Update` or opening a project inside a list's click: swap windows through
  `DeferredUIActions` (the list doing the asking is inside the old tree).

## Real examples in this repo
- Content/Saving/: ProjectKeys, ProjectState, ProjectJson, SettingsCodec, SpriteCodec, ProjectWriter, ProjectReader,
  ReadContext, LoadReport, ProjectMigrations, ProjectFileIds (FileIdTable, FileResolver), ProjectFiles, ProjectLibrary,
  ProjectSession, ProjectSaveSystem
- Content/Behavior/BehaviorGraph.cs (`Restore`, ids), GraphNodes.cs (`Id`, `BranchNode.ConditionInstances`)
- Content/UI/WorkshopUIState.cs (StartNew on the sprite pick, OpenFromList, rebuild on Revision, the load report),
  Content/UI/Projects/ (the list, the Project menu), Content/UI/ControlPanels/ProjectButton.cs
