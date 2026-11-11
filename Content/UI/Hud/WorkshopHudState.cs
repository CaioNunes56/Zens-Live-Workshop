using Terraria.UI;
using ZensLiveWorkshop.Content.UI.Components;
using ZensLiveWorkshop.Content.World;

namespace ZensLiveWorkshop.Content.UI.Hud
{
    /// <summary>
    /// The always-visible HUD in a world: one button in the bottom-right corner that enters the workshop arena from a
    /// regular world ("Enter workshop") and leaves it from the arena ("Test in world": back to your world with the
    /// workshop weapon). Stage mode decision 2 (Plans/StageMode.md); replaces typing <c>/zlw arena</c> / <c>/zlw leave</c>.
    /// The label follows where the player is every update, so it is right after each world switch.
    /// </summary>
    internal class WorkshopHudState : UIState
    {
        private const string EnterText = "Enter workshop";
        private const string LeaveText = "Test in world";
        private const float ButtonWidth = 160f;
        private const float ButtonHeight = 40f;
        private const float ButtonTextScale = 1f;
        /// <summary>Gap between the button and the screen's right and bottom edges.</summary>
        private const float ScreenMargin = 20f;

        private LabeledButton _travelButton;
        private bool _showsLeave;

        public override void OnInitialize()
        {
            _showsLeave = WorkshopArena.IsPlayerInside;
            _travelButton = new LabeledButton(LabelFor(_showsLeave), ButtonWidth, ButtonHeight, ButtonTextScale)
                .WithAlign(1f, 1f)
                .WithPosition(Dim.Px(-ScreenMargin), Dim.Px(-ScreenMargin));
            _travelButton.OnLeftClick += (evt, element) => Travel();
            Append(_travelButton);
        }

        public override void Update(Microsoft.Xna.Framework.GameTime gameTime)
        {
            base.Update(gameTime);

            bool inArena = WorkshopArena.IsPlayerInside;
            if (inArena != _showsLeave)
            {
                _showsLeave = inArena;
                _travelButton.SetText(LabelFor(inArena));
            }
        }

        private static string LabelFor(bool inArena) => inArena ? LeaveText : EnterText;

        /// <summary>A click during a world switch does nothing (TryEnter returns false; the loading screen hides the HUD anyway).</summary>
        private static void Travel()
        {
            if (WorkshopArena.IsPlayerInside)
                WorkshopArena.TryLeave();
            else
                WorkshopArena.TryEnter();
        }
    }
}
