using Microsoft.Xna.Framework;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Terraria.GameContent.UI.Elements;
using Terraria.ModLoader.UI;
using Terraria.UI;
using ZensLiveWorkshop.Content.DataControl;
using ZensLiveWorkshop.Content.UIComponents;
using ZensLiveWorkshop.Content.UIComponents.OrganizationalComponents;

namespace ZensLiveWorkshop.Content.Widgets.ControlPanels
{


    /// <summary>
    /// The control panel found inside the previewer window. Used to control the character and its position.
    /// </summary>
    internal class PreviewerControlPanel : UIElement
    {

        
        private UIPanel BackgroundPanel;
        private UIText ScreenHeader;
        private StackPanel StackPanel;
        private Row PlayerModelPositions;
        private CircularSlider shootingAngleSlider;
  

        private CustomSlider swingIntervalSlider;


        public override void OnInitialize()
        {

            PlayerModelPositions = new Row(10);
            UIImageButton leftSide = new UIImageButton(TextureFetcher.RemoveLaneButton);
            leftSide.OnLeftClick += (evt, element) =>
            {
                WorkshopValues.PLAYER_MODEL_POSITION = PlayerModelPosition.Left;
            };
            UIImageButton center = new UIImageButton(TextureFetcher.RemoveLaneButton);
            center.OnLeftClick += (evt, element) =>
            {
                WorkshopValues.PLAYER_MODEL_POSITION = PlayerModelPosition.Center;
            };
            UIImageButton rightSide = new UIImageButton(TextureFetcher.RemoveLaneButton);
            rightSide.OnLeftClick += (evt, element) =>
            {
                WorkshopValues.PLAYER_MODEL_POSITION = PlayerModelPosition.Right;
            };

            PlayerModelPositions.InsertChild(leftSide);
            PlayerModelPositions.InsertChild(center);
            PlayerModelPositions.InsertChild(rightSide);

            




            StackPanel = new StackPanel(10);
            StackPanel.Width.Set(0, 1f);
            StackPanel.Height.Set(0, 1f);


            BackgroundPanel = new UIPanel();
            BackgroundPanel.Width.Set(0, 1f);
            BackgroundPanel.Height.Set(0, 1f);

            shootingAngleSlider = new CircularSlider(0, 0, 20, "Shooting Angle");

            Row angleSliderWrapper = new Row(10);
            angleSliderWrapper.InsertChild(shootingAngleSlider);


            swingIntervalSlider = new CustomSlider(0.8f, 0, 2, 40f, "Swing Interval");
            

            ScreenHeader = new UIText("Previewer Controls", 0.8f, large: false);
            ScreenHeader.HAlign = 0.5f;
            ScreenHeader.Top.Set(20f, 0f);
            ScreenHeader.TextColor = Color.Azure;


            UIText playerPositionsLabel = new UIText("Preview player position", 0.8f, large: false);
            playerPositionsLabel.TextColor = Color.Azure;


            StackPanel.InsertChild(ScreenHeader);
            StackPanel.insertSpace(20f);
            StackPanel.InsertChild(swingIntervalSlider);
            StackPanel.insertSpace(50f, true);
            StackPanel.InsertChild(shootingAngleSlider);
            StackPanel.insertSpace(30f);
            StackPanel.InsertChild(playerPositionsLabel);
            StackPanel.InsertChild(PlayerModelPositions);








            BackgroundPanel.Append(StackPanel);
            Append(BackgroundPanel);
        }

        public override void Update(GameTime gameTime)
        {
            base.Update(gameTime);

            if (swingIntervalSlider != null)
            {
                WorkshopValues.SWING_INTERVAL = (int)Math.Round(swingIntervalSlider.Value);
            }
            if (shootingAngleSlider != null)
            {
                WorkshopValues.PREVIEWER_SHOOTING_ANGLE =  new Vector2(MathF.Cos(shootingAngleSlider.CurrentAngle), MathF.Sin(shootingAngleSlider.CurrentAngle));
            }

        }
    }
}
