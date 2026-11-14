# Pattern: a UIState shown inside a world (interface layer)

Status: VERIFIED
Tested in-game 2026-11-08 by the user (singleplayer, tML 2026.9): `/zlw ui` open/close, Escape, clicks not swinging the weapon, the previewer player drawn correctly, edits applying on the next shot, the arena opening it on entry and closing it on exit: all work. Multiplayer: untested.
Correction 2026-11-11: "clicks not swinging" could not have come from `mouseInterface` then (the `IsVisible` fact below
was found later: the hosts never set it); the `IsVisible = true` fix is NOT yet tested in-game.

Earlier: member names (`ModSystem.UpdateUI`, `ModSystem.ModifyInterfaceLayers`,
`LegacyGameInterfaceLayer`, `InterfaceScaleType`, `UserInterface.IsElementUnderMouse`, `Player.mouseInterface`,
`Main.oldKeyState`, the `"Vanilla: Mouse Text"` layer name) found in tModLoader.dll (installed build, 2026-11-08), not their
signatures; the shape is ExampleMod's UI system.

## Use when
Showing one of this mod's `UIState`s while a world is loaded (the workshop UI in a world / the arena). The main menu
has its own host (`WorkshopMenuSystem`, an `On_Main.DrawMenu` detour): in-world UI goes through interface layers instead.

## Don't use when
- The main menu: `Main.gameMenu` is true there and interface layers aren't drawn; use `WorkshopMenuSystem`.
- Dedicated server: no UI (`Main.dedServ`: create nothing).

## Code
```csharp
public class <HostSystem> : ModSystem
{
    private const string LayerName = "ZensLiveWorkshop: <Name>";
    private const string InsertBeforeLayer = "Vanilla: Mouse Text";   // so vanilla tooltips still draw on top
    private UserInterface _interface;
    private <YourUIState> _state;
    private GameTime _lastUpdateGameTime;

    public override void Load()
    {
        if (Main.dedServ) return;
        _interface = new UserInterface { IsVisible = true };   // REQUIRED: IsElementUnderMouse() is always false without it
        _state = new <YourUIState>();
        _state.Activate();
    }

    public override void UpdateUI(GameTime gameTime)
    {
        _lastUpdateGameTime = gameTime;
        if (_interface?.CurrentState == null) return;
        if (Main.gameMenu) { _interface.SetState(null); return; }   // world exited
        _interface.Update(gameTime);
    }

    public override void ModifyInterfaceLayers(List<GameInterfaceLayer> layers)
    {
        int index = layers.FindIndex(layer => layer.Name.Equals(InsertBeforeLayer));
        if (index == -1) return;
        layers.Insert(index, new LegacyGameInterfaceLayer(LayerName, () =>
        {
            if (_interface?.CurrentState != null && _lastUpdateGameTime != null)
            {
                if (_interface.IsElementUnderMouse())
                    Main.LocalPlayer.mouseInterface = true;   // the click doesn't also use the held item
                _interface.Draw(Main.spriteBatch, _lastUpdateGameTime);
            }
            return true;
        }, InterfaceScaleType.UI));
    }
}
```
Open with `_interface.SetState(_state)`, close with `SetState(null)`.

## Why it works / undocumented details
- `UpdateUI` gets the GameTime; the draw delegate doesn't, so it keeps the last one.
- `InterfaceScaleType.UI`: the layer is drawn with the UI scale matrix (the player's UI scale setting), so element
  sizes follow it, like vanilla's inventory.
- `mouseInterface` is set while drawing, as vanilla's own UI does; the next item use reads it.
- **`UserInterface.IsVisible` must be set to true by the host** (public bool field; tModLoader.dll 2026.9 IL, Mono.Cecil
  2026-11-11: the `UserInterface` constructor never assigns it and only `Main.DoDraw` sets it, on vanilla's `InGameUI`
  / `MenuUI`). `IsElementUnderMouse()` is `IsVisible && _lastElementHover != null && _lastElementHover is not UIState`,
  so with the default `false` it is always false, `mouseInterface` is never set and every click on the UI also uses the
  held item (the arena bug of 2026-11-11: UI clicks swung the sword; a guard built on `IsElementUnderMouse()` failed for
  the same reason). Nothing else reads our instance's `IsVisible` (vanilla reads only its own: `CanPauseGame`, gamepad
  navigation).
