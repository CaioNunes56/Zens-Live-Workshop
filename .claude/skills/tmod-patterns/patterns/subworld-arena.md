# Pattern: A SubworldLibrary subworld (the workshop arena): dependency, declaring it, own gen passes, enter/leave, spawn, light

Status: VERIFIED
Tested in-game 2026-11-08 by the user (singleplayer, tML 2026.9 + SubworldLibrary 2.2.3.3): `/zlw arena` / `/zlw leave`, the generated arena: all work. Main-menu entry and multiplayer subservers: still untested (not built).

Verified on: NOT tested in-game. Written 2026-11-08 (in-world spike step 3a) against SubworldLibrary 2.2.3.3 (built for
tML 2025.9; the user runs tML 2026.9 and it loads), compiles on TML_2026_09 with no new warnings. What IS verified:
- Every SubworldLibrary member used and every flag's meaning, read in its IL with Mono.Cecil (the DLL extracted from the
  installed .tmod; see "Why it works", method names + IL offsets given).
- The player-spawn path and the spawn-rate hook in tModLoader's IL / NPC.cs.patch; tile/GenPass members in tModLoader.dll.
- How tModLoader resolves a mod reference for compilation (TmodRepo `Core/ModCompile.cs`, `Core/BuildProperties.cs`,
  tMLMod.targets).
- NOT verified: anything in-game (generation result, framing of slopes/half blocks, lighting look, entering/leaving,
  inventory surviving), multiplayer (subservers), and whether SubworldLibrary's IL edits all still apply on tML 2026.9
  (a failed edit only logs `FAILED:` in client.log).

## Use when
- A dedicated world the player enters from any world and leaves again, generated only by our own passes (normal worlds
  untouched): the workshop arena (`WorkshopArena`), later other test worlds (boss arena, biome previews).
- Building terrain tile by tile in a gen pass (blocks, slopes, half blocks, platforms, water).
- Code that must behave differently inside a subworld (`SubworldSystem.IsActive<T>()`), e.g. no enemy spawns.

## Don't use when
- Adding structures to normal worlds: `ModSystem.ModifyWorldGenTasks` + a GenPass (ExampleMod `RubbleWorldGen`,
  `ExampleOreSystem`); a subworld's `Tasks` never run in normal worlds.
- Entering from the main-menu workshop: not possible directly (see "Entering from the main menu").

