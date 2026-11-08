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
        /// <summary>Range of the projectile "Frame time" slider, in ticks (1/60 s) per animation frame.</summary>
        private const float MinFrameTicks = 1f;
        private const float MaxFrameTicks = 30f;
        /// <summary>Range of the "Swing Interval" slider, in ticks (1/60 s) between swings: up to 3 seconds.</summary>
        private const float MinSwingIntervalTicks = 2f;
        private const float MaxSwingIntervalTicks = 180f;
        /// <summary>Extra space between two stacked LinearSliders (added to the list padding).</summary>
        private const float SliderGap = 6f;

        private UIPanel _backgroundPanel;
        private UIText _screenHeader;
        private StackPanel _stackPanel;
        private Row _playerModelPositions;
        private CircularSlider _shootingAngleSlider;
        private LinearSlider _swingIntervalSlider;
        private LinearSlider _frameTimeSlider;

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

            _shootingAngleSlider = new CircularSlider(0, 0, 20, "Shooting Angle")
                .WithHAlign(0.5f);

            // Both drive whole numbers, and fill the (slim) panel instead of the default 200px.
            _swingIntervalSlider = new LinearSlider(0f, 0f, MinSwingIntervalTicks, MaxSwingIntervalTicks, "Swing Interval").WithWidth(Dim.Fill());
            _swingIntervalSlider.Decimals = 0;
            _swingIntervalSlider.Value = WorkshopValues.SwingInterval;

            _frameTimeSlider = new LinearSlider(0f, 0f, MinFrameTicks, MaxFrameTicks, "Frame time (ticks)").WithWidth(Dim.Fill());
            _frameTimeSlider.Decimals = 0;
            _frameTimeSlider.Value = WorkshopValues.ProjectileFrameTicks;

            _screenHeader = new UIText("Previewer Controls", 0.8f, large: false)
                .WithTop(Dim.Px(20f))
                .WithHAlign(0.5f);
            _screenHeader.TextColor = Color.Azure;

            UIText playerPositionsLabel = new UIText("Preview player position", 0.8f, large: false);
            playerPositionsLabel.TextColor = Color.Azure;

            _stackPanel.InsertChild(_screenHeader);
            _stackPanel.InsertSpace(20f);
            _stackPanel.InsertChild(_swingIntervalSlider);
            _stackPanel.InsertSpace(SliderGap);
            _stackPanel.InsertChild(_frameTimeSlider);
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
            if (_frameTimeSlider != null)
            {
                WorkshopValues.ProjectileFrameTicks = Math.Max((int)MinFrameTicks, (int)Math.Round(_frameTimeSlider.Value));
            }
            if (_shootingAngleSlider != null)
            {
                WorkshopValues.PreviewerShootingAngle = new Vector2(MathF.Cos(_shootingAngleSlider.CurrentAngle), MathF.Sin(_shootingAngleSlider.CurrentAngle));
            }
        }
    }
}
