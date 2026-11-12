using Microsoft.Xna.Framework;
using System;
using Terraria.GameContent.UI.Elements;
using Terraria.UI;
using ZensLiveWorkshop.Content.UI;
using ZensLiveWorkshop.Content.UI.Components;
using ZensLiveWorkshop.Content.UI.Components.Layout;
using ZensLiveWorkshop.Content.Workshop;

namespace ZensLiveWorkshop.Content.Previewer
{
    /// <summary>
    /// The previewer's controls: swing interval, projectile frame time, shooting angle and the player's position.
    /// Two layouts of the same controls:
    /// <list type="bullet">
    /// <item>Column (parameterless constructor): the menu previewer's slim column on the right of the box, as it always was
    /// (stage mode decision 4).</item>
    /// <item>Strip (<c>asStrip: true</c>): the arena, a horizontal strip over the top of the uncovered part of the screen
    /// (<see cref="WorkshopUIState"/>): a <see cref="Row"/> of groups (sliders, angle, position, the arena-only
    /// "Auto-swing" toggle). The position buttons move the player and the dummies on the stage (World.StagePlayer,
    /// World.StageDummySystem); the angle is also where auto-swing aims.</item>
    /// </list>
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
        private const float ShootingAngleRadius = 20f;
        private const float LabelScale = 0.8f;
        private const float PositionButtonGap = 10f;

        // Strip layout: the three groups' sizes, in pixels.
        /// <summary>Height the strip needs: two sliders stacked, plus the panel's padding.</summary>
        public const float StripHeight = 2f * LinearSlider.TotalHeight + SliderGap + 2f * StripPadding;
        private const float StripPadding = 12f;
        private const float StripGroupGap = 20f;
        private const float StripSlidersWidth = LinearSlider.DefaultWidth;
        /// <summary>The angle dial plus its label, which CircularSlider draws above itself.</summary>
        private const float StripAngleWidth = 120f;
        private const float StripAngleLabelHeight = 20f;
        private const float StripPositionWidth = 150f;
        private const float StripPositionLabelHeight = 22f;
        /// <summary>The Auto-swing / Show hitboxes checkboxes, stacked.</summary>
        private const float StripTogglesWidth = 160f;
        /// <summary>Room between the two stacked checkboxes (the list's own spacing included).</summary>
        private const float StripToggleGap = 10f;
        /// <summary>Space above the menu column's "Show hitboxes" checkbox.</summary>
        private const float ColumnToggleGap = 20f;

        private readonly bool _asStrip;

        private CircularSlider _shootingAngleSlider;
        private LinearSlider _swingIntervalSlider;
        private LinearSlider _frameTimeSlider;

        /// <summary>The menu previewer's column.</summary>
        public PreviewerControlPanel() : this(asStrip: false)
        {
        }

        /// <param name="asStrip">True = the arena's horizontal strip, false = the menu previewer's column.</param>
        public PreviewerControlPanel(bool asStrip)
        {
            _asStrip = asStrip;
        }

        public override void OnInitialize()
        {
            _swingIntervalSlider = new LinearSlider(0f, 0f, MinSwingIntervalTicks, MaxSwingIntervalTicks, "Swing Interval");
            _swingIntervalSlider.Decimals = 0;
            _swingIntervalSlider.Value = WorkshopValues.SwingInterval;

            _frameTimeSlider = new LinearSlider(0f, 0f, MinFrameTicks, MaxFrameTicks, "Frame time (ticks)");
            _frameTimeSlider.Decimals = 0;
            _frameTimeSlider.Value = WorkshopValues.ProjectileFrameTicks;

            _shootingAngleSlider = new CircularSlider(0, 0, ShootingAngleRadius, "Shooting Angle");

            UIPanel background = UIFactory.Create<UIPanel>(Dim.Fill(), Dim.Fill());
            background.Append(_asStrip ? BuildStrip() : BuildColumn());
            Append(background);
        }

        /// <summary>The menu layout, unchanged: everything stacked in one column.</summary>
        private StackPanel BuildColumn()
        {
            StackPanel stackPanel = new StackPanel(10).WithSize(Dim.Fill(), Dim.Fill());

            // Both drive whole numbers, and fill the (slim) panel instead of the default 200px.
            _swingIntervalSlider.WithWidth(Dim.Fill());
            _frameTimeSlider.WithWidth(Dim.Fill());
            _shootingAngleSlider.WithHAlign(0.5f);

            UIText header = new UIText("Previewer Controls", LabelScale, large: false)
                .WithTop(Dim.Px(20f))
                .WithHAlign(0.5f);
            header.TextColor = Color.Azure;

            stackPanel.InsertChild(header);
            stackPanel.InsertSpace(20f);
            stackPanel.InsertChild(_swingIntervalSlider);
            stackPanel.InsertSpace(SliderGap);
            stackPanel.InsertChild(_frameTimeSlider);
            stackPanel.InsertSpace(50f, true);
            stackPanel.InsertChild(_shootingAngleSlider);
            stackPanel.InsertSpace(30f);
            stackPanel.InsertChild(CreatePositionLabel());
            stackPanel.InsertChild(CreatePositionButtons());
            stackPanel.InsertSpace(ColumnToggleGap);
            stackPanel.InsertChild(CreateShowHitboxesCheckbox());
            return stackPanel;
        }

