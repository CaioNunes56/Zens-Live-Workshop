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
        private UIPanel _backgroundPanel;
        private UIText _screenHeader;
        private UIList _verticalSliderContainer;

        private CustomSlider _gravitySlider;
        private CustomSlider _velocitySlider;
        private CustomSlider _airDragSlider;

        private UIImageButton _changeWeaponButton;

        //TEMP
        private bool _weaponSwitched = true;

        public override void OnInitialize()
        {
            _changeWeaponButton = new UIImageButton(TextureFetcher.TopMenuToggleButtonTexture);

            _changeWeaponButton.OnLeftClick += (evt, element) =>
            {
                _weaponSwitched = !_weaponSwitched;

                if (_weaponSwitched)
                WorkshopValues.RuntimeItem.SetDefaults(ItemID.ChlorophyteClaymore);
                else WorkshopValues.RuntimeItem.SetDefaults(ItemID.TrueExcalibur);
            };
            _changeWeaponButton.Width.Set(0, 0.05f);
            _changeWeaponButton.Height.Set(0, 0.05f);
            _changeWeaponButton.Left.Set(0, 0.95f);
            _changeWeaponButton.Top.Set(0, 0.05f);

            _backgroundPanel = new UIPanel();
            _backgroundPanel.Width.Set(0, 1f);
            _backgroundPanel.Height.Set(0, 1f);

            _gravitySlider = new CustomSlider(0.2f, 0, 0, 0.25f, "Gravity");
            _velocitySlider = new CustomSlider(0.4f, 0, 0, 30f, "Speed");
            _airDragSlider = new CustomSlider(0.6f, 0, 0.8f, 1f, "Air Drag");

            SetSliderDefaults();

            _screenHeader = new UIText("Motion Panel", 0.8f, large: false);
            _screenHeader.HAlign = 0.5f;
            _screenHeader.Top.Set(20f, 0f);
            _screenHeader.TextColor = Color.Gold;

            _verticalSliderContainer = new();

            _backgroundPanel.Append(_screenHeader);
            _backgroundPanel.Append(_gravitySlider);
            _backgroundPanel.Append(_velocitySlider);
            _backgroundPanel.Append(_airDragSlider);
            _backgroundPanel.Append(_changeWeaponButton);

            Append(_backgroundPanel);

            // --- Commented-out / temporary code ---
            // (was right after the _changeWeaponButton layout)
            //HAlign = 0f;
            //VAlign = 0f;
        }

        public override void Update(GameTime gameTime)
        {
            base.Update(gameTime);

            if (_gravitySlider != null)
            {
                WorkshopValues.Gravity = _gravitySlider.Value;
            }
            if (_velocitySlider != null)
            {
                WorkshopValues.SpeedMultiplier = _velocitySlider.Value;
            }
            if (_airDragSlider != null)
            {
                WorkshopValues.AirDrag = _airDragSlider.Value;
            }
        }

        private void SetSliderDefaults()
        {
            _gravitySlider.Value = WorkshopValues.Gravity;
            _velocitySlider.Value = WorkshopValues.SpeedMultiplier;
            _airDragSlider.Value = WorkshopValues.AirDrag;
        }
    }
}
