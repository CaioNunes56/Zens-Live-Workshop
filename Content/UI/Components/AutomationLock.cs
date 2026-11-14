using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.GameContent;
using Terraria.UI;
using ZensLiveWorkshop.Content.Parameters;

namespace ZensLiveWorkshop.Content.UI.Components
{
    /// <summary>
    /// The "bound to an automation lane" state of a parameter's control (Plans/AutomationTracks.md): while the parameter is
    /// automated (<see cref="ParameterSet.IsAutomated"/>, checked every frame, so it follows lanes added or removed while
    /// the control is shown) the control is greyed out by a dark overlay and takes no mouse at all
    /// (<c>IgnoresMouseInteraction</c> on the control skips its whole subtree, pattern ui-hit-testing.md), and the hover
    /// text says "Automated on the timeline". Otherwise it shows the parameter's own hint, like <see cref="HoverHint"/>.
    /// An invisible last child of the control: ParameterControls attaches it to every automatable parameter's control,
    /// the Motion panel to its sliders.
    /// </summary>
    internal sealed class AutomationLock : UIElement
    {
        public const string LockedHint = "Automated on the timeline";
        /// <summary>How dark the overlay over a bound control is.</summary>
        private const float OverlayOpacity = 0.55f;

        private readonly UIElement _host;
        private readonly ParameterSet _values;
        private readonly Parameter _parameter;
        private readonly string _hint;
        private bool _locked;

        private AutomationLock(UIElement host, ParameterSet values, Parameter parameter, string hint)
        {
            _host = host;
            _values = values;
            _parameter = parameter;
            _hint = hint;
            this.WithSize(Dim.Fill(), Dim.Fill());
            IgnoresMouseInteraction = true;
        }

        /// <summary>Adds the lock to <paramref name="host"/> (as its last child, drawn over it). <paramref name="hint"/> = the hover text while not bound (may be null).</summary>
        public static void AttachTo(UIElement host, ParameterSet values, Parameter parameter, string hint) =>
            host.Append(new AutomationLock(host, values, parameter, hint));

        public override void Update(GameTime gameTime)
        {
            base.Update(gameTime);

            bool locked = _values.IsAutomated(_parameter);
            if (locked == _locked)
                return;

            _locked = locked;
            _host.IgnoresMouseInteraction = locked;
        }

        /// <summary>Main.instance.MouseText draws at once, so it is called while drawing (as HoverHint does).</summary>
        protected override void DrawSelf(SpriteBatch spriteBatch)
        {
            if (!_locked)
            {
                if (_hint != null && _host.IsMouseHovering)
                    Main.instance.MouseText(_hint);
                return;
            }

            Rectangle area = _host.GetDimensions().ToRectangle();
            spriteBatch.Draw(TextureAssets.MagicPixel.Value, area, Color.Black * OverlayOpacity);

            // The control ignores the mouse while bound, so it never "hovers": test the point ourselves.
            if (_host.ContainsPoint(Main.MouseScreen))
                Main.instance.MouseText(LockedHint);
        }
    }
}
