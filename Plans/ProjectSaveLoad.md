# Project save / load (2026-11-14)

Status: APPROVED by the user 2026-11-14 (every open question answered with the recommendation, see "Decisions");
BUILT 2026-11-14 (steps 2-8, commits 7b2bf36..), headless checks pass, NOT tested in-game: step 9's checklist.
"As built" lists where the build differs from the design.
Background: TODOS.md release checklist 1.2 (the user: "the most important"), QA findings "a separate JSON save file
with all the configs to allow the weapon to be reloaded in the mod editor" + "a little import menu to load a current
weapon"; ARCHITECTURE_REVIEW.md section 7 (versioned JSON, blocks by stable key, settings via parameters) and decision 5
(one serializer for save/load and the network; edits as operations later; stable ids). Branch `feature/new-blocks`.

The step: the user saves a weapon project, closes the game, and later reopens it in the workshop (menu or arena) to keep
editing it, exactly as it was.

## What the user sees

**Opening.** The creation menu's root level gets a first card **"My projects"** (active, its own accent colour, art: a
vanilla item icon picked at build time). It opens a **project list** in place, like a leaf opens the sprite list
(breadcrumb "Create > My projects", Back goes up): one 80 px row per saved project, most recently saved first: the
sprite (`SheetPreviewStrip`, from the project's own copy of the sprite), the weapon's name, its class and "Saved
2026-11-14 18:05", and at the right end **Copy** and **Delete** (Delete asks first, in a small confirm popup). Clicking
a row opens the project straight into the workshop window (no sprite or output-folder steps). Empty list: "No saved
projects yet. A project is saved as soon as you change something in the workshop." Same card and list in the arena's
left part.

**Inside the workshop.** A **"Project"** button in the selector row, between the export folder and Export weapon, opens
an anchored menu (`IPopupHost.ShowPopupAt`, like Dropdown):
- a status line: "All changes saved (12 s ago)" / "Not saved yet" / "Couldn't save: <reason>" (wrapped);
- **Save now**, **Save a copy** (a new project "<Name> (copy)", which becomes the open one), **Open another project...**
  (the project list in a popup; the current one is saved first), **New project...** (back to the creation menu; the
  current one is saved first).
A small dot on the button shows the state: none = saved, gold = changes not written yet, red = the last save failed
(hover = the status line).

**When it saves (Q1: autosave).** No "you have unsaved changes" prompts: the open project is written
- 30 s after the last change (`ProjectSession.AutosaveDelaySeconds`), checked every frame by both UI hosts;
- when the user leaves the workshop (Escape in the menu, leaving the arena, `ModSystem.PreSaveAndQuit` in a world),
  opens or starts another project, or clicks Export weapon (export saves first);
- on Save now.
A project the user never changed is never written (no junk projects from just looking at a sprite): "changed" =
its JSON differs from the JSON taken when the workshop window opened. The game closing (Alt+F4) can lose at most the
last 30 s (no exit hook relied on, UNVERIFIED below).

**Name.** The project's name is the weapon's Name (Stats > Item) (Q5); renaming the weapon renames it in the list.
Its folder is named once, at the first save (`GeneratedIdentifiers.ToClassName` of the name, "2", "3"... when taken),
and never renamed after.

**Loading report.** Opening that skipped something shows a `ModalPopup` after the workshop opens: "Opened Starfury,
with 3 changes:" then one wrapped line each ("Skipped the block LaserBlock: this version of the mod doesn't have it.
Its 2 following blocks are now unconnected (Graph view).", "The sprite Star.png was missing: the project's copy is
used.", "Sound file boom.ogg is missing: the Sound Block plays nothing until you choose another."), scrolling when
long, OK closes it. A clean open shows nothing.

## Where files live

`Main.SavePath/ZensWeaponWorkshop/Projects/<Folder>/` (created with the other folders in `ZensLiveWorkshop.Load`):
- `project.json`: the project (below);
- `Files/`: a copy of every user file the project uses (main sprite, Transform and Wave sprites, Sound Block files),
  original file names kept ("-2" when two different files share a name);
- `project.opened.json`: the file as it was when last opened (one backup, so a bad autosave can be undone by hand;
  the corrupt-file error offers it).

Not next to the export (Q2): tModLoader packs every non-source file of a mod folder into the .tmod (only build.txt,
source files, Thumbs.db, top-level dot entries, bin/ and obj/ are skipped: VERIFIED in `ModCompile.IgnoreResource` /
`IgnoreCompletely`), so a project there would ship inside the user's mod with its copied sprites and sounds. The
project remembers the export folder instead.

**User files (Q3).** On save, each referenced file is copied into `Files/` when the copy is missing or differs (SHA-256);
the JSON stores both the copy's relative path and the original absolute path. On open: the original wins when it
still exists (the user may have edited the sprite on purpose; the next save refreshes the copy), else the copy is used
and the report says so; neither = the setting is cleared (block does nothing, as with no file chosen) and reported. A
changed sprite size keeps the cut's columns x rows (`SpriteSheetCut.Create` clamps) and re-clamps the hitbox
(`ProjectileHitbox.ClampTo`). Hashed copies are also what the multiplayer plan uploads later (one file per hash).

## File format (version 1)

Newtonsoft JSON, indented, culture-invariant (the user also runs pt-BR: never `ToString()` a number), UTF-8. Keys are
the code's stable names; enums by member name; colours as `"#RRGGBBAA"`; vectors as `{ "x": , "y": }`.

```json
{
  "format": "ZensLiveWorkshop.Project", "formatVersion": 1, "modVersion": "0.1", "savedAt": "2026-11-14T18:05:00Z",
  "id": "5b0c…(Guid)", "weaponClass": "Melee", "exportFolder": "C:/…/ModSources/MyMod/Content/Items",
  "files": { "f1": { "copy": "Files/Star.png", "original": "C:/…/InputFolder/Melee/Star.png", "sha256": "…" } },
  "items": [ { "id": 1, "stats": { "values": { "Damage": 40, "Name": "Starfury", "Rarity": "Orange" },
                                   "automation": { "Damage": { "rank": 0, "points": [[0, 0.2], [0.25, 0.4], …] } } } } ],
  "projectiles": [ {
    "id": 1, "stats": { "values": { "Lifetime": 10, "SplashRadius": 0 } }, "motion": { "values": { "Gravity": 0.1 } },
    "sprite": { "file": "f1", "sheet": [64, 16], "cut": [4, 1], "frameTicks": 5, "facing": -1.5708,
                "centerOfMass": { "x": 0.5, "y": 0.5 }, "hitbox": [10, 24], "physics": "RigidBody" },
    "graph": {
      "nextId": 12, "nextBundleColor": 2,
      "nodes": [ { "id": 1, "kind": "Event", "event": "Spawn" },
                 { "id": 4, "kind": "Action", "block": "SpeedBlock", "start": 0.5, "duration": 1.0, "color": "#FF0000FF",
                   "settings": { "values": { "Label": "", "Speed": 12 } }, "canvas": { "x": 300, "y": 80 } },
                 { "id": 7, "kind": "Branch", "settings": { "values": { "Condition": "FirstTimesCondition" } },
                   "conditions": { "FirstTimesCondition": { "values": { "Times": 3 } } } } ],
      "links": [ { "id": 9, "from": 1, "pin": 0, "to": 4, "limit": { "values": { "MaxTriggers": 0 } },
                   "repeat": { "values": { "Repeats": true, "EverySeconds": 0.25 } }, "bundle": 3 } ],
      "bundles": [ { "id": 3, "name": "Pulse", "start": 1.5, "color": 1, "repeat": { "values": { … } } } ] } } ],
  "stage": { "playerPosition": "Left", "aim": { "x": 7, "y": 3 }, "autoSwing": false }
}
```

- `items` / `projectiles` are lists with ids from day one (one entry each today), so project tabs, several projectiles
  and the After-death timeline / Spawn projectile children need no migration. The item's projectile is projectile 1.
- A **settings block** (`values` + `automation`) is one `ParameterSet`, written by key in declaration order. Every owner
  goes through it: `WeaponState`, `ProjectileStats`, `MotionSettings`, every block (Label included), flow node,
  Branch condition (all instances, conditions.md's planned format), `TriggerLimit`, `TimelineRepeat`.
- Automation: the 5 points as `[time, level]`, `rank` = the lane's place in the lane list (`AutomationCurve.Order`
  sorted), restored in rank order so the lanes keep their order.
- Order matters and is kept: `nodes` in `_nodes` order (the "#2" names), `links` in `_links` order (run order among
  siblings), `bundles` in order.
- Not saved: run-time and export-time fields (`IsConsumed`, `ExportSpriteIndex`, `ExportSoundSuffix`,
  `ExportClassName`, the mirrored `ActionBlock.TimelineRepeat`: rebuilt by `SyncTimelineRepeats`), the debug toggles
  (Show hitboxes, Show damage area, Dummies can be pushed: per user, not per weapon, Q6), UI state (open panel, picker
  groups, scroll, graph view zoom).

**Versions.** `formatVersion` is an int. `Saving/ProjectMigrations` holds one step per version (a `JObject -> JObject`
edit: rename a key, drop a removed block, split a value), run in order before reading, so the reader only knows the
latest format. A file with a higher version than this mod knows opens **as a copy** (Q4): "Made with a newer Zen's Live
Workshop: opened as a copy, the original is untouched", plus the usual skip report. Rule for the code from now on
(goes into the pattern): never rename a block or condition class, a parameter key or an enum member that shipped
without a migration step.

## Architecture

New folder `Content/Saving/` (no Terraria UI; plain C# + Newtonsoft; namespace `ZensLiveWorkshop.Content.Saving`):

- **`ProjectState`**: everything a project is, as objects: weapon class, export folder, a fresh `WeaponState`,
  `ProjectileStats`, `MotionSettings`, `BehaviorGraph`, the sprite fields of `WorkshopValues`, the stage fields.
  `Capture()` takes them from `WorkshopValues`; `Apply()` puts a loaded state into `WorkshopValues` in one go (assign
  the new objects, `SelectedWeaponClass` last so the class sets the damage type). When the project document replaces
  the statics (decision 5), only these two change.
- **`ProjectWriter` / `ProjectReader`**: `ProjectState` <-> `JObject` (Newtonsoft.Json.Linq). The one serializer: the
  disk writes its string, the network later sends the same JObject (decision 5). Reading never throws on content: each
  section is read on its own, problems go into a **`LoadReport`** (lines for the popup + `Mod.Logger`) and that part
  keeps its default. Only an unreadable file (not JSON, wrong `format`) fails the open, leaving the current project
  untouched.
- **`SettingsCodec`**: a `ParameterSet` <-> `{ values, automation }`, generic over `Parameter.ValueType`: bool, int,
  float, string, enum (name; `OptionParameter.TryConvert` already accepts names), `ChoiceParameter` (its key), and two
  custom types: `ProjectileSprite` (object above, its file as a `files` id) and file paths. Reading uses
  `TrySetValue(key, value, out error)`: an unknown key -> "skipped setting X of <block>"; a refused value -> default +
  report; out-of-range numbers are clamped by the parameter (not reported). No per-block code anywhere.
  - New on `CustomParameter<T>`: `HoldsFilePath` (true for the Sound Block's `File`), so the codec knows a string is a
    user file to copy, not text.
  - New `AutomationCurve.FromPoints(times, levels)`: `MovePoint` clamps each time between its current neighbours, so
    points can't be restored one by one. It normalizes like `MovePoint` (levels 0..1, first/last time 0 and 1,
    times non-decreasing).
- **Registries by key**: blocks by `ModType.Name` (new `ActionBlockLoader.TryCreate(key, out ActionBlock)`: the
  template's `Clone()`, as `CreateFreshInstance`), conditions by `BehaviorCondition.Key` (exists). The runtime `Type`
  int is never saved. When other mods add blocks, save `FullName` (the conditions pattern already says so).
- **`ProjectFiles`**: copy-on-save into `Files/` (SHA-256 via `System.Security.Cryptography`), resolve on load
  (original, else copy, else report). Every write is atomic: write `project.json.tmp`, then
  `File.Move(tmp, path, overwrite: true)` (BCL), so a crash mid-save never leaves half a file.
- **`ProjectLibrary`**: lists `Projects/*/project.json` for the list (reads only the header fields and the sprite file
  id, so a big project doesn't slow the list), Copy (folder copy + new id + "(copy)"), Delete (folder delete).
- **`ProjectSession`** (static, the open project): its folder (null until first saved), the JSON at the last save /
  at opening (`_baseline`), `IsDirty` = `Serialize(Capture()) != _baseline` (computed at most twice a second while
  the workshop is open: a project is a few KB, cheaper and safer than hooking every edit; undo/redo's operations later
  can replace it), `AutosaveIfDue()`, `SaveNow()`, `Open(folder)`, `StartNew()`, `Revision` (an int bumped by
  every Open / StartNew).

**Stable ids (now, for multiplayer later).** `GraphNode.Id`, `GraphLink.Id`, `TimelineBundle.Id`: ints given by the
graph when it adds the object (`BehaviorGraph._nextId`, never reused, saved as `nextId`), events included. A link has
its own id (TODOS "Future plan") even though one-parent-per-node would allow naming it by its target. Ids are not shown
anywhere; replacing a block in place keeps its node id (ReplaceAction swaps `node.Action`), a re-wired link gets a new
one. Nothing reads them yet except the serializer; edit operations ("set Speed on node 4") will.

**Rebuilding the graph.** New `BehaviorGraph.Restore(nodes, links, bundles, nextId, nextBundleColor)` (internal): adds
the nodes with their ids, then the links in saved order with only the structural checks (both ends exist, pin in
range, at most one link into a node, no loop), then checks every link reached from an event with the same rules as
`CanConnect` (event support, Delay/Repeat placement, impact blocks after them) in `LinksInRunOrder`; a link that fails
is dropped (its target and what follows become drafts) and reported. Then bundles (membership by id), then
`SyncTimelineRepeats()` (the bundle wins over a member's saved start and repeat, Plans/Bundles.md). Links aren't
replayed through `Connect` because a chain wired before its parent was connected to an event would fail the "connect
to an event first" rule in saved order. An unknown block or condition key: the node is skipped and its links dropped
(children become drafts), reported.

**Refreshing the UI.** Both hosts' `WorkshopUIState` (menu and arena keep their own) remember the `ProjectSession.Revision`
they built their workshop window for. Opening a project (from either host) = `ProjectState.Apply()`, `Revision++`; the
host it was opened from replaces its window at once (as `LoadWeaponWorkshop` does today: `new WorkshopWindow`, which reads
the statics), the other one does the same when it is next shown. Every panel is built from `WorkshopValues` when
created, so no panel needs its own reload code; open popups (config menus, BundleManager holding the old graph) go with
the old window. The menu previewer restarts with the new window. In the arena, the workshop's projectiles in flight
(`InterpreterProjectile`, `ChildProjectile` of the local player) are killed on open, so none keeps running the old graph.

**Flow changes in `WorkshopUIState`.** Picking a sprite in the creation menu starts a **new project with default
settings** (`ProjectSession.StartNew()`: a fresh `ProjectState`, the chosen class and sprite; today the statics simply
carry over, Q5 part b). Opening a project skips the sprite and output-folder steps. "New project..." shows the creation
menu again (today there is no way back to it from the workshop window).

## Error handling

| Case | What happens |
|---|---|
| Not JSON / not our `format` / unreadable file | Nothing changes; popup "Couldn't open <folder>: the file is damaged (line 12, …)"; offers "Open the backup" when `project.opened.json` exists. |
| Newer `formatVersion` | Opened as a copy (Q4), unknown parts skipped and reported. |
| Unknown block / condition key | Node skipped, its children become drafts, reported. |
| Unknown setting key / refused value | Skipped / default, reported per owner ("Speed Block #2: skipped setting Foo"). |
| Invalid link (rules changed, hand edit) | Dropped, its target becomes a draft, reported. |
| Missing user file | Original, else the project's copy (reported), else cleared (reported). |
| Missing export folder | Kept; reported ("choose another with the export folder button"). |
| Save fails (disk full, access denied) | Status line + red dot "Couldn't save: <reason>", logged; the old file is intact (atomic write); retried at the next autosave. |
| Two hosts / two games on one project | Not handled (last write wins); one game at a time is normal use. |

## tModLoader / Terraria APIs

| API | Status | What was checked |
|---|---|---|
| Newtonsoft.Json 13.0.3 (`JObject`, `JsonConvert`, `JsonTextWriter`) | VERIFIED available | `Libraries/Newtonsoft.Json/13.0.3` in the install, a dependency in `tModLoader.deps.json`; in-game build references every Libraries dll (`ModCompile.GetTerrariaReferences`), `dotnet build` through tMLMod.targets' `Libraries/**/*.dll`; tModLoader itself uses it (`ConfigManager`: `JsonConvert.PopulateObject` / `SerializeObject`); ExampleMod uses `Newtonsoft.Json.Linq` (ExampleFlask). Not yet compiled in this mod: step 2 checks. |
| float round-trip text (`new JValue(float)`) | VERIFIED (headless) | Probe against the shipped dll: the `JValue(Single)` ctor exists and writes "0.1", "12.0", "-1.5707964", "1E-07" under pt-BR; the round-trip harness gives byte-identical files in en-US and pt-BR. |
| `Main.SavePath` | VERIFIED | Repo code (`ZensLiveWorkshop.SetupProductionDataFolders`, `WeaponCompiler.InputFolder`). |
| `Mod.Version` (for `modVersion`) | VERIFIED | `public virtual Version Version => File.Version;` in tModLoader's `Mod.cs` (ModSources/TmodRepo). |
| `ModSystem.PreSaveAndQuit` (save when leaving a world) | VERIFIED exists | `ModSystem.cs` line 272 (TmodRepo). Its timing against SubworldLibrary's switch doesn't matter: the save only writes the project's own files (ProjectSaveSystem). |
| A hook when the game closes | UNVERIFIED, not relied on | none found in tModLoader's patches; the 30 s autosave bounds the loss. `Mod.Unload` also flushes (runs on Build + Reload; whether it runs on closing the game is unknown, harmless either way). |
| Packing of non-source files in a mod folder | VERIFIED | `ModCompile.IgnoreResource` / `IgnoreCompletely` (TmodRepo source; the installed 2026.9 may differ slightly). |
| `Projectile.Kill()` on in-flight projectiles, `foreach (Projectile p in Main.ActiveProjectiles)` | VERIFIED in source | Kill: repo (ChildProjectile, RealProjectileFacade); `Main.ActiveProjectiles`: ExampleMod (DamageOverTimeGlobalNPC, ExampleInfoDisplay); collected first, then killed. Not run in-game yet. |
| `FontAssets.DeathText` (large UIText's font, to fit card labels) | VERIFIED in source | tModLoader's UIAutoScaleTextTextPanel measures large text with it. |
| `UIList.ManualSortMethod` (StackPanel keeps insertion order) | VERIFIED in source | tModLoader's UIList.TML.cs docs and its mod config lists (`ManualSortMethod = (list) => { }`). |
| `IPopupHost.ShowPopupAt`, `ModalPopup`, `SheetPreviewStrip`, `SelectionCardGrid`, `LabeledButton.WidthFor` | VERIFIED / DRAFT per their patterns | repo widgets, patterns ui-dropdown (VERIFIED), ui-modal-popup, ui-selection-cards (DRAFT) |
| `System.IO` (`File.Move(…, overwrite)`, `Directory`), `System.Security.Cryptography.SHA256`, `Guid` | .NET 8 BCL | not tModLoader APIs |

## Patterns

- New `project-save-load.md` (DRAFT) + SKILL.md row: the format, the settings codec (what a new parameter type needs),
  ids, `Restore`, migrations and the never-rename rule, user files, `ProjectState.Capture/Apply`, the round-trip check;
  "Common mistakes": `ToString()` on numbers, reading by index instead of key, saving `Type`, forgetting `rank`.
- Updated: `parameters.md` (every value is saved by key; `HoldsFilePath`; a new CustomParameter type needs a codec),
  `behavior-graph.md` (ids, `Restore`, node/link order is saved), `automation-tracks.md` (`FromPoints`, rank),
  `timeline-bundles.md` ("Save/load later" becomes as built), `conditions.md` (the format as built),
  `action-blocks.md` (a block's non-parameter fields are saved only if listed: start, duration, colour),
  `ui-selection-cards.md` (a card that runs an action instead of a leaf class), `in-game-ui.md` (both hosts rebuild
  on `Revision`).

## Room check (to redo with the real numbers while building)

- **Selector row** (WorkshopWindow width): today 3 tabs x 110 + Export 130 + 4 gaps x 10 = 500 px fixed, the folder
  button gets the rest up to 260. Adding "Project" (`LabeledButton.WidthFor("Project", 0.9)` ~ 70 + dot) + a gap
  = ~580 fixed. 1920x1080: menu window ~1700 px, arena left part 960 - 20 margin - padding ~ 916: folder gets its 260
  in both. The folder keeps at least 120 px down to a window ~700 px wide (arena at screen width ~1500); below that it
  shortens its text (it already cuts with "...", full path on hover). Measure with `WidthFor` in the build.
- **Project menu**: width = the widest of its 4 labels via `WidthFor` (~190 px) and the status line wrapped to it;
  height = `StackPanel.ContentHeight`. Anchored under the button, inside the window in both hosts.
- **Project list row** (80 px, `SpriteFileRow`'s height): name column 180 (name via `TextShortener`, class + date
  at 0.6 scale ~110 px), divider, sprite strip filling, Copy + Delete via `WidthFor` (~60 + ~70) + gaps: ~420 px plus
  the strip; the arena at 1280x720 (~596 px) still leaves the strip ~170 px. The list scrolls (`UIList`).
- **"My projects" card**: a 5th card at the root; `SelectionCardGrid` picks the columns, cells >= 140 x 140, scrolls.
- **Report / confirm popups**: wrapped lines in a `StackPanel` with `EnableScrolling()`, max height = the host's
  room, OK / Cancel via `WidthFor`.

## Decisions (the user, 2026-11-14: the recommendation on every question)

1. Autosave + Save now, no dialogs. 2. Projects only in the Projects folder. 3. User files copied in, the original
wins while it exists. 4. A file from a newer mod version opens as a copy. 5. (a) The project name is the weapon's Name;
(b) picking a sprite starts a fresh project with default settings. 6. The stage setup is saved with the project, the
debug toggles stay per user and unsaved.

## Open questions (answered, kept for the reasoning)

1. **Saving:** autosave (30 s after a change, plus on leave / open / new / export) with a "Save now" button and no
   prompts, **or** manual Save with an "unsaved changes" prompt? *Recommend autosave*: no lost work, no dialogs, and it
   fits the "fewer loops" goal; the `project.opened.json` backup and "Save a copy" cover experiments.
2. **Where:** `ZensWeaponWorkshop/Projects` only, **or** also a copy beside the exported weapon? *Recommend Projects
   only*: a copy in the mod folder is packed into the user's .tmod (VERIFIED), with its sprite and sound copies.
3. **User files:** copy them into the project (recommended); and when the original still exists but changed since the
   save, *recommend the original wins* (the user edited their sprite on purpose), the copy only when it is gone.
4. **A file from a newer mod version:** *recommend opening it as a copy* (the original stays intact for the newer
   version), rather than opening it in place and losing its unknown parts at the next autosave.
5. **Name and new projects:** (a) the project's name is the weapon's Name, no separate field (*recommended*);
   (b) picking a sprite in the creation menu starts a fresh project with default settings (*recommended*; today the
   previous weapon's settings carry over, which a project list makes confusing).
6. **Stage and debug settings:** save the stage setup (player position, aim angle, auto-swing) with the project, keep
   the debug toggles (hitboxes, damage area, pushable dummies) per user and unsaved? *Recommend yes, as described.*

## Build order

1. This file (review; answers recorded under "Decisions").
2. Model, no behaviour change: ids on nodes / links / bundles (`_nextId`), `AutomationCurve.FromPoints`,
   `ActionBlockLoader.TryCreate(key)`, `CustomParameter.HoldsFilePath`, `BehaviorGraph.Restore`. gencheck: exports
   byte-identical. First Newtonsoft `using` compiles (dotnet build + in-game Build + Reload).
3. `Saving/`: `ProjectState` (Capture / Apply), `SettingsCodec`, `ProjectWriter` / `ProjectReader`, `LoadReport`,
   `ProjectMigrations` (empty v1). Headless harness (scratchpad): a graph with every block, flow node, condition,
   bundle, automation lane and a Transform/Sound/Wave file; save -> load -> save byte-identical (en-US and pt-BR), and
   the generated code before and after the round trip byte-identical.
4. `ProjectFiles` (copy, hash, resolve) + `ProjectLibrary` (list, copy, delete) + atomic writes; the Projects folder in
   `SetupProductionDataFolders`.
5. `ProjectSession` (dirty by JSON compare, autosave, save on leave / export / PreSaveAndQuit) + `Revision`; both
   `WorkshopUIState`s rebuild on it; `StartNew` from the sprite pick; arena projectiles killed on open.
6. UI: "My projects" card + `ProjectPickerWindow` / `ProjectFileRow` (rows, Copy, Delete confirm); the "Project"
   button, its menu and status dot; the load report popup. Room check with real numbers.
7. Errors: hand-broken files (not JSON, unknown block, unknown key, bad link, missing sprite / sound, newer version,
   missing export folder, read-only folder) each give the table's result.
8. Docs: pattern `project-save-load.md` (DRAFT) + SKILL.md row, the pattern updates above, CLAUDE.md (`Content/Saving/`),
   TODOS.md (1.2 done; "RuntimeItem remembers its project" note).
9. In-game test (below).

**Test in-game:** change a weapon in the menu workshop (stats, motion, sprite cut + hitbox, blocks on the timeline and
strips with labels, colours, a repeat, a bundle, two automation lanes, a Branch in the graph view with a moved node, a
Transform and a Sound file), wait 30 s: the dot clears and the folder appears in `ZensWeaponWorkshop/Projects`. Close
the game, reopen, "My projects": the row shows the sprite and name; open it: everything as left, lanes in order,
graph positions kept, export identical to before. Same from the arena. Rename the sprite file in the input folder,
reopen: it opens with the copy and says so. Put an unknown block key in the JSON by hand: it opens, reports it,
its children are drafts. Break the JSON: the current project stays, the error offers the backup.

## As built (2026-11-14)

- Autosave: 30 s after the FIRST unsaved change (not after the last one: a user tweaking for minutes still gets saves).
- Folder names: `GeneratedIdentifiers.ToClassName(name)` ("StarFury", "StarFury2"...); a copy is "Star Fury copy" in
  "StarFuryCopy" (the weapon Name allows no brackets).
- "Changed" is measured from when the workshop window shows the project (`ProjectSession.WorkshopOpened`), because
  building the window can create the graph's event nodes on first use and a new project's export folder is chosen
  just before it. A backup-open is the exception: it is written again at the next autosave.
- A file from a newer version opens as a copy with no folder: it is written only after a change, like a new project.
- Deleting the open project's folder from the list: the project goes on unsaved and gets a new folder only after a
  change (`ProjectSession.ForgetFolder`).
- The missing export folder is reported on open (the table's row).
- Not in the design: `StackPanel` keeps insertion order for any number of children (`ManualSortMethod`); selection
  card labels shrink to fit their card (`TextShortener.LargeWidth`); `WeaponCompiler.WorkshopFolder` /
  `InputFolderName` replace two copies of the folder names; `WorkshopValues.DefaultShootingAngle`.
- Room check: the UI sizes itself from its text at run time (`LabeledButton.WidthFor`, `TextShortener.Width`,
  `LargeWidth`), which needs the game's fonts: the numbers below are estimates from the ui-text-fit pattern's ~7 px
  per character at 0.8 (MouseText), to confirm in-game. Selector row: 3 tabs x 110 + Project (WidthFor("Project", 0.9)
  + 12 px for the square, ~83) + Export 130 + 5 gaps x 10 = ~593 px fixed; the folder button gets the rest up to 260.
  1920x1080: menu window ~1700 px wide (folder 260), arena ~916 px (folder 260). The folder keeps 120 px down to a
  window ~713 px wide (arena at a screen ~1510 px wide); at 1280x720 the arena window is ~596 px and the folder text is
  cut to "..." (full path on hover; it had ~96 px before). Project menu: ~225 x 168 px. Project row: 200 + 10 + strip +
  Copy (~44) + Delete (~58) + 4 gaps x 8 = ~344 px + the strip (~200 px at 1280x720 arena, ~520 at 1920). Message
  popups: 460 x 220 px (the narrowest host, the arena at 1280x720, is ~570 px wide); the load report: 60 % x 50 % of
  the workshop window, its lines scroll.

## Status / what's left

- [x] 1. Plan file (2026-11-14), approved 2026-11-14 (Decisions).
- [x] 2. Model: ids (GraphNode / GraphLink / TimelineBundle.Id, BehaviorGraph.NextId / NextBundleColor), AutomationCurve.FromPoints, ActionBlock.Key + ActionBlockLoader.TryCreate, CustomParameter.HoldsFilePath (Sound File), BranchNode.ConditionInstances, BehaviorGraph.Restore; gencheck byte-identical (2026-11-14).
- [x] 3. Serializer (Content/Saving: ProjectKeys, ProjectState, ProjectJson, SettingsCodec, SpriteCodec, ProjectWriter, ProjectReader, ReadContext, LoadReport, ProjectMigrations, FileIdTable / FileResolver) + round-trip harness (scratchpad sl/roundtrip): save -> load -> save byte-identical, empty report, generated code identical after Apply, en-US and pt-BR give the same file (2026-11-14).
- [x] 4. Files + library + atomic writes: ProjectFiles (Resolve, Store with SHA-256 and "-2" names, unreferenced copies deleted, WriteAtomically, PNG header size), ProjectLibrary (List, NewFolderFor, CopyName, TryCopy, TryDelete), the Projects folder on mod load, WeaponCompiler.WorkshopFolder (2026-11-14). ProjectSession written (step 5 wires it).
- [x] 5. Session wired: StartNew on the sprite pick (WorkshopUIState.LoadWeaponWorkshop), OpenProject / StartNewProject, both hosts rebuild their window (and the arena strip) on ProjectSession.Revision, ProjectSession.Update ticks while a window is shown, SaveIfChanged on Escape (menu), leaving the arena, PreSaveAndQuit (ProjectSaveSystem), Export and Mod.Unload; WorkshopProjectiles.KillLocalPlayers on open / new (2026-11-14).
- [x] 6. UI: "My projects" card (CreationCategory.OpensProjects, label fitted to the card: TextShortener.LargeWidth), UI/Projects (ProjectPickerWindow, ProjectFileRow, ProjectPickerPopup, ProjectMenu + ProjectStatusText), ControlPanels/ProjectButton (state square, hover), Components/MessagePopup (report, errors, delete confirm); StackPanel keeps insertion order (ManualSortMethod); room check in the final report (2026-11-14).
- [x] 7. Error cases, headless (scratchpad sl/roundtrip, "errors"): not JSON / other format / no version refused; unknown block, unknown flow node (its follower a draft), unknown setting, refused value, invalid link, damaged lane, newer version, missing export folder, moved sprite (copy used, original kept on the next save), sprite gone with its copy, resized sprite, same-name files, library list / copy / delete / outside-root refusal / damaged row; session: open + backup, change noticed, SaveIfChanged, autosave after the delay, Save a copy, damaged file refused + open the backup, a new project written only after a change. 39 checks, en-US and pt-BR (2026-11-14). Read-only folders not tested.
- [x] 8. Docs: pattern project-save-load.md (DRAFT) + SKILL.md row; parameters, behavior-graph, automation-tracks,
  timeline-bundles, conditions, action-blocks, ui-selection-cards, in-game-ui, ui-group-box updated; CLAUDE.md
  (Content/Saving, UI/Projects, MessagePopup, ProjectButton, OpensProjects), TODOS.md 1.2 (2026-11-14).
- [ ] 9. In-game test by the user.
