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
using ZensLiveWorkshop.Content.DataControl;
using ZensLiveWorkshop.Content.UIComponents.OrganizationalComponents.ResizeKnobs;
using ZensLiveWorkshop.Content.UIComponents.OrganizationalComponents;

namespace ZensLiveWorkshop.Content.Widgets.PlayerPreview
{
    /// <summary>
    /// A wrapper for the previewer UI element. Used to set the sizes of the window without mixing this logic to the rest of the previewer
    /// </summary>
    internal class PlayerPreviewerBox : UIElement
    {
        private const float MinBoxWidth = 150f;
        private const float MinBoxHeight = 150f;

        private ResizeKnob _resizeKnob;
        private ResizeableSlidePanel _backgroundPanel;
        private UIText _screenHeader;
        private PlayerPreviewer _previewer;
        private bool _isResizeable = false;

        public override void OnInitialize()
        {
            Width.Set(0, 1f);
            Height.Set(0, 1f);
            _backgroundPanel = UIManager.CreateNewWidget<ResizeableSlidePanel>(0.5f, 1f, 1f, 1f);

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

        public override void Update(GameTime gameTime)
        {
            base.Update(gameTime);
        }
    }
}
