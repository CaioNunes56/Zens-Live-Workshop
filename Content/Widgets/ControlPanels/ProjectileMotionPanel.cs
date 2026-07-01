using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Terraria.GameContent.UI.Elements;
using Terraria.UI;
using ZensLiveWorkshop.Content.Widgets.PlayerPreview;
using Microsoft.Xna.Framework;
using ZensLiveWorkshop.Content.UIComponents;
using ZensLiveWorkshop.Content.DataControl;


namespace ZensLiveWorkshop.Content.Widgets.ControlPanels
{
    internal class ProjectileMotionPanel : UIElement
    {
        // KEEP your panel declaration here!
        public UIPanel BackgroundPanel;
        public UIText ScreenHeader;

        private CustomSlider gravitySlider;
        private CustomSlider velocitySlider;
        private CustomSlider airDragSlider;

        public override void OnInitialize()
        {
            // 2. Set dimensions on the UIElement itself so it fits nicely
            Width.Set(0, 0.3f);
            Height.Set(0f, 0.35f);
            HAlign = 0f;
            VAlign = 0f;

            // 3. Keep the visual box, but make it fill 100% of this specific element's size
            BackgroundPanel = new UIPanel();
            BackgroundPanel.Width.Set(0, 1f);  // Fill the 0.3f width limit
            BackgroundPanel.Height.Set(0, 1f); // Fill the 0.35f height limit

            gravitySlider = new CustomSlider(0.2f, 0, 0, 0.25f, "Gravity");
            velocitySlider = new CustomSlider(0.4f, 0, 0, 2.5f, "Speed");
            airDragSlider = new CustomSlider(0.6f, 0, 0.8f, 1f, "Air Drag");

            ScreenHeader = new UIText("Motion Panel", 0.8f, large: false);
            ScreenHeader.HAlign = 0.5f;
            ScreenHeader.Top.Set(20f, 0f);
            ScreenHeader.TextColor = Color.Gold;

            // 4. Build the hierarchy: Add items to the Box, then add the Box to the element
            BackgroundPanel.Append(ScreenHeader);
            BackgroundPanel.Append(gravitySlider);
            BackgroundPanel.Append(velocitySlider);
            BackgroundPanel.Append(airDragSlider);

            Append(BackgroundPanel);
        }

        public override void Update(GameTime gameTime)
        {
            base.Update(gameTime);

            if (gravitySlider != null)
            {
                WorkshopValues.GRAVITY = gravitySlider.Value;
            }
            if (velocitySlider != null)
            {
                WorkshopValues.SPEED_MULTIPLIER = velocitySlider.Value;
            }
            if (airDragSlider != null)
            {
                WorkshopValues.AIR_DRAG = airDragSlider.Value;
            }
        }
    }


}
