using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Newtonsoft.Json.Linq;
using rail;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Terraria;
using Terraria.DataStructures;
using Terraria.GameContent;
using Terraria.GameContent.UI.Elements;
using Terraria.GameContent.UI.States;
using Terraria.UI;
using ZensLiveWorkshop.Content.UI;
using ZensLiveWorkshop.Content.UI.Components.Layout;

namespace ZensLiveWorkshop.Content.Previewer
{
    /// <summary>
    /// A wrapper for the previewer UI element. Used to set the sizes of the window without mixing this logic to the rest of the previewer
    /// </summary>
    internal class PlayerPreviewerBox : UIElement
    {
        private const float MinBoxWidth = 150f;
        private const float MinBoxHeight = 150f;

        /// <summary>
        /// Height of the strip that always stays visible when the previewer is slid fully down: the top knob
        /// (a <see cref="ResizeKnob.TopEdge"/> knob is <see cref="ResizeKnob.KnobThickness"/> tall) plus the slide panel's padding.
        /// Content shown under the previewer should leave this much space at its bottom.
        /// </summary>
        public const float MinVisibleStripHeight = ResizeKnob.KnobThickness + ResizeableSlidePanel.MinVisiblePadding;

        private ResizeKnob _resizeKnob;
        private ResizeableSlidePanel _backgroundPanel;
        private UIText _screenHeader;
        private PlayerPreviewer _previewer;
        private bool _isResizeable = false;

        public override void OnInitialize()
        {
            Width.Set(0, 1f);
            Height.Set(0, 1f);
            _backgroundPanel = UIFactory.Create<ResizeableSlidePanel>(Dim.Fill(), Dim.Fill()).WithAlign(0.5f, 1f);

            _resizeKnob = ResizeKnob.TopEdge();
            _resizeKnob.IdleColor = Color.Aqua;
            _backgroundPanel.AttachKnob(_resizeKnob);

            // Markers to see the "car window" behaviour: both should keep their size and slide down,
            // and the bottom one should disappear under the frame's bottom edge.
            UIText topMarker = new UIText("Previewer", 1.2f, large: false);
            topMarker.HAlign = 0.5f;
            topMarker.Top.Set(ResizeKnob.KnobThickness, 0f);
            _backgroundPanel.InsertChild(topMarker);

            UIText bottomMarker = new UIText("Bottom of panel (clipped first)");
            bottomMarker.HAlign = 0.5f;
            bottomMarker.VAlign = 1f;
            _backgroundPanel.InsertChild(bottomMarker);

            _previewer = new PlayerPreviewer();

            _backgroundPanel.InsertChild(_resizeKnob);
            _backgroundPanel.InsertChild(_previewer);

            Append(_backgroundPanel);
        }

        /// <summary>
        /// Only the visible part of the slide panel counts as this element for mouse hit tests. Without this, the box
        /// (full size, transparent) would swallow clicks meant for what is behind it, e.g. the timeline lanes it overlays.
        /// See the ui-hit-testing pattern (DRAFT).
        /// </summary>
        public override bool ContainsPoint(Vector2 point)
        {
            if (_backgroundPanel == null)
                return base.ContainsPoint(point);

            return base.ContainsPoint(point) && _backgroundPanel.ContainsPoint(point);
        }

        public override void Update(GameTime gameTime)
        {
            base.Update(gameTime);
        }
    }
}
