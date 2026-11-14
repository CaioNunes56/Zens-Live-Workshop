using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using Terraria;
using Terraria.ModLoader;
using Terraria.UI;
using ZensLiveWorkshop.Content.Saving;
using ZensLiveWorkshop.Content.UI.Components;
using ZensLiveWorkshop.Content.World;

namespace ZensLiveWorkshop.Content.UI
{
    /// <summary>
    /// Hosts the workshop UI inside a world (spike step 3b), next to <see cref="WorkshopMenuSystem"/> which hosts it in the
    /// main menu. Its own <see cref="UserInterface"/> and <see cref="WorkshopUIState"/>: updated in <see cref="UpdateUI"/>,
    /// drawn in an interface layer inserted before vanilla's mouse text (ExampleMod's UI system shape).
    /// The workshop arena opens it on entry and closes it on exit (<see cref="SyncWithArena"/>); in between it is always
    /// open (stage mode decision 2: the HUD button, <c>Hud.WorkshopHudSystem</c>, enters and leaves). Escape cancels the
    /// topmost popup (block config, sprite picker, cutter...) like its Cancel button, never the whole UI. Outside the
    /// arena it never opens.
    /// The state is created with <see cref="WorkshopUILayout.ArenaLeftPart"/> (stage mode, Plans/StageMode.md): the
    /// windows cover the left part of the screen with no background over the world, the rest shows the arena. Only the
    /// covered part counts as "under the mouse" (<see cref="DrawLayer"/>); a click on the uncovered part goes to the
    /// game, where <c>World.StagePlayer</c> blocks every player action.
    /// In the arena every vanilla HUD element is switched off (<see cref="HiddenVanillaLayersInArena"/>: inventory, hotbar,
    /// accessory bars, radial hotbars, the settings button, health/mana, the minimap), so only the world shows behind the
    /// UI and nothing under it takes clicks (decision 6: the player does nothing there but swing); chat, mouse text,
    /// cursor and entity health bars stay. The stage lock itself is <c>World.StagePlayer</c>, the camera <c>World.StageCamera</c>.
    /// The in-world projectile reads the same <c>WorkshopValues</c> through <c>WorkshopProject.Current</c>, so an edit
    /// applies on the next shot. Pattern <c>in-game-ui.md</c>.
    /// </summary>
    public class WorkshopWorldUISystem : ModSystem
    {
        private const string LayerName = "ZensLiveWorkshop: Workshop";
        private const string InsertBeforeLayer = "Vanilla: Mouse Text";
        private const Keys CancelPopupKey = Keys.Escape;

        /// <summary>
        /// Vanilla interface layers switched off while in the arena (names from Main.SetupDrawInterfaceLayers). tModLoader
        /// resets every layer's Active to true before each ModifyInterfaceLayers call, so this is per frame.
        /// </summary>
        private static readonly string[] HiddenVanillaLayersInArena =
        {
            "Vanilla: Inventory",
            "Vanilla: Hotbar",
            "Vanilla: Info Accessories Bar",
            "Vanilla: Builder Accessories Bar",
            "Vanilla: Radial Hotbars",
            "Vanilla: Settings Button",
            "Vanilla: Resource Bars",
            "Vanilla: Map / Minimap",
        };

        private static WorkshopWorldUISystem _instance;

        private UserInterface _interface;
        private WorkshopUIState _state;
        private GameTime _lastUpdateGameTime;
        private bool _wasInArena;

        public static bool IsOpen => _instance?._interface?.CurrentState != null;

        /// <summary>True when the player is in the workshop arena (after its loading screen), where the UI may open.</summary>
        public static bool InArena => WorkshopArena.IsPlayerInside;

        public override void Load()
        {
            _instance = this;
            if (Main.dedServ)
                return;

            _interface = new UserInterface
            {
                // Never set by UserInterface itself (false by default): IsElementUnderMouse() is always false without it,
                // so mouseInterface would never be set and every click on the UI would also use the held item.
                IsVisible = true,
            };
            _state = new WorkshopUIState(WorkshopUILayout.ArenaLeftPart);
            _state.Activate();
        }

        public override void Unload()
        {
            _instance = null;
        }

        private void Open() => _interface.SetState(_state);

        private void Close()
        {
            _interface.SetState(null);
            DeferredUIActions.Clear();
            // Leaving the arena (or the world) writes the open project when it changed (Plans/ProjectSaveLoad.md, decision 1).
            ProjectSession.SaveIfChanged();
        }

        public override void UpdateUI(GameTime gameTime)
        {
            _lastUpdateGameTime = gameTime;
            SyncWithArena();
            if (!IsOpen)
                return;

            // Leaving the world (back to the menu) closes it: the menu has its own host.
            if (Main.gameMenu)
            {
                Close();
                return;
            }

            // Escape (also vanilla's inventory key, which StagePlayer blocks in the arena) cancels the popup on top,
            // except while a text field takes input: there Escape only cancels the typing (TextInputFocus).
            TextInputFocus.BeginUpdate();
            if (!Main.drawingPlayerChat && !TextInputFocus.BlocksEscape
                && Main.keyState.IsKeyDown(CancelPopupKey) && !Main.oldKeyState.IsKeyDown(CancelPopupKey))
                ModalPopup.FindTopmost(_state)?.TryCancel();

            _interface.Update(gameTime);
            DeferredUIActions.RunPending();
        }

        /// <summary>
        /// Opens the UI when the player arrives in the arena and closes it when they leave, on the main thread. (SubworldLibrary's OnEnter/OnExit run on its world-switch Task, not here.)
        /// </summary>
        private void SyncWithArena()
        {
            if (_interface == null)
                return;

            bool inArena = InArena;
            if (inArena == _wasInArena)
                return;

            _wasInArena = inArena;
            if (inArena)
            {
                ArenaUIScale.Enter();   // before Open: SetState lays the UI out at the arena's scale
                Open();
            }
            else
            {
                if (IsOpen)
                    Close();
                ArenaUIScale.Leave();
            }
        }

        public override void ModifyInterfaceLayers(List<GameInterfaceLayer> layers)
        {
            if (InArena)
            {
                foreach (GameInterfaceLayer layer in layers)
                {
                    if (System.Array.IndexOf(HiddenVanillaLayersInArena, layer.Name) >= 0)
                        layer.Active = false;
                }
            }

            int index = layers.FindIndex(layer => layer.Name.Equals(InsertBeforeLayer));
            if (index == -1)
                return;

            layers.Insert(index, new LegacyGameInterfaceLayer(LayerName, DrawLayer, InterfaceScaleType.UI));
        }

        private bool DrawLayer()
        {
            if (IsOpen && _lastUpdateGameTime != null)
            {
                // Clicks on the UI must not also use the held item (vanilla sets this while drawing its own UI).
                if (_interface.IsElementUnderMouse())
                    Main.LocalPlayer.mouseInterface = true;

                _interface.Draw(Main.spriteBatch, _lastUpdateGameTime);
            }
            return true;
        }
    }
}