        /// <summary>The arena layout: a row of three groups, spread over the strip and centred vertically.</summary>
        private Row BuildStrip()
        {
            Row row = new Row(StripGroupGap, RowArrangement.SpreadEvenly) { AutoHeight = false }
                .WithHeight(Dim.Fill());

            // Sliders: the two stacked at their default width.
            StackPanel sliders = new StackPanel(SliderGap)
                .WithSize(Dim.Px(StripSlidersWidth), Dim.Px(2f * LinearSlider.TotalHeight + SliderGap))
                .WithVAlign(0.5f);
            sliders.InsertChild(_swingIntervalSlider);
            sliders.InsertChild(_frameTimeSlider);

            // Angle: the dial at the bottom of its group, its label (drawn above the dial) inside the group.
            UIElement angle = UIFactory.Create<UIElement>(Dim.Px(StripAngleWidth), Dim.Px(2f * ShootingAngleRadius + StripAngleLabelHeight))
                .WithVAlign(0.5f);
            _shootingAngleSlider.WithAlign(0.5f, 1f);
            angle.Append(_shootingAngleSlider);

            // Position: label over the three buttons (the buttons' row takes the buttons' height, AutoHeight).
            Row positionButtons = CreatePositionButtons();
            StackPanel position = new StackPanel()
                .WithSize(Dim.Px(StripPositionWidth), Dim.Px(StripPositionLabelHeight + positionButtons.Height.Pixels))
                .WithVAlign(0.5f);
            position.InsertChild(CreatePositionLabel().WithHeight(Dim.Px(StripPositionLabelHeight)));
            position.InsertChild(positionButtons);

            // Toggles: swinging (stage mode decision 1: off by default = click the stage to swing) over the hitbox debug view.
            Checkbox autoSwing = new Checkbox("Auto-swing", WorkshopValues.StageAutoSwing);
            autoSwing.CheckedChanged += isChecked => WorkshopValues.StageAutoSwing = isChecked;
            StackPanel toggles = new StackPanel()
                .WithSize(Dim.Px(StripTogglesWidth), Dim.Px(2f * Checkbox.DefaultHeight + StripToggleGap))
                .WithVAlign(0.5f);
            toggles.InsertChild(autoSwing);
            toggles.InsertChild(CreateShowHitboxesCheckbox());

            row.InsertChild(sliders);
            row.InsertChild(angle);
            row.InsertChild(position);
            row.InsertChild(toggles);
            return row;
        }

        /// <summary>The "Show hitboxes" debug view: outlines the projectiles' collision boxes in flight (WorkshopValues.ShowHitboxes).</summary>
        private static Checkbox CreateShowHitboxesCheckbox()
        {
            Checkbox showHitboxes = new Checkbox("Show hitboxes", WorkshopValues.ShowHitboxes);
            showHitboxes.CheckedChanged += isChecked => WorkshopValues.ShowHitboxes = isChecked;
            return showHitboxes;
        }

        private static UIText CreatePositionLabel()
        {
            UIText label = new UIText("Player position", LabelScale, large: false);
            label.TextColor = Color.Azure;
            return label;
        }

        /// <summary>Left / Center / Right: where the player stands (menu previewer box, arena stage).</summary>
        private static Row CreatePositionButtons()
        {
            Row buttons = new Row(PositionButtonGap, RowArrangement.SpreadEvenly);
            buttons.InsertChild(CreatePositionButton(PlayerModelPosition.Left));
            buttons.InsertChild(CreatePositionButton(PlayerModelPosition.Center));
            buttons.InsertChild(CreatePositionButton(PlayerModelPosition.Right));
            return buttons;
        }

        private static UIImageButton CreatePositionButton(PlayerModelPosition position)
        {
            UIImageButton button = new UIImageButton(TextureFetcher.RemoveLaneButton);
            button.OnLeftClick += (evt, element) => WorkshopValues.PlayerModelPosition = position;
            return button;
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
