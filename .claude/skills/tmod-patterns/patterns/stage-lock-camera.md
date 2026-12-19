# Pattern: Stage lock and camera (freeze the player's controls, pin them in place, frame the camera, hide vanilla HUD)

Status: VERIFIED (except the arena screen-shake stack added 2026-11-12, Plans/NewBlocks.md step 3: NOT re-tested in-game yet)
Verified on: tested in-game by the user on 2026-11-11 (tModLoader 2026.9): works. Earlier note: NOT tested in-game. Written 2026-11-11 (stage mode step 2, Plans/StageMode.md) against tModLoader 2026.9:
every member and the hook call sites below were read from tModLoader.dll's IL with Mono.Cecil; compiles with no warnings.

## Use when
- A place where the player must not act (the workshop arena, decision 6): no walking, jumping, grappling, inventory,
  map, item use... except what you allow explicitly (the stage's own swing, step 5).
- Keeping the player on a spot without teleport effects.
- Framing the camera on something other than the player (the stage beside a part-screen UI).
- Hiding vanilla HUD layers (inventory, hotbar...) in that place.

## Don't use when
- A short stun/freeze from a buff: vanilla has `Player.frozen` / `Player.stoned` style flags (not covered here).
- Blocking only one item: `ModItem.CanUseItem` on that item.

## Code
```csharp
// Content/World/StagePlayer.cs
public class StagePlayer : ModPlayer
{
    private bool IsLocked => Player.whoAmI == Main.myPlayer && WorkshopArena.IsPlayerInside;

    public override void SetControls()                          // after vanilla mapped input to the control* fields
    {
        if (!IsLocked) return;
        Player.controlLeft = Player.controlRight = Player.controlUp = Player.controlDown = Player.controlDownHold = false;
        Player.controlJump = Player.controlUseTile = Player.controlThrow = Player.controlInv = Player.controlHook = false;
        Player.controlMount = Player.controlTorch = Player.controlSmart = Player.controlMap = false;
        Player.controlQuickHeal = Player.controlQuickMana = Player.controlCreativeMenu = false;
        if (Player.HeldItem.ModItem is not RuntimeItem) Player.controlUseItem = false;
        else if (Stage.AutoSwing) { Player.controlUseItem = true; Player.releaseUseItem = true; Player.delayUseItem = false; }   // swing on its own
        // manual: vanilla's click stays. A click on our UI sets mouseInterface (the host's layer, which needs
        // UserInterface.IsVisible = true: pattern in-game-ui.md), and TriggersSet.CopyInto then never sets controlUseItem.
        Main.playerInventory = false;                           // its toggle (ToggleInv) runs right after this hook
    }

    public override bool CanUseItem(Item item) => !IsLocked || item.ModItem is RuntimeItem;
    public override void PreUpdate() { if (IsLocked) HoldWorkshopWeapon(); }   // swap it into the selected hotbar slot
    public override void PostItemCheck() { if (IsLocked && Stage.AutoSwing) FaceStageDirection(); }
    // + RuntimeItem.ModifyShootStats: auto-swing replaces the velocity's direction with the angle slider's

    public override void PreUpdateMovement()                    // right before vanilla adds velocity to position
    {
        if (!IsLocked) return;
        Player.velocity.X = 0f;
        Player.position.X = ArenaLayout.StageSpotWorldX - Player.width / 2f;   // gravity keeps them on the floor
    }
}

// Content/World/StageCamera.cs
public class StageCamera : ModSystem
{
    public override void ModifyScreenPosition()                 // after vanilla's camera, before the world clamp
    {
        if (!WorkshopArena.IsPlayerInside) return;
        float covered = WorkshopWorldUISystem.IsOpen ? ArenaLayout.UIScreenWidthFraction : 0f;
        float w = Main.screenWidth, zoom = Main.GameViewMatrix.Zoom.X;
        // the scene's middle (player + dummies, ArenaLayout.SceneCentreWorldX), not the spawn: stays in view at any
        // resolution / spacing (2026-11-12, tested in-game: works)
        float centreX = ArenaLayout.SceneCentreWorldX(WorkshopProject.Current.Stage.PlayerPosition);
        Main.screenPosition.X = centreX - w / 2f - covered * w / (2f * zoom);
        float h = Main.screenHeight, floorY = ArenaLayout.FloorWorldYAt(ArenaLayout.StageSpotWorldX);
        Main.screenPosition.Y = floorY - h / 2f - (ArenaLayout.StageFloorScreenFraction - 0.5f) * h / Main.GameViewMatrix.Zoom.Y;
        _arenaModifiers?.ApplyTo(ref Main.screenPosition);   // the arena's own shakes, AFTER the framing (2026-11-12, re-test)
    }

    // Screen shake in the arena (2026-11-12, NOT re-tested in-game): vanilla applies Main.instance.CameraModifiers BEFORE
    // this hook, which then overwrites the position, so the arena keeps its own stack and applies it last.
    private static CameraModifierStack _arenaModifiers;          // null outside the arena (dropped on leaving)
    public static void AddShake(ICameraModifier modifier) => (_arenaModifiers ??= new CameraModifierStack()).Add(modifier);
    public override void Unload() => _arenaModifiers = null;
}

// Hiding vanilla HUD (Content/UI/WorkshopWorldUISystem.ModifyInterfaceLayers)
foreach (GameInterfaceLayer layer in layers)
    if (Array.IndexOf(HiddenVanillaLayersInArena, layer.Name) >= 0) layer.Active = false;
```

## Why it works / undocumented details
All from tModLoader.dll 2026.9 IL (Mono.Cecil, 2026-11-11):
- `ModPlayer.SetControls()` (virtual, no args): `PlayerLoader.SetControls` is called in `Player.Update` after the key
  handling (`KeyHoldDown`, `KeyDoubleTap`, `TriggersSet.CopyIntoDuringChat`) and **before `Player.ToggleInv()`**, the
  item-time check and the hotbar triggers. So clearing `control*` there cancels movement, jumping, grappling, mounting,
  the inventory toggle, map, smart cursor, quick heal/mana, the creative menu and item use for that tick. The fields:
  `controlLeft/Right/Up/Down/DownHold/Jump/UseItem/UseTile/Throw/Inv/Hook/Torch/Map/Smart/Mount/QuickMana/QuickHeal/CreativeMenu`
  (all `bool` on `Player`).
- `ModPlayer.CanUseItem(Item)` (virtual, returns bool): combined with `ItemLoader.CanUseItem` in
  `CombinedHooks.CanUseItem(Player, Item)`; a belt-and-braces for channelled/auto-reuse items while `controlUseItem` is off.
- `ModPlayer.PreUpdateMovement()` (virtual, no args): called in `Player.Update` right before `position + velocity`
  (the next calls are `Vector2.op_Addition`, then Shimmer/Honey/Water collision). Setting `velocity.X = 0` and the X
  position there leaves gravity and the floor collision to vanilla, so the player stands normally.
- `ModSystem.ModifyScreenPosition()` (virtual, no args): `SystemLoader.ModifyScreenPosition` is called in
  `Main.DoDraw_UpdateCameraPosition` after vanilla's camera (player follow, `Vector2.Lerp` smoothing,
  `CameraModifierStack.ApplyTo`, `PlayerLoader.ModifyScreenPosition`) and **before `ClampScreenPositionToWorld()`**:
  whatever is written is used, then clamped to the world. `Main.screenPosition` is the camera's top-left in world
  pixels; the visible world is `screenWidth / zoom` wide, centred on `screenPosition + screenWidth / 2`
  (`Main.GameViewMatrix.Zoom` is a `Vector2`; the zoom convention is UNVERIFIED for zoom != 1).