## Code
```csharp
// build.txt: strong reference (the mod won't load without it; also orders our load after it)
modReferences = SubworldLibrary@2.2.3.3      // @ = minimum version, same major (ModOrganizer dependency check)
buildIgnore = lib\*                          // the dll copy below must not be packed into our .tmod

// ZensLiveWorkshop.csproj: only for `dotnet build` (the in-game build finds the .tmod by itself)
<Reference Include="SubworldLibrary">
    <HintPath>lib\SubworldLibrary.dll</HintPath>   <!-- extracted from the installed .tmod; keep it at that version -->
    <Private>false</Private>
</Reference>

// Content/World/WorkshopArena.cs (namespace ZensLiveWorkshop.Content.World)
public class WorkshopArena : Subworld                    // a ModType: autoloaded, id = FullName "ZensLiveWorkshop/WorkshopArena"
{
    private readonly List<GenPass> _tasks = [new ArenaGenPass()];   // SubworldLibrary reads Tasks several times: one list
    public override int Width => ArenaLayout.WorldWidth;            // abstract
    public override int Height => ArenaLayout.WorldHeight;          // abstract
    public override List<GenPass> Tasks => _tasks;                  // abstract: ONLY these passes run
    public override bool ShouldSave => false;                       // fresh every entry, never written to disk
    public override bool NoPlayerSaving => false;                   // the player is saved as usual
    public override bool GetLight(Tile tile, int x, int y, ref FastRandom rand, ref Vector3 color)
    {
        // 2026-11-11: open tiles only (white on every tile, solid included, = no shading at all). Solid blocks: false =
        // vanilla's light for them (none, or a torch/glowing block), so the light spreads in and fades: shaded terrain.
        if (tile.HasTile && !tile.IsActuated && Main.tileSolid[tile.TileType] && !Main.tileSolidTop[tile.TileType]) return false;
        color = ArenaLayout.FullLight;   // Vector3.One
        return true;                     // true = skip vanilla's light for this tile
    }
}
// Localization: Mods.ZensLiveWorkshop.Subworlds.WorkshopArena.DisplayName (LocalizationCategory "Subworlds";
// becomes Main.worldName in the arena).

// Content/World/ArenaGenPass.cs
public class ArenaGenPass : GenPass
{
    public ArenaGenPass() : base("Workshop Arena", 1d) { }
    protected override void ApplyPass(GenerationProgress progress, GameConfiguration configuration)
    {
        progress.Message = "Building the workshop arena";
        Main.worldSurface = ArenaLayout.SurfaceLayerY;   // overrides SubworldLibrary's 30% of the height
        Main.rockLayer = ArenaLayout.RockLayerY;
        // ... tiles (below) ...
        Main.spawnTileX = ArenaLayout.StageCenterX;      // the floor tile the player stands on, centred
        Main.spawnTileY = ArenaLayout.FloorTopY;
        WorldGen.EveryTileFrame();                       // frame everything once at the end
    }
    static void SetBlock(int x, int y, ushort type, SlopeType slope, bool halfBlock = false)
    {
        Tile tile = Main.tile[x, y];          // Tile is a handle: setters write the world's data
        tile.HasTile = true;
        tile.TileType = type;                 // ref ushort property
        tile.Slope = slope;                   // SlopeDownRight = bottom+right solid (◢), SlopeDownLeft ◣, SlopeUpRight ◥, SlopeUpLeft ◤
        tile.IsHalfBlock = halfBlock;
    }
    // water: tile.ClearTile(); tile.LiquidType = LiquidID.Water; tile.LiquidAmount = byte.MaxValue;
}

// Enter / leave (Content/Commands/WorkshopCommand.cs, CommandType.Chat = runs on the machine that typed it)
if (SubworldSystem.IsActive<WorkshopArena>()) { /* already there */ }
else if (!SubworldSystem.Enter<WorkshopArena>()) { /* false: another world switch is running */ }
if (SubworldSystem.IsActive<WorkshopArena>()) SubworldSystem.Exit();   // back to the main world

// Only inside the arena (Content/World/ArenaSpawnBlocker.cs : GlobalNPC)
public override void EditSpawnRate(Player player, ref int spawnRate, ref int maxSpawns)
{
    if (SubworldSystem.IsActive<WorkshopArena>())
        maxSpawns = ArenaLayout.MaxNaturalSpawns;   // 0: SpawnNPC needs nearbyActiveNPCs < maxSpawns
}
```

## Why it works / undocumented details
All SubworldLibrary references: `SubworldLibrary.dll` 2.2.3.3 IL (type::method IL_offset).

**Compiling against another mod**
- In-game Build + Reload: `ModCompile.CompileMod` -> `FindReferencedMods` (`ModOrganizer.FindMods`: subscribed Workshop
  mods + Mods folder) writes each referenced mod's assembly (`modFile.GetModAssembly()`) into `compile_temp` and adds it
  to Roslyn's references. Nothing to configure besides build.txt.
- `dotnet build`: tMLMod.targets only references tModLoader.dll + Libraries; then runs `tModLoader -build -eac <our dll>`,
  which takes our compiled dll as is (`BuildMod`: `-eac` path, no compile, no reference lookup) and packs the folder.
  So the csproj needs its own `<Reference>`: a copy of the dll in `lib/`. `PackageMod` packs every file not ignored,
  hence `buildIgnore = lib\*` (`BuildProperties.FitsMask`: `*` = any characters, matched on the path relative to the mod).
- At load, a strong reference must be enabled (`ModOrganizer` checks `dep.target` version: lower or other major = error)
  and is added to `sortAfter` (`BuildProperties.ReadBuildFile`), so SubworldLibrary loads first.

**Declaring**: `Subworld` is an abstract ModType (`Register` adds it to `SubworldSystem.subworlds`); abstract: `Width`,
`Height`, `Tasks`. `FileName` = `"{Mod.Name}_{Name}"` (not virtual). `DisplayName` = `GetLocalization("DisplayName",
PrettyPrintName)`, category "Subworlds".

**Defaults** (getter IL): `ReturnDestination` -1, `ShouldSave` false, `NoPlayerSaving` false, `NormalUpdates` false,
`ManualAudioUpdates` false, `Config` null, `GetGravity` 1, `GetLight` false, `ChangeAudio` false.

