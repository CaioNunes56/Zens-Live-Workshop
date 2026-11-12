using Terraria;
using Terraria.ModLoader;

namespace ZensLiveWorkshop.Content.UI
{
    /// <summary>
    /// In the workshop arena the UI scale is 100% (the user, 2026-11-12: a higher scale breaks the arena UI's layout),
    /// and the player's own scale comes back when they leave. Like the arena's zoom (World.StageCamera), but the UI scale
    /// has no draw-only override: Main.UIScale's setter is the only public way (the fields behind it are private), and it
    /// changes the setting itself (Main.UIScaleWanted, saved to the config). So the player's value is remembered on entry
    /// and put back on leaving the arena, unloading the world or unloading the mod.
    /// <para>
    /// <see cref="WorkshopWorldUISystem"/> calls <see cref="Enter"/> right before opening the UI (UserInterface.SetState
    /// recalculates the layout, so it is laid out at 100%) and <see cref="Leave"/> after closing it.
    /// From tModLoader.dll's IL (2026-11-12), Main.SaveSettings runs in a world only when vanilla's settings menu closes
    /// (its button is hidden in the arena) or a setting unlocks; Save &amp; Exit saves from the main menu, after
    /// OnWorldUnload; closing the window (Main_Exiting) doesn't save settings. A scale the player picks while inside is
    /// replaced by their old one on leaving.
    /// </para>
    /// </summary>
    public class ArenaUIScale : ModSystem
    {
        /// <summary>The UI scale in the arena: 100%, the default the arena UI is laid out for.</summary>
        private const float ArenaScale = 1f;

        /// <summary>The player's own UI scale while it is replaced; null when it isn't.</summary>
        private static float? _playerScale;

        /// <summary>Remembers the player's UI scale and switches to <see cref="ArenaScale"/> (once per stay).</summary>
        public static void Enter()
        {
            if (_playerScale != null)
                return;

            _playerScale = Main.UIScaleWanted;
            Main.UIScale = ArenaScale;
        }

        /// <summary>Puts the player's UI scale back, if it was replaced.</summary>
        public static void Leave()
        {
            if (_playerScale is not float scale)
                return;

            Main.UIScale = scale;
            _playerScale = null;
        }

        public override void OnWorldUnload() => Leave();

        public override void Unload() => Leave();
    }
}
