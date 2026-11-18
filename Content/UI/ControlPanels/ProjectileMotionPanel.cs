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
using ZensLiveWorkshop.Content.Parameters;
using ZensLiveWorkshop.Content.Workshop;
using ZensLiveWorkshop.Content.Workshop.ControlPanelSettings;

namespace ZensLiveWorkshop.Content.UI.ControlPanels
{
    /// <summary>
    /// The control panel responsible for any physics. Top: the projectile's own sprite in a <see cref="SpriteBodyEditor"/>
    /// (the sprite view with its "Edit mode" switch, Physics / Hitbox: the center of mass / facing handles with the
    /// "Physics" Simple / Rigid body switch, or the resizable collision box with its Auto / Full frame buttons; the
    /// same editor a Transform Block uses for the sprite it switches to). Below:
    /// the sliders (gravity, speed...) in three columns inside a titled <see cref="GroupBox"/>, as tall as the sliders
    /// (not stretched to the panel's bottom, so the column separators end with them).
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
        /// <summary>Height of the sprite editor at the top: two slider heights and room for its switches.</summary>
        private const float BodyEditorHeight = (LinearSlider.TotalHeight * 2) + 60f;
        private const string SlidersTitle = "Flight";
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

        private UIImageButton _changeWeaponButton;


        private SpriteBodyEditor _bodyEditor;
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

            // Greyed out while an automation lane drives them (Speed and Launch Spin are read at launch only: never bound).
            ParameterSet flight = WorkshopValues.Motion.Settings;
            AutomationLock.AttachTo(_gravitySlider, flight, MotionSettings.GravityParameter, null);
            AutomationLock.AttachTo(_airDragSlider, flight, MotionSettings.AirDragParameter, null);
            AutomationLock.AttachTo(_weightSlider, flight, MotionSettings.WeightParameter, null);
            AutomationLock.AttachTo(_stabilitySlider, flight, MotionSettings.StabilityParameter, null);

            SetSliderDefaults();

            // Top offset is set by the stack, so only the alignment is given here.
            _screenHeader = new UIText("Motion Panel", 0.8f, large: false)
                .WithHAlign(0.5f);
            _screenHeader.TextColor = Color.Gold;

            // Top: the projectile's own sprite, its physics handles or hitbox and their controls.
            _bodyEditor = new SpriteBodyEditor(WorkshopSpriteBody.Instance, SpriteViewWidth, showPhysicsModel: true)
                .WithSize(Dim.Fill(), Dim.Px(BodyEditorHeight));
            _bodyEditor.PhysicsModelChanged += ApplyMode;

            // Bottom: the three slider columns in a titled box. The row is as tall as its columns (AutoHeight: the
            // columns have pixel heights), so the separators between them end with the sliders.
            _columns = new Row(0f);
            _columns.InsertChild(CreateSliderColumn(_gravitySlider, _velocitySlider));
            _columns.InsertSpace(ColumnGap, true);
            _columns.InsertChild(CreateSliderColumn(_airDragSlider, _weightSlider));
            _columns.InsertSpace(ColumnGap, true);
            _columns.InsertChild(CreateSliderColumn(_stabilitySlider, _launchSpinSlider));

            GroupBox sliders = new GroupBox(SlidersTitle).WithWidth(Dim.Fill());
            sliders.InsertChild(_columns);
            sliders.FitHeight();

            _layout = new StackPanel(StackPadding).WithSize(Dim.Fill(), Dim.Fill());
            _layout.InsertChild(_screenHeader);
            _layout.InsertSpace(HeaderGap);
            _layout.InsertChild(_bodyEditor);
            _layout.InsertSpace(HeaderGap);
            _layout.InsertChild(sliders);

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

        }

        /// <summary>Weight, Stability and Launch Spin only matter for rigid-body physics.</summary>
        private void ApplyMode()
        {
            bool rigidBody = WorkshopValues.PhysicsMode == ProjectilePhysicsMode.RigidBody;
            _weightSlider.Enabled = rigidBody;
            _stabilitySlider.Enabled = rigidBody;
            _launchSpinSlider.Enabled = rigidBody;
        }

        /// <summary>A fixed-width vertical stack of sliders, separated by <see cref="SliderGap"/>, exactly as tall as they are.</summary>
        private static StackPanel CreateSliderColumn(params LinearSlider[] sliders)
        {
            StackPanel column = new StackPanel().WithWidth(Dim.Px(SliderColumnWidth));
            for (int i = 0; i < sliders.Length; i++)
            {
                if (i > 0)
                    column.InsertSpace(SliderGap);
                column.InsertChild(sliders[i]);
            }
            column.Height.Set(column.ContentHeight, 0f);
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
