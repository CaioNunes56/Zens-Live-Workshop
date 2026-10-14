using Microsoft.Xna.Framework;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Terraria.GameContent.UI.Elements;
using Terraria.ModLoader.UI;
using Terraria.UI;
using ZensLiveWorkshop.Content.UI;
using ZensLiveWorkshop.Content.UI.Components;
using ZensLiveWorkshop.Content.UI.Components.Layout;
using ZensLiveWorkshop.Content.Workshop;

namespace ZensLiveWorkshop.Content.Previewer
{
    /// <summary>
    /// The control panel found inside the previewer window. Used to control the character and its position.
    /// </summary>
    internal class PreviewerControlPanel : UIElement
    {
        private UIPanel _backgroundPanel;
        private UIText _screenHeader;
        private StackPanel _stackPanel;
        private Row _playerModelPositions;
        private CircularSlider _shootingAngleSlider;
        private LinearSlider _swingIntervalSlider;

        public override void OnInitialize()
        {
            _playerModelPositions = new Row(10, RowArrangement.SpreadEvenly);
            UIImageButton leftSide = new UIImageButton(TextureFetcher.RemoveLaneButton);
            leftSide.OnLeftClick += (evt, element) =>
            {
                WorkshopValues.PlayerModelPosition = PlayerModelPosition.Left;
            };
            UIImageButton center = new UIImageButton(TextureFetcher.RemoveLaneButton);
            center.OnLeftClick += (evt, element) =>
            {
                WorkshopValues.PlayerModelPosition = PlayerModelPosition.Center;
            };
            UIImageButton rightSide = new UIImageButton(TextureFetcher.RemoveLaneButton);
            rightSide.OnLeftClick += (evt, element) =>
            {
                WorkshopValues.PlayerModelPosition = PlayerModelPosition.Right;
            };

            _playerModelPositions.InsertChild(leftSide);
            _playerModelPositions.InsertChild(center);
            _playerModelPositions.InsertChild(rightSide);

            _stackPanel = new StackPanel(10).WithSize(Dim.Fill(), Dim.Fill());

            _backgroundPanel = UIFactory.Create<UIPanel>(Dim.Fill(), Dim.Fill());

            _shootingAngleSlider = new CircularSlider(0, 0, 20, "Shooting Angle");

            Row angleSliderWrapper = new Row(10, RowArrangement.SpreadEvenly);
            angleSliderWrapper.InsertChild(_shootingAngleSlider);

            _swingIntervalSlider = new LinearSlider(0.8f, 0, 2, 40f, "Swing Interval");

            _screenHeader = new UIText("Previewer Controls", 0.8f, large: false)
                .WithTop(Dim.Px(20f))
                .WithHAlign(0.5f);
            _screenHeader.TextColor = Color.Azure;

            UIText playerPositionsLabel = new UIText("Preview player position", 0.8f, large: false);
            playerPositionsLabel.TextColor = Color.Azure;

            _stackPanel.InsertChild(_screenHeader);
            _stackPanel.InsertSpace(20f);
            _stackPanel.InsertChild(_swingIntervalSlider);
            _stackPanel.InsertSpace(50f, true);
            _stackPanel.InsertChild(_shootingAngleSlider);
            _stackPanel.InsertSpace(30f);
            _stackPanel.InsertChild(playerPositionsLabel);
            _stackPanel.InsertChild(_playerModelPositions);

            _backgroundPanel.Append(_stackPanel);
            Append(_backgroundPanel);
        }

        public override void Update(GameTime gameTime)
        {
            base.Update(gameTime);

            if (_swingIntervalSlider != null)
            {
                WorkshopValues.SwingInterval = (int)Math.Round(_swingIntervalSlider.Value);
            }
            if (_shootingAngleSlider != null)
            {
                WorkshopValues.PreviewerShootingAngle = new Vector2(MathF.Cos(_shootingAngleSlider.CurrentAngle), MathF.Sin(_shootingAngleSlider.CurrentAngle));
            }
        }
    }
}
