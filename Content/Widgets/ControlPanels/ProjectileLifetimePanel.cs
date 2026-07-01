using Microsoft.Xna.Framework;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Terraria.GameContent.UI.Elements;
using Terraria.UI;
using ZensLiveWorkshop.Content.DataControl;
using ZensLiveWorkshop.Content.UIComponents;

namespace ZensLiveWorkshop.Content.Widgets.ControlPanels
{
    internal class ProjectileLifetimePanel : UIElement
    {
        // KEEP your panel declaration here!
        public UIPanel BackgroundPanel;
        public UIText ScreenHeader;
        private CustomSlider lifeTimeSlider;

        public override void OnInitialize()
        {
            // 2. Set dimensions on the UIElement itself so it fits nicely
            Width.Set(0, 0.68f);
            Height.Set(0f, 0.35f);
            HAlign = 1f;
            VAlign = 0f;

            // 3. Keep the visual box, but make it fill 100% of this specific element's size
            BackgroundPanel = new UIPanel();
            BackgroundPanel.Width.Set(0, 1f);  // Fill the 0.68f width limit
            BackgroundPanel.Height.Set(0, 1f); // Fill the 0.35f height limit

            ScreenHeader = new UIText("LifeTime Panel", 0.8f, large: false);
            ScreenHeader.HAlign = 0.5f;
            ScreenHeader.Top.Set(20f, 0f);
            ScreenHeader.TextColor = Color.Gold;

            lifeTimeSlider = new(0.2f, 0.05f, 0f, 10f, "Lifetime (seconds)");

            // 4. Build the hierarchy: Add sliders to the Box, then add the Box to the element
            BackgroundPanel.Append(lifeTimeSlider);
            BackgroundPanel.Append(ScreenHeader);

            Append(BackgroundPanel);
        }

        public override void Update(GameTime gameTime)
        {
            base.Update(gameTime);

            if (lifeTimeSlider != null)
            {
                WorkshopValues.LIFETIME = lifeTimeSlider.Value;
            }
        }
    }


}