- The horizontal centre (2026-11-12): centring the spawn cut the dummy off on narrow screens (the uncovered half is
  ~40 tiles wide at 1280-1366 px, 60 at 1920) once it stood 28 tiles out; the scene's midpoint keeps both ends equally
  far from the edges. The scene must still fit: player-to-dummy distance + ~3 tiles under the uncovered width.
- The zoom setting ignored in the arena (2026-11-12, tested in-game: works): `ModSystem.ModifyTransformMatrix(ref
  SpriteViewMatrix Transform)` with `Transform.Zoom = new Vector2(Main.ForcedMinimumZoom)` = the 100% zoom. From the
  IL: `Main.DoDraw` sets `GameViewMatrix.Zoom = ForcedMinimumZoom * MathHelper.Clamp(GameZoomTarget, 1, 2)`, then calls
  `SystemLoader.ModifyTransformMatrix(ref GameViewMatrix)`; `PlayerInput.SetZoom_MouseInWorld` reads
  `GameViewMatrix.Zoom`, so the mouse matches. Don't write `Main.GameZoomTarget` instead: it is the setting,
  `Main.SaveSettings` writes it to the config (quitting inside the arena would save the forced value) and it would
  need restoring on exit. `ModifyScreenPosition` runs earlier in DoDraw (`DoDraw_UpdateCameraPosition`), so it sees
  the previous frame's zoom: one frame off on entry only.
