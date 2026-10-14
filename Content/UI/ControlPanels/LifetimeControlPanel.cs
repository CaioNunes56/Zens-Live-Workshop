using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using Terraria;
using Terraria.GameContent.UI.Elements;
using Terraria.Localization;
using Terraria.UI;
using ZensLiveWorkshop.Content.CodeGeneration;
using ZensLiveWorkshop.Content.UI.BlockPicker;
using ZensLiveWorkshop.Content.UI.Components;
using ZensLiveWorkshop.Content.Workshop;

namespace ZensLiveWorkshop.Content.UI.ControlPanels
{
    internal class LifetimeControlPanel : UIElement
    {
        // KEEP your panel declaration here!
        private UIPanel _backgroundPanel;
        private UIText _screenHeader;
        private LinearSlider _lifeTimeSlider;
        private ActionBlockPicker _actionBlockPicker;
        private UIImageButton _createWeaponButton;

        public override void OnInitialize()
        {
            _createWeaponButton = new UIImageButton(TextureFetcher.CreateWeaponButton);

            _createWeaponButton.OnLeftClick += (evt, element) =>
            {
                CreateWeapon();
            };
            _createWeaponButton
                .WithSize(Dim.Pct(0.05f), Dim.Pct(0.05f))
                .WithPosition(Dim.Pct(0.05f), Dim.Pct(0.8f));

            _backgroundPanel = UIFactory.Create<UIPanel>(Dim.Fill(), Dim.Fill());

            _screenHeader = new UIText("LifeTime Panel", 0.8f, large: false)
                .WithTop(Dim.Px(20f))
                .WithHAlign(0.5f);
            _screenHeader.TextColor = Color.Gold;

            _lifeTimeSlider = new(0.2f, 0.05f, 0f, 10f, "Lifetime (seconds)");
            _lifeTimeSlider.Value = WorkshopValues.Lifetime;

            _actionBlockPicker = new ActionBlockPicker();

            _backgroundPanel.Append(_lifeTimeSlider);
            _backgroundPanel.Append(_screenHeader);
        

            _actionBlockPicker.WithHAlign(0.3f);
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
