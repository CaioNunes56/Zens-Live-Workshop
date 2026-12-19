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
    /// The previewer's controls: projectile frame time, shooting angle and the player's position (the swing length is the
    /// weapon's Use time, in the Stats panel: UI.ControlPanels.ItemStatsPanel).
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
        /// <summary>Extra space between two stacked LinearSliders (added to the list padding).</summary>
        private const float SliderGap = 6f;
        private const float ShootingAngleRadius = 20f;
        private const float LabelScale = 0.8f;
        private const float PositionButtonGap = 10f;

        // Strip layout: the groups' sizes, in pixels.
        /// <summary>The checkboxes of the strip's toggles group, top to bottom. Its length sets the strip's height.</summary>
        private static readonly Func<Checkbox>[] StripToggles =
        {
            CreateAutoSwingCheckbox, CreateShowHitboxesCheckbox, CreateShowDamageAreaCheckbox, CreatePushableCheckbox,
        };

        /// <summary>The toggles group's height: the checkboxes and the gaps between them (as StackPanel.ContentHeight adds them).</summary>
        private static float StripTogglesHeight =>
            (StripToggles.Length * Checkbox.DefaultHeight) + ((StripToggles.Length - 1) * StackPanel.DefaultChildGap);

        /// <summary>
        /// Room inside the strip for its tallest group (each group is sized from its content and centred): at least two
        /// stacked sliders (the strip's height before), more when the toggles need it, so a new toggle grows the strip
        /// instead of being cut off at its bottom (pattern ui-text-fit.md).
        /// </summary>
        private static float StripContentHeight => Math.Max((2f * LinearSlider.TotalHeight) + SliderGap, StripTogglesHeight);

        /// <summary>Height the strip needs: its content plus the panel's padding.</summary>
        public static float StripHeight => StripContentHeight + (2f * StripPadding);
        private const float StripPadding = 12f;
        private const float StripGroupGap = 20f;
        private const float StripSlidersWidth = LinearSlider.DefaultWidth;
        /// <summary>The angle dial plus its label, which CircularSlider draws above itself.</summary>
        private const float StripAngleWidth = 120f;
        private const float StripAngleLabelHeight = 20f;
        private const float StripPositionWidth = 150f;
        private const float StripPositionLabelHeight = 22f;
        /// <summary>Space above the menu column's "Show hitboxes" checkbox.</summary>
        private const float ColumnToggleGap = 20f;

        private readonly bool _asStrip;

        private CircularSlider _shootingAngleSlider;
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
            // A short previewer box would otherwise cut the last controls off: scroll instead (pattern ui-text-fit.md).
            stackPanel.EnableScrolling();

            // Drives whole numbers, and fills the (slim) panel instead of the default 200px.
            _frameTimeSlider.WithWidth(Dim.Fill());
            _shootingAngleSlider.WithHAlign(0.5f);

            UIText header = new UIText("Previewer Controls", LabelScale, large: false)
                .WithTop(Dim.Px(20f))
                .WithHAlign(0.5f);
            header.TextColor = Color.Azure;

            stackPanel.InsertChild(header);
            stackPanel.InsertSpace(20f);
            stackPanel.InsertChild(_frameTimeSlider);
            stackPanel.InsertSpace(50f, true);
            stackPanel.InsertChild(_shootingAngleSlider);
            stackPanel.InsertSpace(30f);
            stackPanel.InsertChild(CreatePositionLabel());
            stackPanel.InsertChild(CreatePositionButtons());
            stackPanel.InsertSpace(ColumnToggleGap);
            stackPanel.InsertChild(CreateShowHitboxesCheckbox());
            stackPanel.InsertChild(CreateShowDamageAreaCheckbox());
            return stackPanel;
        }

        /// <summary>The arena layout: a row of three groups, spread over the strip and centred vertically.</summary>
        private Row BuildStrip()
        {
            // SpreadEvenly ignores the padding (equal gaps around the groups); StripGroupGap is kept for a Stack layout.
            Row row = new Row(StripGroupGap, RowArrangement.SpreadEvenly) { AutoHeight = false }
                .WithHeight(Dim.Fill());

            // Each group is a StackPanel without inner padding (its constructor argument is padding on all four sides,
            // not a gap between children), sized from its content: the children plus the gaps between them
            // (StackPanel.ContentHeight). Its inner list clips, so a hand-summed height that forgets the gaps cuts the
            // last child off.
            // Sliders: the frame time slider at its default width.
            StackPanel sliders = new StackPanel();
            _frameTimeSlider.WithWidth(Dim.Fill());
            sliders.InsertChild(_frameTimeSlider);
            sliders.WithSize(Dim.Px(StripSlidersWidth), Dim.Px(sliders.ContentHeight)).WithVAlign(0.5f);

            // Angle: the dial at the bottom of its group, its label (drawn above the dial) inside the group.
            UIElement angle = UIFactory.Create<UIElement>(Dim.Px(StripAngleWidth), Dim.Px(2f * ShootingAngleRadius + StripAngleLabelHeight))
                .WithVAlign(0.5f);
            _shootingAngleSlider.WithAlign(0.5f, 1f);
            angle.Append(_shootingAngleSlider);

            // Position: label over the three buttons (the buttons' row takes the buttons' height, AutoHeight).
            StackPanel position = new StackPanel();
            position.InsertChild(CreatePositionLabel().WithHeight(Dim.Px(StripPositionLabelHeight)));
            position.InsertChild(CreatePositionButtons());
            position.WithSize(Dim.Px(StripPositionWidth), Dim.Px(position.ContentHeight)).WithVAlign(0.5f);

            // Toggles (StripToggles), as wide as the longest label and as tall as all of them: the strip's height includes it.
            StackPanel toggles = new StackPanel();
            float togglesWidth = 0f;
            foreach (Func<Checkbox> create in StripToggles)
            {
                Checkbox toggle = create();
                togglesWidth = Math.Max(togglesWidth, toggle.FullWidth);
                toggles.InsertChild(toggle);
            }
            toggles.WithSize(Dim.Px(togglesWidth), Dim.Px(toggles.ContentHeight)).WithVAlign(0.5f);

            row.InsertChild(sliders);
            row.InsertChild(angle);
            row.InsertChild(position);
            row.InsertChild(toggles);
            return row;
        }

        /// <summary>Swinging in the arena (stage mode decision 1: off by default = click the stage to swing).</summary>
        private static Checkbox CreateAutoSwingCheckbox()
        {
            Checkbox autoSwing = new Checkbox("Auto-swing", WorkshopValues.StageAutoSwing);
            autoSwing.CheckedChanged += isChecked => WorkshopValues.StageAutoSwing = isChecked;
            return autoSwing;
        }

        /// <summary>Push Block tests: the dummies fly, land and come back (arena only, so only in the strip).</summary>
        private static Checkbox CreatePushableCheckbox()
        {
            Checkbox pushable = new Checkbox("Dummies can be pushed", WorkshopValues.DummiesPushable);
            pushable.CheckedChanged += isChecked => WorkshopValues.DummiesPushable = isChecked;
            return pushable;
        }

        /// <summary>The "Show hitboxes" debug view: outlines the projectiles' collision boxes in flight (WorkshopValues.ShowHitboxes).</summary>
        private static Checkbox CreateShowHitboxesCheckbox()
        {
            Checkbox showHitboxes = new Checkbox("Show hitboxes", WorkshopValues.ShowHitboxes);
            showHitboxes.CheckedChanged += isChecked => WorkshopValues.ShowHitboxes = isChecked;
            return showHitboxes;
        }

        /// <summary>The "Show damage area" view: draws the projectiles' splash areas in flight (WorkshopValues.ShowDamageArea).</summary>
        private static Checkbox CreateShowDamageAreaCheckbox()
        {
            Checkbox showArea = new Checkbox("Show damage area", WorkshopValues.ShowDamageArea);
            showArea.CheckedChanged += isChecked => WorkshopValues.ShowDamageArea = isChecked;
            return showArea;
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
