using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using Terraria;
using Terraria.GameContent.UI.Elements;
using Terraria.Localization;
using Terraria.UI;
using ZensLiveWorkshop.Content.DataControl;
using ZensLiveWorkshop.Content.UIComponents;
using ZensLiveWorkshop.Content.UIComponents.ActionBlocks;




namespace ZensLiveWorkshop.Content.Widgets.ControlPanels
{
    internal class TempControlPanel : UIElement
    {
        // KEEP your panel declaration here!
        public UIPanel BackgroundPanel;
        public UIText ScreenHeader;
        private CustomSlider lifeTimeSlider;
        private ProjectileTimeline timeline;
        private ActionBlockPicker actionBlockPicker;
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

            BackgroundPanel = new UIPanel();
            BackgroundPanel.Width.Set(0, 1f);  // Fill the 0.68f width limit
            BackgroundPanel.Height.Set(0, 1f);

            ScreenHeader = new UIText("LifeTime Panel", 0.8f, large: false);
            ScreenHeader.HAlign = 0.5f;
            ScreenHeader.Top.Set(20f, 0f);
            ScreenHeader.TextColor = Color.Gold;

            lifeTimeSlider = new(0.2f, 0.05f, 0f, 10f, "Lifetime (seconds)");
            lifeTimeSlider.Value = WorkshopValues.LIFETIME;

            timeline = new ProjectileTimeline();

            timeline.VAlign = 1f;
            timeline.HAlign = 1f;
            actionBlockPicker = new ActionBlockPicker();



            actionBlockPicker.OnBlockPicked += (newBlockInstance) =>
            {

                timeline.AddActionBlock(newBlockInstance);
            };

            BackgroundPanel.Append(lifeTimeSlider);
            BackgroundPanel.Append(ScreenHeader);
            BackgroundPanel.Append(timeline);

            actionBlockPicker.HAlign = 0.3f;
            BackgroundPanel.Append(actionBlockPicker);
            BackgroundPanel.Append(_createWeaponButton);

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

        private void CreateWeapon()
        {
            WeaponCompiler.SaveGeneratedWeaponCode(WorkshopValues.RUNTIME_PROJECTILE_NAME, WeaponCompiler.GenerateProjectileCode());
        }  

    }

}
