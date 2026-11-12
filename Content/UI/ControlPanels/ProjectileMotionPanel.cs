using Microsoft.Xna.Framework;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Terraria;
using Terraria.GameContent.UI.Elements;
using Terraria.ID;
using Terraria.UI;
using ZensLiveWorkshop.Content.UI.Components;
using ZensLiveWorkshop.Content.UI.Components.Layout;
using ZensLiveWorkshop.Content.Workshop;

namespace ZensLiveWorkshop.Content.UI.ControlPanels
{
    /// <summary>
    /// The control panel responsible for any physics. Holds the sliders for gravity, speed etc..., and on the right
    /// the sprite with its center of mass / facing handles and the Simple / Rigid body switch.
    /// </summary>
    internal class ProjectileMotionPanel : UIElement
    {
        /// <summary>Inner padding of the panel's layout, in pixels.</summary>
        private const float StackPadding = 10f;
        /// <summary>Space between the header and the slider columns.</summary>
        private const float HeaderGap = 8f;
        /// <summary>Extra space between two stacked LinearSliders (added to the list padding).</summary>
        private const float SliderGap = 6f;
        /// <summary>Width of one slider column; the sliders fill it.</summary>
        private const float SliderColumnWidth = 180f;
        /// <summary>Gap between two columns, with a vertical separator in the middle.</summary>
        private const float ColumnGap = 20f;
        private const float SpriteViewWidth = 140f;
        private const float ModeOptionWidth = 100f;
        private const float ModeToggleHeight = 26f;
        private const float BodyButtonWidth = 76f;
        private const float BodyButtonHeight = 24f;
        private const float BodyButtonTextScale = 0.75f;
        private const float InfoTextScale = 0.8f;
        /// <summary>How far (frame px) the center of mass must sit ahead of the area center, along the facing, to count as stable.</summary>
        private const float StableMargin = 0.5f;

        private static readonly string[] ModeOptions = { "Simple", "Rigid body" };

        // KEEP your panel declaration here!
        private UIPanel _backgroundPanel;
        private UIText _screenHeader;
        private StackPanel _layout;
        private Row _columns;

        private LinearSlider _gravitySlider;
        private LinearSlider _velocitySlider;
        private LinearSlider _airDragSlider;
        private LinearSlider _weightSlider;
        private LinearSlider _stabilitySlider;
        private LinearSlider _launchSpinSlider;

        private OptionToggle _modeToggle;
        private UIText _flightHintText;

        private UIImageButton _changeWeaponButton;


        private Row _topRow;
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
            _changeWeaponButton
                .WithSize(Dim.Pct(0.05f), Dim.Pct(0.05f))
                .WithPosition(Dim.Pct(0.95f), Dim.Pct(0.05f));

            _backgroundPanel = UIFactory.Create<UIPanel>(Dim.Fill(), Dim.Fill());

            _gravitySlider = new LinearSlider(0f, 0f, 0, 0.25f, "Gravity").WithWidth(Dim.Fill());
            _velocitySlider = new LinearSlider(0f, 0f, 0, 30f, "Speed").WithWidth(Dim.Fill());
            _airDragSlider = new LinearSlider(0f, 0f, 0.8f, 1f, "Air Drag").WithWidth(Dim.Fill());
            // Rigid body only.
            _weightSlider = new LinearSlider(0f, 0f, 0.1f, 5f, "Weight").WithWidth(Dim.Fill());
            _weightSlider.Decimals = 2;
            _stabilitySlider = new LinearSlider(0f, 0f, 0f, 1f, "Stability").WithWidth(Dim.Fill());
            _stabilitySlider.Decimals = 2;
            _launchSpinSlider = new LinearSlider(0f, 0f, -0.5f, 0.5f, "Launch Spin").WithWidth(Dim.Fill());
            _launchSpinSlider.Decimals = 2;

            SetSliderDefaults();

