using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using Terraria;
using Terraria.GameContent.UI.Elements;
using Terraria.Localization;
using Terraria.UI;
using ZensLiveWorkshop.Content.CodeGeneration;
using ZensLiveWorkshop.Content.DataControl;
using ZensLiveWorkshop.Content.UIComponents;
using ZensLiveWorkshop.Content.UIComponents.ActionBlocks;
using ZensLiveWorkshop.Content.Workshop;

namespace ZensLiveWorkshop.Content.Widgets.ControlPanels
{
    internal class TempControlPanel : UIElement
    {
        // KEEP your panel declaration here!
        private UIPanel _backgroundPanel;
        private UIText _screenHeader;
        private CustomSlider _lifeTimeSlider;
        private ProjectileTimeline _timeline;
        private ActionBlockPicker _actionBlockPicker;
        private UIImageButton _createWeaponButton;

        public override void OnInitialize()
        {
            _createWeaponButton = new UIImageButton(TextureFetcher.CreateWeaponButton);

            _createWeaponButton.OnLeftClick += (evt, element) =>
            {
                CreateWeapon();
            };
            _createWeaponButton.Width.Set(0, 0.05f);
            _createWeaponButton.Height.Set(0, 0.05f);
            _createWeaponButton.Left.Set(0, 0.05f);
            _createWeaponButton.Top.Set(0, 0.8f);

            _backgroundPanel = new UIPanel();
            _backgroundPanel.Width.Set(0, 1f);  // Fill the 0.68f width limit
            _backgroundPanel.Height.Set(0, 1f);

            _screenHeader = new UIText("LifeTime Panel", 0.8f, large: false);
            _screenHeader.HAlign = 0.5f;
            _screenHeader.Top.Set(20f, 0f);
            _screenHeader.TextColor = Color.Gold;

            _lifeTimeSlider = new(0.2f, 0.05f, 0f, 10f, "Lifetime (seconds)");
            _lifeTimeSlider.Value = WorkshopValues.Lifetime;

            _timeline = new ProjectileTimeline();

            _timeline.VAlign = 1f;
            _timeline.HAlign = 1f;
            _actionBlockPicker = new ActionBlockPicker();

            _actionBlockPicker.BlockPicked += (newBlockInstance) =>
            {
                _timeline.AddActionBlock(newBlockInstance);
            };

            _backgroundPanel.Append(_lifeTimeSlider);
            _backgroundPanel.Append(_screenHeader);
            _backgroundPanel.Append(_timeline);

            _actionBlockPicker.HAlign = 0.3f;
            _backgroundPanel.Append(_actionBlockPicker);
            _backgroundPanel.Append(_createWeaponButton);

            Append(_backgroundPanel);
        }

        public override void Update(GameTime gameTime)
        {
            base.Update(gameTime);

            if (_lifeTimeSlider != null)
            {
                WorkshopValues.Lifetime = _lifeTimeSlider.Value;
            }
        }

        private void CreateWeapon()
        {
            WeaponCompiler.SaveGeneratedWeaponCode(WorkshopValues.RuntimeProjectileName, WeaponCompiler.GenerateProjectileCode());
        }
    }
}