**Enter** (`SubworldSystem.Enter<T>()` / `Enter(string FullName)`): returns false if `current != cache` (a switch is
running), else `BeginEntering(index)` and true. `BeginEntering`: on a server (netMode 2) does nothing; on a client
(netMode 1) sends a packet (the server moves that player to the subworld's subserver); singleplayer: if coming from the
main world (`current == null`) remembers `main = Main.ActiveWorldFileData`, sets `current`, `Main.menuMode = 10`,
`Main.gameMenu = true`, and runs `ExitWorldCallBack(index)` on a Task.
`cache = current` is set when the player has entered the new world (`OnEnterWorld` IL_002d), so `IsActive<T>()`
(`current?.GetType() == typeof(T)`) is already true during the loading screen.

**ExitWorldCallBack** (singleplayer): `cache.CopySubworldData(); cache.OnExit();` (leaving a subworld), main world data
copied, `current.OnEnter()` + `hideUnderworld = true` (entering one), then `Player.SavePlayer(ActivePlayerFileData)`,
`WorldFile.SaveWorld()` (of the world being left), `SystemLoader.OnWorldUnload()`; then, leaving a subworld with
`NoPlayerSaving`, the player is re-read from its file (`Player.GetFileData(path).SetAsActive()`, IL_011f..0159); then
`LoadWorld()`.

**LoadWorld**: entering a subworld with `ShouldSave` false skips `TryLoadWorldFile` (IL_006e..0078) so
`LoadSubworld` always generates; with true it loads `CurrentPath` first and generates only if that fails. Then
`current.OnLoad()`, map load, and `Main.QueueMainThreadAction(SpawnPlayer)`.

**LoadSubworld** (generation, in this order): `Main.worldName = DisplayName.Value`; a new `WorldFileData`
(new Guid); `maxTilesX/Y = Width/Height`; **`spawnTileX/Y = maxTiles/2`**; `WorldGen.setWorldSize(); clearWorld()`;
`worldSurface = 0.3 * maxTilesY`, `rockLayer = 0.5 * maxTilesY`, `GenVars.waterLine = maxTilesY`;
`ReadCopiedMainWorldData()`; then each pass of `Tasks`: `genRand`/`Main.rand` seeded, `GenerationProgress.Start(Weight)`,
`pass.Apply(progress, Config?.GetPassConfiguration(Name))`, `End()`; then `SaveWorld` only if `ShouldSave`;
`SystemLoader.OnWorldLoad()`. So a pass may override spawn and layer values; `WorldGen.gen` is true meanwhile.

**SpawnPlayer**: `Main.LocalPlayer.Spawn(PlayerSpawnContext.SpawningIntoWorld)`, then `WorldFile.SetOngoingToTemps()`
(**restores the main world's time, moon, rain, party from the cached temps**: setting `Main.dayTime`/`time` in a gen
pass or OnLoad is overwritten), `Main.gameMenu = false`. `Player.Spawn` (tModLoader IL): no valid bed for this world ->
`Spawn_SetPositionAtWorldSpawn`: if the 3x3 tiles at x-1..x+1, y-3..y-1 have no solid (non-platform) tile and no liquid,
descend from `spawnTileY` (up to 50 rows) to the first solid tile, then `position = (x*16 + 8 - width/2, y*16 - height)`:
feet on top of tile (spawnTileX, spawnTileY). Otherwise it searches upwards / force-clears the area.

**Exit**: `if (current != null && current == cache) BeginEntering(current.ReturnDestination)`; -1 = `current = null` =
back to `main` (`LoadWorld` uses `main.Path`); `int.MinValue` = to the main menu; another index = that subworld.

**Saving edits** (`SubworldLibrary.Load` IL edits, `<>c__DisplayClass2_0`): `WorldFile.SaveWorld(bool, bool)` starts
with `if (cache != null && !cache.ShouldSave) return;` (b__7). `Player.SavePlayer`: skips `InternalSaveMap` while in a
non-saving subworld, and skips the file write (from `Main.ServerSideCharacter` to `FileUtilities.ProtectedInvoke`) while
in a `NoPlayerSaving` subworld (b__6).

**NormalUpdates = false** (b__1, b__2, b__5): in a subworld, the block between `SystemLoader.PreUpdateTime` and
`PostUpdateTime` in `Main.DoUpdateInWorld` (i.e. `Main.UpdateTime`) is skipped: time stands still. Before
`WorldGen.UpdateWorld_Inner`: `current.Update()`, and `UpdateWorld_Inner` is skipped. That method runs
`Wiring.UpdateMech`, `TileEntity.UpdateStart/Update/UpdateEnd`, `Liquid.UpdateLiquid` and the random tile updates: none
of them run (static water, no growth, **no tile entities: Target Dummies wouldn't work**). `NPC.SpawnNPC` (DoUpdateInWorld
IL_0144), players, NPCs and projectiles are outside those blocks and update normally.

**GetLight** (b__52 on `TileLightScanner.GetTileLight(int x, int y, out Vector3 outputColor)`): after
`outputColor = Vector3.Zero; Tile tile = Main.tile[x, y]; FastRandom rand = _random.WithModifier(x, y);` it inserts
`if (current != null && current.GetLight(tile, x, y, ref rand, ref outputColor)) return;`. The returned colour is that
tile's light source; white everywhere = fully lit.

**Tiles**: `Tile` members (tModLoader.dll): `HasTile`, `TileType` (ref), `Slope` (`SlopeType`), `IsHalfBlock`,
`LiquidAmount` (ref byte), `LiquidType`, `ClearTile()`, `ClearEverything()`. SlopeType meanings: tModLoader.xml docs
("Only the bottom and right sides are solid" = SlopeDownRight, ...). `WorldGen.EveryTileFrame()` = `TileFrame` +
`WallFrame` on every tile with `noLiquidCheck`/`noTileActions` set. `WorldGen.PlaceTile` would frame (SquareTileFrame)
and can fail/play effects; writing tiles directly + one EveryTileFrame is simpler for a fixed layout. Platforms: frame
row 0 = wooden style (UNVERIFIED in-game).

**Entering from the main menu** (not built): `ExitWorldCallBack` always calls
`Main.ActivePlayerFileData.StopPlayTimer()` + `SavePlayer` and, when not leaving a subworld, `WorldFile.SaveWorld()` of
`Main.ActiveWorldFileData`; `Exit` needs `main` (the world file remembered at entry). From the menu there's no loaded
player or world: an NRE at best, at worst SaveWorld writing an empty world over the last selected world file. What it
would take: pick a player (sets `Main.ActivePlayerFileData`), load a real "host" world the normal way (vanilla
`WorldGen.playWorld` flow: UNVERIFIED), and call `SubworldSystem.Enter<WorkshopArena>()` once in it (e.g. a
ModPlayer.OnEnterWorld with a pending flag: UNVERIFIED). Leaving would then return to that host world.

## Multiplayer (not built; decision 5)
- Each player enters on their own: a client's `Enter` only sends a packet; the server moves that player
  (`MovePlayerToSubworld` / `MovePlayerToSubserver`). Subworlds run as **separate server processes** (`StartSubserver`).
- A subserver has its own statics: the workshop project (`WorkshopProject.Current`) must be synced to it too (and to
  every client joining it), or the weapon shoots the default projectile there. Data can be passed with
  `SubworldSystem.SendToSubserver` / `SendToMainServer` and `CopyWorldData`/`ReadCopiedWorldData` (UNVERIFIED usage).
- `ArenaSpawnBlocker` runs where NPCs spawn (the subserver); `IsActive` there: UNVERIFIED.

## Common mistakes (compile but fail in-game)
- Adding the arena's passes through `ModSystem.ModifyWorldGenTasks`: they would run in every new normal world.
- Calling `SubworldSystem.Enter` from the main menu (see above): it saves player/world objects that aren't loaded.
- Setting `Main.dayTime`/`time` in the gen pass: `SpawnPlayer` restores the main world's time afterwards.
- `NoPlayerSaving = true` for a test arena: anything picked up there (e.g. `/zlw item`) is lost when leaving, because
  the player is re-read from disk.
- Expecting tile entities (Target Dummy), wiring or flowing liquid with `NormalUpdates = false`.
- Building `Tasks` as `=> new List<GenPass> { ... }`: works, but SubworldLibrary calls the getter per pass; keep one list.
- Forgetting `buildIgnore = lib\*`: the dll copy gets packed into the .tmod.
- `dotnet build` passing while the in-game build fails (or the reverse) when `lib/SubworldLibrary.dll` and the installed
  SubworldLibrary differ in API: update the lib copy when SubworldLibrary updates.
- SubworldLibrary must be enabled in the Mods menu; building our mod doesn't enable dependencies (ModCompile TODO).

## Real examples in this repo
- Content/World/WorkshopArena.cs (`IsPlayerInside` = `!Main.gameMenu && SubworldSystem.IsActive<WorkshopArena>()`, the
  one check stage mode keys on), ArenaGenPass.cs, ArenaLayout.cs, ArenaSpawnBlocker.cs; stage mode on top of it:
  StagePlayer.cs, StageCamera.cs (pattern `stage-lock-camera.md`)
- Content/Commands/WorkshopCommand.cs (`/zlw arena`, `/zlw leave`)
- build.txt, ZensLiveWorkshop.csproj, lib/SubworldLibrary.dll