            // Top offset is set by the stack, so only the alignment is given here.
            _screenHeader = new UIText("Motion Panel", 0.8f, large: false)
                .WithHAlign(0.5f);
            _screenHeader.TextColor = Color.Gold;
            // Everything is laid out in side-by-side columns (the panel is wide but short):
            // three slider columns, then the sprite view and its controls.

            _topRow = new Row(0f) { AutoHeight = false }.WithHeight(Dim.Px(LinearSlider.TotalHeight * 2 + 20));
            _topRow.InsertChild(new SpriteBodyView().WithSize(Dim.Px(SpriteViewWidth), Dim.Fill()));
            _topRow.InsertSpace(StackPadding);
            _topRow.InsertFillingChild(CreateBodyControls());
            _columns = new Row(0f) { AutoHeight = false };
            _columns.AutoHeight = false;
            _columns.InsertChild(CreateSliderColumn(_gravitySlider, _velocitySlider));
            _columns.InsertSpace(ColumnGap, true);
            _columns.InsertChild(CreateSliderColumn(_airDragSlider, _weightSlider));
            _columns.InsertSpace(ColumnGap, true);
            _columns.InsertChild(CreateSliderColumn(_stabilitySlider, _launchSpinSlider));
            _columns.InsertSpace(ColumnGap, true);
            //_columns.InsertChild(new SpriteBodyView().WithSize(Dim.Px(SpriteViewWidth), Dim.Fill()));
            //_columns.InsertSpace(StackPadding);
            //_columns.InsertFillingChild(CreateBodyControls());

            _layout = new StackPanel(StackPadding).WithSize(Dim.Fill(), Dim.Fill());
            _layout.InsertChild(_screenHeader);
            _layout.InsertSpace(HeaderGap);
            _layout.InsertChild(_topRow);
            _layout.InsertFillingChild(_columns);

            _backgroundPanel.Append(_layout);
            // Appended after the full-size stack so the stack doesn't sit on top of it and take its clicks.
            _backgroundPanel.Append(_changeWeaponButton);

            Append(_backgroundPanel);

            ApplyMode();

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
            if (_weightSlider != null)
            {
                WorkshopValues.BodyWeight = _weightSlider.Value;
            }
            if (_stabilitySlider != null)
            {
                WorkshopValues.BodyStability = _stabilitySlider.Value;
            }
            if (_launchSpinSlider != null)
            {
                WorkshopValues.LaunchSpin = _launchSpinSlider.Value;
            }

            _flightHintText?.SetText(FlightHint());
        }

        /// <summary>Mode switch, color-coded legend for the sprite view, a hint about how it will fly, and quick-set buttons.</summary>
        private StackPanel CreateBodyControls()
        {
            StackPanel controls = new StackPanel().WithHeight(Dim.Fill());

            int selectedMode = WorkshopValues.PhysicsMode == ProjectilePhysicsMode.RigidBody ? 1 : 0;
            _modeToggle = new OptionToggle(ModeOptions, selectedMode, ModeOptionWidth, ModeToggleHeight);
            _modeToggle.SelectionChanged += index =>
            {
                WorkshopValues.PhysicsMode = index == 1 ? ProjectilePhysicsMode.RigidBody : ProjectilePhysicsMode.Simple;
                ApplyMode();
            };
            controls.InsertChild(_modeToggle);

            controls.InsertChild(new UIText(
                $"[c/{SpriteBodyView.CenterOfMassColor.Hex3()}:Center of mass]  " +
                $"[c/{SpriteBodyView.FacingColor.Hex3()}:Facing]  " +
                $"[c/{SpriteBodyView.AreaCenterColor.Hex3()}:Area center]", InfoTextScale));

            _flightHintText = new UIText(string.Empty, InfoTextScale);
            controls.InsertChild(_flightHintText);

            Row buttons = new Row(StackPadding);
            buttons.InsertChild(CreateBodyButton("Middle", () => WorkshopValues.CenterOfMass = new Vector2(0.5f, 0.5f)));
            buttons.InsertChild(CreateBodyButton("Centroid", SetCenterOfMassToCentroid));
            buttons.InsertChild(CreateBodyButton("Point up", () => WorkshopValues.SpriteFacing = WorkshopValues.DefaultSpriteFacing));
            controls.InsertChild(buttons);

            return controls;
        }