- The vertical lock (2026-11-11): the floor under the stage spot is held at `StageFloorScreenFraction` (2/3) of the
  visible height, so the view is mostly air above the stage instead of ground under it; vanilla's player follow and
  its lerp are simply overwritten (the player is pinned, so nothing is lost). Same zoom convention as X (UNVERIFIED for
  zoom != 1).
- How much world is visible (tModLoader.dll IL, `Main.DoDraw` and `.cctor`, 2026-11-11): `Main.ForcedMinimumZoom =
  max(1, screenWidth / MinimumZoomComparerX (1920), screenHeight / MinimumZoomComparerY (1200))` unless
  `ModLoader.removeForcedMinimumZoom` (a tModLoader setting) is on, so the view is at most 1920 x 1200 world pixels
  (120 x 75 tiles; 120 x 67 on any 16:9 screen from 1080p up), less with the zoom slider. `ClampScreenPositionToWorld`
  keeps the view 656 px (41 tiles) from the left/top edges and 672 px (42 tiles) from the right/bottom: a map needs at
  least that much room past the view around the stage, or the clamp moves the camera off the stage.
- `GameInterfaceLayer.Active` is a public bool field. `SystemLoader.ModifyInterfaceLayers` first sets `Active = true`
  on every layer, then calls each ModSystem (so hide per frame, nothing to restore). `Main.DrawInterface` builds the
  list from `SetupDrawInterfaceLayers` and copies it (`new List<>(...)`) every frame. Vanilla layer names (string
  literals in `SetupDrawInterfaceLayers`): "Vanilla: Inventory", "Vanilla: Hotbar", "Vanilla: Info Accessories Bar",
  "Vanilla: Builder Accessories Bar", "Vanilla: Radial Hotbars", "Vanilla: Settings Button", "Vanilla: Resource Bars",
  "Vanilla: Map / Minimap", "Vanilla: Mouse Text", "Vanilla: Cursor", "Vanilla: Player Chat", "Vanilla: Ingame Options",
  "Vanilla: Interface Logic 1..4", "Vanilla: Entity Health Bars", "Vanilla: Emote Bubbles", "Vanilla: Death Text",
  "Vanilla: Mouse Item / NPC Head", "Vanilla: Hide UI Toggle", ... (42 in all).
- A layer that is inactive neither draws nor runs its hit tests, so its elements can't be clicked through our UI.

- The arena hides every HUD layer the player could see or click (2026-11-11, the user's call: only the world behind
  the UI): the six above plus "Vanilla: Resource Bars" (health/mana) and "Vanilla: Map / Minimap". Kept: chat, mouse
  text, cursor, interface logic, entity health bars (the dummy, step 4), death text, emote bubbles.

- **Screen shake in the arena (changed 2026-11-12, Plans/NewBlocks.md M6: NEEDS A RE-TEST IN-GAME; the rest of this
  pattern is unchanged and still verified):** `Terraria.Graphics.CameraModifiers.CameraModifierStack` (public, public
  constructor, `Add(ICameraModifier)`, `ApplyTo(ref Vector2)`; tModLoader.dll metadata) is the type of
  `Main.instance.CameraModifiers`. `ApplyTo` builds a `CameraInfo` from the position (its centre = position + screen
  size / 2), drops finished modifiers, updates each (one frame older) and writes the shaken position back. StageCamera
  owns one, applied at the end of `ModifyScreenPosition`, so the world view shakes around the stage framing and the UI
  (screen space) stays still; `Projectiles.RealWorld.ShakeScreen` adds to it while `WorkshopArena.IsPlayerInside`, to
  vanilla's stack otherwise. To re-test: a Screen Shake Block on impact shakes the world view in the arena, the UI half
  stays still, the framing comes back exactly after the shake; a shake in a normal world still works; leaving the
  arena during a shake leaves nothing behind.

