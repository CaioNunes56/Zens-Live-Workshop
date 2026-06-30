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
    internal class ProjectileMotionPanel : UIState
    {
        public UIPanel BackgroundPanel;
        public UIText ScreenHeader;

        public CustomSlider gravitySlider;
        public CustomSlider velocitySlider;
    

        public override void OnInitialize()
        {

          
            BackgroundPanel = new UIPanel();
            gravitySlider = new CustomSlider(0.2f, 0, 0, 0.25f, "Gravity");
            velocitySlider = new CustomSlider(0.4f, 0, 0, 2.5f, "Speed");


            BackgroundPanel.Width.Set(0, 0.3f);
            BackgroundPanel.Height.Set(0f, 0.35f);
            BackgroundPanel.HAlign = 0f;
            BackgroundPanel.VAlign = 0f;

            ScreenHeader = new UIText("Motion Panel", 0.8f, large: false);
            ScreenHeader.HAlign = 0.5f;
            ScreenHeader.Top.Set(20f, 0f);
            ScreenHeader.TextColor = Color.Gold;

            
            BackgroundPanel.Append(ScreenHeader);
            BackgroundPanel.Append(gravitySlider);
            BackgroundPanel.Append(velocitySlider);
  

            Append(BackgroundPanel);
        }

        public override void Update(GameTime gameTime)
        {
            
            base.Update(gameTime);

            
            if (gravitySlider != null)
            {
                WorkshopValues.GRAVITY.Y = gravitySlider.Value;          
            }

            if (velocitySlider != null)
            {
                WorkshopValues.SPEED_MULTIPLIER = velocitySlider.Value;
            }

        }

    }
}
