using Microsoft.Xna.Framework;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Terraria.GameContent.UI.Elements;
using Terraria.ID;
using Terraria.UI;
using ZensLiveWorkshop.Content.DataControl;
using ZensLiveWorkshop.Content.UIComponents;
using ZensLiveWorkshop.Content.Widgets.PlayerPreview;


namespace ZensLiveWorkshop.Content.Widgets.ControlPanels
{
    /// <summary>
    /// The control panel responsible for any physics. Holds the sliders for gravity, speed etc...
    /// </summary>
    internal class ProjectileMotionPanel : UIElement
    {
        // KEEP your panel declaration here!
        public UIPanel BackgroundPanel;
        public UIText ScreenHeader;
        private UIList verticalSliderContainer;

        private CustomSlider gravitySlider;
        private CustomSlider velocitySlider;
        private CustomSlider airDragSlider;

        private UIImageButton _changeWeaponButton;

        //TEMP
        bool weaponSwitched = true;

        public override void OnInitialize()
        {
            _changeWeaponButton = new UIImageButton(TextureFetcher.TopMenuToggleButtonTexture);

            _changeWeaponButton.OnLeftClick += (evt, element) =>
            {

                weaponSwitched = !weaponSwitched;

                if (weaponSwitched) 
                WorkshopValues.RUNTIME_ITEM.SetDefaults(ItemID.ChlorophyteClaymore);
                else WorkshopValues.RUNTIME_ITEM.SetDefaults(ItemID.TrueExcalibur);

            };
            _changeWeaponButton.Width.Set(0, 0.05f);
            _changeWeaponButton.Height.Set(0, 0.05f);
            _changeWeaponButton.Left.Set(0, 0.95f);
            _changeWeaponButton.Top.Set(0, 0.05f);
            //HAlign = 0f;
            //VAlign = 0f;


            BackgroundPanel = new UIPanel();
            BackgroundPanel.Width.Set(0, 1f);  
            BackgroundPanel.Height.Set(0, 1f); 

            gravitySlider = new CustomSlider(0.2f, 0, 0, 0.25f, "Gravity");
            velocitySlider = new CustomSlider(0.4f, 0, 0, 30f, "Speed");
            airDragSlider = new CustomSlider(0.6f, 0, 0.8f, 1f, "Air Drag");

            SetSliderDefaults();

            ScreenHeader = new UIText("Motion Panel", 0.8f, large: false);
            ScreenHeader.HAlign = 0.5f;
            ScreenHeader.Top.Set(20f, 0f);
            ScreenHeader.TextColor = Color.Gold;

            verticalSliderContainer = new();

            
            
            BackgroundPanel.Append(ScreenHeader);
            BackgroundPanel.Append(gravitySlider);
            BackgroundPanel.Append(velocitySlider);
            BackgroundPanel.Append(airDragSlider);
            BackgroundPanel.Append(_changeWeaponButton);

            Append(BackgroundPanel);
        }

        private void SetSliderDefaults()
        {
            gravitySlider.Value = WorkshopValues.GRAVITY;
            velocitySlider.Value = WorkshopValues.SPEED_MULTIPLIER;
            airDragSlider.Value = WorkshopValues.AIR_DRAG;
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
