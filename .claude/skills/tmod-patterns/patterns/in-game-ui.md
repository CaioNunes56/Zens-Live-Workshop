# Pattern: a UIState shown inside a world (interface layer)

Status: DRAFT
Verified on: not tested in-game. Member names (`ModSystem.UpdateUI`, `ModSystem.ModifyInterfaceLayers`,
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
        _interface = new UserInterface();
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
- This mod: `DeferredUIActions.RunPending()` after `Update`, `Clear()` on close (same as the menu host).

## Common mistakes (compile but fail in-game)
- Forgetting `mouseInterface`: every click on the UI also swings the weapon.
- Creating UI objects on a dedicated server (textures): guard with `Main.dedServ`.
- Escape also toggles the inventory in a world (UNVERIFIED how the two interact).
- UNVERIFIED: drawing the previewer's player (`Main.PlayerRenderer.DrawPlayer`) inside a UI layer: it may use the world
  camera (`Main.screenPosition`) and the layer's SpriteBatch state, so it can be offset or scaled.
- UNVERIFIED: player movement keys still act while the UI is open (typing in a text field also moves the player).

## Real examples in this repo
- `Content/UI/WorkshopWorldUISystem.cs` (opened with `/zlw ui` or closed with Escape; later the arena forces it open on entry and
  closes it on exit)
