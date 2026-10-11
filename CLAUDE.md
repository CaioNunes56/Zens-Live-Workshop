# Zen's Live Workshop

tModLoader framework mod with a **live simulation previewer**: modders design weapons and
projectile behaviour in an in-game UI, preview it instantly, and export generated C# mod code.
Goal: remove the edit, rebuild, reload, test loop.

## Architecture

- `ZensLiveWorkshop.cs`: Mod entry. Creates `Main.SavePath/ZensWeaponWorkshop/{GeneratedWeapons,InputFolder}/<class>` folders.
- `Content/Menu/`: `MenuManager` (ModSystem that hosts the UI), `WorkshopUIState`, windows (class selection, file explorer, workshop window).
- `Content/LogicElements/ActionBlock/`: `ActionBlock` (custom `ModTexturedType`), `InstantActionBlock` / `TimedActionBlock`. Concrete blocks live in `MyActionBlocks/`. Each block implements `ExecuteBehavior(SimulatorProjectile)` for the previewer **and** `ToString()` to emit the equivalent generated code.
- `Content/DataControl/`: `ActionBlockLoader` (block registry, textures, factory `CreateFreshInstance`), `WeaponCompiler` (code generation), `WorkshopValues` (shared static state), `UIManager` (widget factory), `TmodConstants`.
- `Content/Widgets/PlayerPreview/`: `PlayerPreviewer` (simulation and drawing, `SimulatorProjectile`, fixed 1/60 timestep).
- `Content/UIComponents/`: reusable UI (sliders, timeline, StackPanel/Row with `IDynamic` horizontal/vertical layout).

## Rules

- **Use the `tmod-patterns` skill before writing tModLoader code.** Never invent tModLoader APIs. If no verified pattern exists, say so and ask.
- For design or coding work on this mod, prefer the `tmod-expert` subagent.
- Previewer behaviour and generated code must stay in sync: any change to a block's `ExecuteBehavior` needs the matching change in its `ToString()` output.
- No new magic numbers: put constants in a central place (see TODOS.txt "before 1st release").
- Build: `dotnet build ZensLiveWorkshop.csproj` (a hook runs this after every .cs edit). There are two .csproj files; `ZensLiveWorkshop.csproj` is the one in the .sln.
- Roadmap: TODOS.md, TODOS.txt.