- **The click-to-item chain, per tick** (same IL): `Main.DoUpdate` -> `Main.UpdateUIStates` (vanilla's two UIs, then
  `SystemLoader.UpdateUI`: our `UserInterface.Update` computes `_lastElementHover = GetElementAt(MousePosition)` when
  `Main.hasFocus`) -> ... -> `Player.Update`: `ResetControls` (all `control*` false), `TriggersSet.CopyInto` (or
  `CopyIntoDuringChat`): `controlUseItem = true` only if `MouseLeft && !Main.blockMouse && !mouseInterface`, then
  `PlayerLoader.SetControls`, then `if (delayUseItem) { if (!controlUseItem) delayUseItem = false; controlUseItem =
  false; }`, ..., `ItemCheckWrapped` -> `ItemCheck_Inner` starts a use when `controlUseItem && releaseUseItem &&
  itemAnimation == 0` and sets `releaseUseItem = !controlUseItem` each tick (`TryAllowingItemReuse` forces it true);
  at the end of `Player.Update`: `if (mouseInterface) delayUseItem = true` (a press that started over UI never uses the
  item until released, even dragged onto the world). Then `Main.DoDraw`: `lastMouseInterface = mouseInterface;
  mouseInterface = false` near its start, `DrawInterface` (`SystemLoader.ModifyInterfaceLayers`, then each layer's
  `Draw`: our layer sets `mouseInterface` while the mouse is over the UI) at its end. So the flag set during a draw is
  what the next `Player.Update` reads; nothing resets it in between.
- This mod: `DeferredUIActions.RunPending()` after `Update`, `Clear()` on close (same as the menu host).
- Opening/closing with a subworld: check `!Main.gameMenu && SubworldSystem.IsActive<T>()` in `UpdateUI` and act on its
  change (edge-triggered, so the player can still hide the UI there). Not from `Subworld.OnEnter/OnExit`: SubworldLibrary
  runs them on its world-switch Task (pattern `subworld-arena.md`), and `IsActive` is already true during the loading
  screen, hence the `gameMenu` check.
- **A UI that covers only part of the screen** (the arena layout: the windows in a plain `UIElement` of
  `Dim.Pct(fraction)` width, no full-screen panel). Which part "has the mouse" follows from tModLoader's IL
  (tModLoader.dll 2026.9, read with Mono.Cecil 2026-11-11): `UIState`'s constructor sets its size to 100 % x 100 %;
  `UserInterface.Update` calls `_currentState.GetElementAt(MousePosition)`; `UIElement.GetElementAt` walks `Elements`
  **last child first**, skips children with `IgnoresMouseInteraction`, descends into the first whose `ContainsPoint`
  (a plain rectangle test on `_dimensions`) passes, and returns itself when no child contains the point (null if it
  ignores the mouse itself); `IsElementUnderMouse()` = `IsVisible && _lastElementHover != null && _lastElementHover is
  not UIState`. So over the uncovered part the hovered element is the `UIState` itself, `IsElementUnderMouse` is false,
  `mouseInterface` isn't set and a click there goes to the game (it uses the held item); over the covered part, even the
  container's margins, it is a UI click. Layout is a host decision: `WorkshopUIState(WorkshopUILayout)` is given
  `FullScreen` by `WorkshopMenuSystem` and `ArenaLeftPart` by `WorkshopWorldUISystem`; the UI never reads
  `WorkshopValues` or SubworldLibrary to find out where it is.
- UI scale in the arena (2026-11-12, tested in-game: works): `UI/ArenaUIScale` sets 100% on entry and puts the
  player's scale back on leaving / world unload / mod unload. Only `Main.UIScale`'s setter is public (`_uiScaleWanted`,
  `_uiScaleUsed`, `_uiScaleMatrix` are private), and it writes the saved setting, so vanilla's own trick in
  `PreDrawMenu` (set the scale, then restore `_uiScaleWanted`) isn't available. Call `Enter` before `SetState`:
  `UserInterface.SetState` runs `Activate` + `Recalculate`, so the state is laid out at the new scale. In a world,
  `Main.SaveSettings` runs only from `IngameOptions.Close` and `UpdateSettingUnlocks`; `Main_Exiting` doesn't save.

