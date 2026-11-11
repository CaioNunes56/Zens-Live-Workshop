using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ModLoader;
using Terraria.UI;

namespace ZensLiveWorkshop.Content.UI.Hud
{
    /// <summary>
    /// Hosts <see cref="WorkshopHudState"/> (the "Enter workshop" / "Test in world" button) in every world, client only.
    /// Same host shape as <see cref="WorkshopWorldUISystem"/> (pattern <c>in-game-ui.md</c>): its own
    /// <see cref="UserInterface"/>, updated in <see cref="UpdateUI"/>, drawn in a layer before vanilla's mouse text, and
    /// <c>mouseInterface</c> set while the mouse is on the button so a click doesn't also use the held item.
    /// The button sits in the bottom-right corner, outside the arena UI's left part, so the two layers never overlap
    /// (their order relative to each other depends on ModSystem order and doesn't matter).
    /// </summary>
    public class WorkshopHudSystem : ModSystem
    {
        private const string LayerName = "ZensLiveWorkshop: Workshop HUD";
        private const string InsertBeforeLayer = "Vanilla: Mouse Text";

        private UserInterface _interface;

        /// <summary>
        /// Hidden while vanilla's inventory is open (its Settings button sits in the same corner) or the in-game options
        /// menu is: neither can open in the arena (StagePlayer), so it only hides in regular worlds.
        /// </summary>
        private static bool HiddenByVanillaUI => Main.playerInventory || Main.ingameOptionsWindow;
        private WorkshopHudState _state;

        private static WorkshopHudSystem _instance;

        /// <summary>True while the mouse is over the HUD button (shown, in a world).</summary>
        public static bool IsMouseOverButton =>
            _instance?._interface != null && !Main.gameMenu && !HiddenByVanillaUI && _instance._interface.IsElementUnderMouse();
        private GameTime _lastUpdateGameTime;

        public override void Load()
        {
            _instance = this;
            if (Main.dedServ)
                return;

            _interface = new UserInterface();
            _state = new WorkshopHudState();
            _state.Activate();
            _interface.SetState(_state);
        }

        public override void Unload()
        {
            _instance = null;
        }

        public override void UpdateUI(GameTime gameTime)
        {
            _lastUpdateGameTime = gameTime;
            if (_interface == null || Main.gameMenu || HiddenByVanillaUI)
                return;

            _interface.Update(gameTime);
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
            if (_interface != null && !Main.gameMenu && !HiddenByVanillaUI && _lastUpdateGameTime != null)
            {
                if (_interface.IsElementUnderMouse())
                    Main.LocalPlayer.mouseInterface = true;

                _interface.Draw(Main.spriteBatch, _lastUpdateGameTime);
            }
            return true;
        }
    }
}