## The workshop weapon in the hand, full inventory (2026-11-18, DRAFT: compiles, not tested in-game)
`StagePlayer.HoldWorkshopWeapon` never drops the weapon (a full inventory can't pick it up, and the subworld isn't saved):
- a RuntimeItem in the main inventory (0-49) is swapped into the selected hotbar slot;
- none: a fresh one (`new Item()` + `SetDefaults(ModContent.ItemType<RuntimeItem>())`) goes into an empty main slot;
- no empty slot: the selected slot's item is set aside in a field and the weapon takes its place. The field is saved with
  the player (`ModPlayer.SaveData` / `LoadData`: `tag[key] = ItemIO.Save(item)`, `ItemIO.Load(tag.GetCompound(key))`,
  Terraria.ModLoader.IO), since the game can save while in the arena; on the first tick outside the arena
  (`RestoreSetAsideItem`, local player only) it replaces the RuntimeItem, else goes into an empty slot, else
  `QuickSpawnClonedItem` (keeps prefix and modded data) at the player's feet in the normal world.

## Common mistakes (compile but fail in-game)
- Adding a shake to `Main.instance.CameraModifiers` while `ModifyScreenPosition` sets the position outright: vanilla
  applied it before the hook, so it is overwritten and nothing shakes. Apply your own stack after the framing.
- Forcing `controlUseItem` for auto-swing without clearing `delayUseItem`: vanilla sets it whenever `mouseInterface`
  is (any click on our UI, e.g. the Auto-swing box) and, right after `SetControls`, cancels the use until
  `controlUseItem` reads false once, which a held-down auto press never does: auto-swing stops for good (2026-11-11).
- Clearing controls in `PreUpdate` instead of `SetControls`: vanilla maps the input after `PreUpdate`, overwriting it.
- Pinning the position in `PostUpdate`: the player is drawn where vanilla moved them, then snapped back: jitter.
- Setting `Main.screenPosition` from `UpdateUI`/`PostUpdate`: vanilla recomputes the camera at draw time; only
  `ModifyScreenPosition` runs after that.
- Expecting hidden layers to stay hidden: `Active` is reset every frame; do it in `ModifyInterfaceLayers` each call.
- Hiding "Vanilla: Interface Logic N" / "Vanilla: Cursor": those run input logic and draw the cursor, not HUD.
- Blocking `controlUseItem` alone: a channelled or auto-reuse item already in use continues; `CanUseItem` covers it.
- Manual mode swinging on UI clicks (2026-11-11): not a `SetControls` problem. `controlUseItem` is mapped in
  `TriggersSet.CopyInto` (before `SetControls`) as `MouseLeft && !blockMouse && !mouseInterface`, so vanilla already
  skips UI clicks; the hosts just never set `mouseInterface` because `UserInterface.IsVisible` was never set
  (pattern `in-game-ui.md`). Don't add a UI-hover guard here: `IsElementUnderMouse()` is what was broken.
- Holding `controlUseItem` down alone for auto-swing: a non-autoReuse item swings once, then waits for a release.
  Setting `releaseUseItem = true` with it every tick starts the next swing as soon as `itemAnimation` is back to 0
  (tested in-game 2026-11-12: works; vanilla's start-use condition from memory, `releaseUseItem` checked in tModLoader.dll).
- Auto-swing with the cursor over the UI: vanilla turns the player toward the cursor when a use starts and shoots at
  it; turn back in `PostItemCheck` and aim in `ModItem.ModifyShootStats` (the first frame of a swing may still face
  the cursor: UNVERIFIED).

## Real examples in this repo
- Content/World/StagePlayer.cs (lock, auto/manual swinging, workshop weapon in hand), Content/Items/RuntimeItem.cs
  (`ModifyShootStats`: auto-swing aim), Content/World/StageCamera.cs,
  Content/UI/WorkshopWorldUISystem.cs (`HiddenVanillaLayersInArena`), Content/World/ArenaLayout.cs (`StageSpotWorldX`,
  `UIScreenWidthFraction`), Content/World/WorkshopArena.cs (`IsPlayerInside`), Content/Projectiles/RealWorld.cs
  (`ShakeScreen`: which stack a shake goes to).