- (DRAFT part, 2026-11-14, project-save-load.md) Both hosts keep their own WorkshopUIState over the same
  WorkshopValues: when another project becomes the open one (`ProjectSession.Revision`), each host rebuilds its
  WorkshopWindow (and the arena's stage strip) the next time it updates; `ProjectSession.Update` (autosave) is ticked
  from `WorkshopUIState.Update` while a workshop window is shown; closing the arena UI and Escape in the menu call
  `ProjectSession.SaveIfChanged`.

## Common mistakes (compile but fail in-game)
- Forgetting `mouseInterface`: every click on the UI also swings the weapon.
- Forgetting `IsVisible = true` on the `UserInterface`: same symptom, because `IsElementUnderMouse()` is then always
  false (see above). `UserInterface.Update`, clicks and drawing all work without it, so the UI looks fine.
- Creating UI objects on a dedicated server (textures): guard with `Main.dedServ`.
- Escape also toggles the inventory in a world (tested: no problem in practice).
- UNVERIFIED: player movement keys still act while the UI is open. While one of our text fields types, vanilla's
  `PlayerInput.KeyboardInput` reads `PlayerInput.WritingText` (set by the field), which should keep keys from acting
  (ui-text-input.md); in the arena `StagePlayer` clears the controls anyway.
- A host key that a text field also uses (Escape): call `TextInputFocus.BeginUpdate()` once per UI update before the key
  check and skip the action while `TextInputFocus.BlocksEscape` (ui-text-input.md). **Changed 2026-11-11 (item stats
  step 1), re-tested in-game 2026-11-11: works**: `WorkshopWorldUISystem.UpdateUI`'s Escape-cancels-the-top-popup check and
  `WorkshopMenuSystem`'s Escape-leaves-the-workshop check now have this guard; the rest of this pattern is unchanged.

## Real examples in this repo
- `Content/UI/WorkshopWorldUISystem.cs` and `Content/UI/Hud/WorkshopHudSystem.cs` create their `UserInterface` with
  `IsVisible = true` (2026-11-11 fix, NOT yet tested in-game).
- `Content/UI/WorkshopWorldUISystem.cs`: the arena opens it on entry and closes it on exit (`SyncWithArena`, tested
  in-game 2026-11-08); in between it is always open (stage mode decision 2, 2026-11-11: no `/zlw ui` any more), and
  Escape cancels the topmost popup instead (`ModalPopup.FindTopmost(_state)?.TryCancel()`, pattern `ui-modal-popup.md`);
  outside the arena it never opens. In the arena it also hides every vanilla HUD layer (pattern `stage-lock-camera.md`).
  Creates its state with `WorkshopUILayout.ArenaLeftPart` (stage mode step 1, 2026-11-11, NOT yet tested in-game): the
  windows fill the left `ArenaLayout.UIScreenWidthFraction` of the screen, no background over the world, no
  `PlayerPreviewerBox` (`WorkshopWindow(showPreviewerBox: false)`). The menu host (`WorkshopMenuSystem`) passes
  `FullScreen` and is unchanged.
- `Content/UI/WorkshopUIState.cs`: `CreateContainer` / `SizeWindow` are the only places the layout differs.
- `Content/UI/Hud/WorkshopHudSystem.cs` + `WorkshopHudState.cs` (2026-11-11, NOT yet tested in-game): a second host of
  the same shape, always set to its state in every world: one `LabeledButton` in the bottom-right corner ("Enter
  workshop" / "Test in world" -> `WorkshopArena.TryEnter` / `TryLeave`), its label updated from `UIState.Update`.
- Vanilla HUD under a part-screen UI is still drawn and still takes clicks through it (tested in-game 2026-11-11: the
  inventory). Fix: switch those layers off in `ModifyInterfaceLayers` (`layer.Active = false`; tModLoader resets the
  flag every frame first): `WorkshopWorldUISystem.HiddenVanillaLayersInArena` (NOT yet tested; pattern
  `stage-lock-camera.md` has the layer names and the IL facts).
