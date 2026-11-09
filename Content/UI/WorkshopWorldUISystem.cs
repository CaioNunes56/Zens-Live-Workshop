using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using SubworldLibrary;
using Terraria;
using Terraria.ModLoader;
using Terraria.UI;
using ZensLiveWorkshop.Content.World;

namespace ZensLiveWorkshop.Content.UI
{
    /// <summary>
    /// Hosts the workshop UI inside a world (spike step 3b), next to <see cref="WorkshopMenuSystem"/> which hosts it in the
    /// main menu. Its own <see cref="UserInterface"/> and <see cref="WorkshopUIState"/>: updated in <see cref="UpdateUI"/>,
    /// drawn in an interface layer inserted before vanilla's mouse text (ExampleMod's UI system shape).
    /// The workshop arena opens it on entry and closes it on exit (<see cref="SyncWithArena"/>). Inside the arena, Escape
    /// hides it and <c>/zlw ui</c> shows it again (the UI covers the whole screen, so it must be hideable to test the weapon);
    /// outside the arena it never opens.
    /// The in-world projectile reads the same <c>WorkshopValues</c> through <c>WorkshopProject.Current</c>, so an edit
    /// applies on the next shot. Pattern <c>in-game-ui.md</c> (the arena open/close: not tested in-game yet).
    /// </summary>
    public class WorkshopWorldUISystem : ModSystem
    {
        private const string LayerName = "ZensLiveWorkshop: Workshop";
        private const string InsertBeforeLayer = "Vanilla: Mouse Text";
        private const Keys CloseKey = Keys.Escape;

        private static WorkshopWorldUISystem _instance;

        private UserInterface _interface;
        private WorkshopUIState _state;
        private GameTime _lastUpdateGameTime;
        private bool _wasInArena;

        public static bool IsOpen => _instance?._interface?.CurrentState != null;

        /// <summary>True when the player is in the workshop arena (after its loading screen), where the UI may open.</summary>
        public static bool InArena => !Main.gameMenu && SubworldSystem.IsActive<WorkshopArena>();

        public override void Load()
        {
            _instance = this;
            if (Main.dedServ)
                return;

            _interface = new UserInterface();
            _state = new WorkshopUIState();
            _state.Activate();
        }

        public override void Unload()
        {
            _instance = null;
        }

        /// <summary>Shows the workshop UI if it's hidden, hides it if it's shown. Only in the arena; client only.</summary>
        public static void Toggle()
        {
            if (_instance?._interface == null || !InArena)
                return;

            if (IsOpen)
                _instance.Close();
            else
                _instance.Open();
        }

        private void Open() => _interface.SetState(_state);

        private void Close()
        {
            _interface.SetState(null);
            DeferredUIActions.Clear();
        }

        public override void UpdateUI(GameTime gameTime)
        {
            _lastUpdateGameTime = gameTime;
            SyncWithArena();
            if (!IsOpen)
                return;

            // Leaving the world (back to the menu) closes it: the menu has its own host.
            if (Main.gameMenu || (!Main.drawingPlayerChat && Main.keyState.IsKeyDown(CloseKey) && !Main.oldKeyState.IsKeyDown(CloseKey)))
            {
                Close();
                return;
            }

            _interface.Update(gameTime);
            DeferredUIActions.RunPending();
        }

        /// <summary>
        /// Opens the UI when the player arrives in the arena and closes it when they leave, on the main thread. Edge-triggered,
        /// so Escape can hide it inside the arena. (SubworldLibrary's OnEnter/OnExit run on its world-switch Task, not here.)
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
                Open();
            else if (IsOpen)
                Close();
        }

        public override void ModifyInterfaceLayers(List<GameInterfaceLayer> layers)
        {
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