        private static LabeledButton CreateBodyButton(string text, Action onClick)
        {
            LabeledButton button = new LabeledButton(text, BodyButtonWidth, BodyButtonHeight, BodyButtonTextScale);
            button.OnLeftClick += (evt, element) => onClick();
            return button;
        }

        /// <summary>Puts the center of mass on the center of the opaque pixels (an evenly dense sprite).</summary>
        private static void SetCenterOfMassToCentroid()
        {
            SpriteSilhouette silhouette = CurrentSilhouette;
            if (silhouette == null)
                return;

            WorkshopValues.CenterOfMass = new Vector2(
                silhouette.AreaCentroid.X / silhouette.FrameWidth,
                silhouette.AreaCentroid.Y / silhouette.FrameHeight);
        }

        /// <summary>
        /// One-line prediction. A body flies facing-first when its center of mass is ahead of the area center
        /// (where drag acts on average), the way an arrowhead is heavier than the fletching.
        /// </summary>
        private static string FlightHint()
        {
            if (WorkshopValues.PhysicsMode == ProjectilePhysicsMode.Simple)
                return "Always faces where it's going";

            SpriteSilhouette silhouette = CurrentSilhouette;
            if (silhouette == null)
                return "[c/FFA500:Sprite can't be read: flies like Simple]";

            Vector2 centerOfMass = WorkshopValues.CenterOfMass * new Vector2(silhouette.FrameWidth, silhouette.FrameHeight);
            Vector2 facing = new Vector2(MathF.Cos(WorkshopValues.SpriteFacing), MathF.Sin(WorkshopValues.SpriteFacing));
            float lead = Vector2.Dot(centerOfMass - silhouette.AreaCentroid, facing);

            if (lead > StableMargin)
                return "Straightens out, facing first";
            if (lead < -StableMargin)
                return "Flips around, back first";
            return "Balanced: keeps its spin / tumbles";
        }

        private static SpriteSilhouette CurrentSilhouette =>
            SpriteSilhouette.Get(WorkshopValues.RuntimeProjectileTexturePath, WorkshopValues.ProjectileSpriteCut);

        /// <summary>Weight, Stability and Launch Spin only matter for rigid-body physics.</summary>
        private void ApplyMode()
        {
            bool rigidBody = WorkshopValues.PhysicsMode == ProjectilePhysicsMode.RigidBody;
            _weightSlider.Enabled = rigidBody;
            _stabilitySlider.Enabled = rigidBody;
            _launchSpinSlider.Enabled = rigidBody;
        }

        /// <summary>A fixed-width vertical stack of sliders, separated by <see cref="SliderGap"/>.</summary>
        private static StackPanel CreateSliderColumn(params LinearSlider[] sliders)
        {
            StackPanel column = new StackPanel().WithSize(Dim.Px(SliderColumnWidth), Dim.Fill());
            for (int i = 0; i < sliders.Length; i++)
            {
                if (i > 0)
                    column.InsertSpace(SliderGap);
                column.InsertChild(sliders[i]);
            }
            return column;
        }

        private void SetSliderDefaults()
        {
            _gravitySlider.Value = WorkshopValues.Gravity;
            _velocitySlider.Value = WorkshopValues.SpeedMultiplier;
            _airDragSlider.Value = WorkshopValues.AirDrag;
            _weightSlider.Value = WorkshopValues.BodyWeight;
            _stabilitySlider.Value = WorkshopValues.BodyStability;
            _launchSpinSlider.Value = WorkshopValues.LaunchSpin;
        }
    }
}
