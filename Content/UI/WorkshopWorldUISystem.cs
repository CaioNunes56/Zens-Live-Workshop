using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using Terraria;
using Terraria.ModLoader;
using Terraria.UI;

namespace ZensLiveWorkshop.Content.UI
{
    /// <summary>
    /// Hosts the workshop UI inside a world (spike step 3b), next to <see cref="WorkshopMenuSystem"/> which hosts it in the
    /// main menu. Its own <see cref="UserInterface"/> and <see cref="WorkshopUIState"/>: updated in <see cref="UpdateUI"/>,
    /// drawn in an interface layer inserted before vanilla's mouse text (ExampleMod's UI system shape).
    /// Opened and closed with <c>/zlw ui</c> or Escape for now; later the arena opens it on entry and closes it on exit.
    /// The in-world projectile reads the same <c>WorkshopValues</c> through <c>WorkshopProject.Current</c>, so an edit
    /// applies on the next shot. UNVERIFIED in-game (pattern <c>in-game-ui.md</c>).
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

        public static bool IsOpen => _instance?._interface?.CurrentState != null;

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

        /// <summary>Opens the workshop UI if it's closed, closes it if it's open. Client only.</summary>
        public static void Toggle()
        {
            if (_instance?._interface == null)
                return;

            if (IsOpen)
                _instance.Close();
            else
                _instance._interface.SetState(_instance._state);
        }

        private void Close()
        {
            _interface.SetState(null);
            DeferredUIActions.Clear();
        }

        public override void UpdateUI(GameTime gameTime)
        {
            _lastUpdateGameTime = gameTime;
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
