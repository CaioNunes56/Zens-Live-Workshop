using Microsoft.Xna.Framework;
using System;
using Terraria;
using Terraria.GameContent.UI.Elements;
using Terraria.UI;
using ZensLiveWorkshop.Content.UI.Components;
using ZensLiveWorkshop.Content.UI.Components.Layout;
using ZensLiveWorkshop.Content.Workshop;

namespace ZensLiveWorkshop.Content.UI.ControlPanels
{
    /// <summary>
    /// A sprite's body editor: the <see cref="SpriteBodyView"/> on the left and, beside it, the "Edit mode:" switch
    /// (Physics / Hitbox) with the chosen mode's controls. Physics: optionally the "Physics:" Simple / Rigid body switch
    /// (projectile-wide, so only where the projectile's own sprite is edited), the colour legend, how it will fly and the
    /// Middle / Centroid / Point up buttons. Hitbox: the legend, the box's size, how to edit it and the Auto / Full frame
    /// buttons. Everything edits one <see cref="ISpriteBodyTarget"/>: the motion panel edits the projectile's own sprite,
    /// a Transform Block's settings the sprite it switches to (in a <see cref="SpriteBodyPopup"/>). The size is the
    /// caller's; the view takes <c>viewWidth</c> and the full height.
    /// </summary>
    internal class SpriteBodyEditor : UIElement
    {
        /// <summary>Space between the view and the controls, and between buttons.</summary>
        private const float Gap = 10f;
        private const float ToggleHeight = 26f;
        /// <summary>Width of each option of the two switches in the motion panel.</summary>
        public const float DefaultOptionWidth = 100f;
        private const float BodyButtonWidth = 76f;
        private const float BodyButtonHeight = 24f;
        private const float BodyButtonTextScale = 0.75f;
        private const float InfoTextScale = 0.8f;
        /// <summary>Space between the view switch and the controls of the chosen mode.</summary>
        private const float ViewToggleGap = 6f;
        /// <summary>How far (frame px) the center of mass must sit ahead of the area center, along the facing, to count as stable.</summary>
        private const float StableMargin = 0.5f;
        /// <summary>Labels in front of the two switches, so the sprite view's mode isn't mistaken for the physics model.</summary>
        private const string ViewToggleLabel = "Edit mode:";
        private const string ModeToggleLabel = "Physics:";
        private const float ToggleLabelTextScale = 0.85f;
        /// <summary>Width of a switch's label, the same for both so the two switches line up.</summary>
        private const float ToggleLabelWidth = 84f;

        private static readonly string[] ModeOptions = { "Simple", "Rigid body" };
        /// <summary>The sprite view's modes, in <see cref="BodyViewMode"/> order.</summary>
        private static readonly string[] ViewOptions = { "Physics", "Hitbox" };

        /// <summary>The view's mode survives the editor being rebuilt (every menu switch, every popup): UI state, not a weapon setting.</summary>
        private static BodyViewMode _viewMode = BodyViewMode.Physics;

        private readonly ISpriteBodyTarget _target;
        private readonly SpriteBodyView _view;
        private readonly UIElement _bodyContent;
        private readonly StackPanel _physicsControls;
        private readonly StackPanel _hitboxControls;
        private UIText _flightHintText;
        private UIText _hitboxText;

        /// <summary>The user switched Simple / Rigid body (only with <c>showPhysicsModel</c>); WorkshopValues.PhysicsMode is already set.</summary>
        public event Action PhysicsModelChanged;

        /// <param name="target">The sprite to edit.</param>
        /// <param name="viewWidth">Width of the sprite view on the left.</param>
        /// <param name="showPhysicsModel">True to offer the projectile-wide Simple / Rigid body switch (the motion panel).</param>
        /// <param name="optionWidth">Width of each option of the switches (narrower in a small popup).</param>
        public SpriteBodyEditor(ISpriteBodyTarget target, float viewWidth, bool showPhysicsModel, float optionWidth = DefaultOptionWidth)
        {
            _target = target;

            Row row = new Row(0f) { AutoHeight = false }.WithHeight(Dim.Fill());
            _view = new SpriteBodyView(target).WithSize(Dim.Px(viewWidth), Dim.Fill());
            row.InsertChild(_view);
            row.InsertSpace(Gap);

            StackPanel controls = new StackPanel().WithHeight(Dim.Fill());
            OptionToggle viewToggle = new OptionToggle(ViewOptions, (int)_viewMode, optionWidth, ToggleHeight);
            viewToggle.SelectionChanged += index => ShowControls((BodyViewMode)index);
            controls.InsertChild(LabelledToggle(ViewToggleLabel, viewToggle));
            controls.InsertSpace(ViewToggleGap);

            _physicsControls = CreatePhysicsControls(showPhysicsModel, optionWidth);
            _hitboxControls = CreateHitboxControls();

            _bodyContent = new UIElement().WithWidth(Dim.Fill());
            controls.InsertFillingChild(_bodyContent);
            row.InsertFillingChild(controls);

            Append(row);
            ShowControls(_viewMode);
        }

        public override void Update(GameTime gameTime)
        {
            base.Update(gameTime);
            _flightHintText?.SetText(FlightHint());
            _hitboxText?.SetText(HitboxText());
        }

        /// <summary>Puts the chosen mode's controls under the switch and switches the view with them.</summary>
        private void ShowControls(BodyViewMode mode)
        {
            _viewMode = mode;
            _view.Mode = mode;

            _bodyContent.RemoveAllChildren();
            _bodyContent.Append(mode == BodyViewMode.Hitbox ? _hitboxControls : _physicsControls);
            _bodyContent.Recalculate();
        }

        /// <summary>Physics mode: the Simple / Rigid body switch (optional), the color-coded legend for the view, a hint about how it will fly, and quick-set buttons.</summary>
        private StackPanel CreatePhysicsControls(bool showPhysicsModel, float optionWidth)
        {
            StackPanel controls = new StackPanel().WithSize(Dim.Fill(), Dim.Fill());

            if (showPhysicsModel)
            {
                int selectedMode = WorkshopValues.PhysicsMode == ProjectilePhysicsMode.RigidBody ? 1 : 0;
                OptionToggle modeToggle = new OptionToggle(ModeOptions, selectedMode, optionWidth, ToggleHeight);
                modeToggle.SelectionChanged += index =>
                {
                    WorkshopValues.PhysicsMode = index == 1 ? ProjectilePhysicsMode.RigidBody : ProjectilePhysicsMode.Simple;
                    PhysicsModelChanged?.Invoke();
                };
                controls.InsertChild(LabelledToggle(ModeToggleLabel, modeToggle));
            }

            controls.InsertChild(new UIText(
                $"[c/{SpriteBodyView.CenterOfMassColor.Hex3()}:Center of mass]  " +
                $"[c/{SpriteBodyView.FacingColor.Hex3()}:Facing]  " +
                $"[c/{SpriteBodyView.AreaCenterColor.Hex3()}:Area center]", InfoTextScale));

            _flightHintText = new UIText(string.Empty, InfoTextScale);
            controls.InsertChild(_flightHintText);

            Row buttons = new Row(Gap);
            buttons.InsertChild(CreateButton("Middle", () => _target.CenterOfMass = ProjectileSprite.FrameCenter));
            buttons.InsertChild(CreateButton("Centroid", SetCenterOfMassToCentroid));
            buttons.InsertChild(CreateButton("Point up", () => _target.Facing = WorkshopValues.DefaultSpriteFacing));
            controls.InsertChild(buttons);

            return controls;
        }

        /// <summary>
        /// Hitbox mode: the legend, the box's size (live), how to edit it, and the quick-set buttons: Auto (back to the
        /// automatic square, the default), Full frame (the whole frame, the largest box allowed) and Center (the box,
        /// with the center of mass it sits on, back in the middle of the frame).
        /// </summary>
        private StackPanel CreateHitboxControls()
        {
            StackPanel controls = new StackPanel().WithSize(Dim.Fill(), Dim.Fill());

            controls.InsertChild(new UIText(
                $"[c/{SpriteBodyView.HitboxColor.Hex3()}:Hitbox]  centred on the [c/{SpriteBodyView.CenterOfMassColor.Hex3()}:center of mass]", InfoTextScale));

            _hitboxText = new UIText(string.Empty, InfoTextScale);
            controls.InsertChild(_hitboxText);

            controls.InsertChild(new UIText("Drag the box to move it (and the center of mass), an edge to resize it", InfoTextScale));

            // Auto and Full frame set the size; Center the position. The box is always centred on the center of mass,
            // so centring it puts the center of mass back in the middle of the frame (the same as Physics' Middle).
            Row buttons = new Row(Gap);
            buttons.InsertChild(CreateButton("Auto", () => _target.CustomHitbox = null));
            buttons.InsertChild(CreateButton("Full frame", SetHitboxToFrame));
            buttons.InsertChild(CreateButton("Center", () => _target.CenterOfMass = ProjectileSprite.FrameCenter));
            controls.InsertChild(buttons);

            return controls;
        }

        /// <summary>A switch with its label in front of it, on one line.</summary>
        private static Row LabelledToggle(string label, OptionToggle toggle)
        {
            Row row = new Row(0f);
            UIElement labelCell = UIFactory.Create<UIElement>(Dim.Px(ToggleLabelWidth), Dim.Px(ToggleHeight));
            labelCell.Append(new UIText(label, ToggleLabelTextScale).WithVAlign(0.5f));
            row.InsertChild(labelCell);
            row.InsertChild(toggle);
            return row;
        }

        private static LabeledButton CreateButton(string text, Action onClick)
        {
            LabeledButton button = new LabeledButton(text, BodyButtonWidth, BodyButtonHeight, BodyButtonTextScale);
            button.OnLeftClick += (evt, element) => onClick();
            return button;
        }

        private SpriteSilhouette Silhouette => SpriteSilhouette.Get(_target.TexturePath, _target.Cut);

        /// <summary>The box covers the whole frame (ProjectileHitbox.ForFrame clamps it there anyway).</summary>
        private void SetHitboxToFrame()
        {
            SpriteSilhouette silhouette = Silhouette;
            if (silhouette == null)
                return;

            _target.CustomHitbox = new ProjectileHitbox(silhouette.FrameWidth, silhouette.FrameHeight);
        }

        /// <summary>Puts the center of mass on the center of the opaque pixels (an evenly dense sprite).</summary>
        private void SetCenterOfMassToCentroid()
        {
            SpriteSilhouette silhouette = Silhouette;
            if (silhouette == null)
                return;

            _target.CenterOfMass = new Vector2(
                silhouette.AreaCentroid.X / silhouette.FrameWidth,
                silhouette.AreaCentroid.Y / silhouette.FrameHeight);
        }

        /// <summary>The effective box for the current frame, as the previewer, the interpreter and the generated code get it.</summary>
        private string HitboxText()
        {
            SpriteSilhouette silhouette = Silhouette;
            if (silhouette == null)
                return $"[c/FFA500:Sprite can't be read: {ProjectileHitbox.DefaultSize} x {ProjectileHitbox.DefaultSize} px]";

            ProjectileHitbox hitbox = ProjectileHitbox.ForFrame(_target.CustomHitbox, silhouette.FrameWidth, silhouette.FrameHeight);
            string source = _target.CustomHitbox.HasValue ? "custom" : "auto";
            return $"{hitbox.Width} x {hitbox.Height} px ({source}), frame {silhouette.FrameWidth} x {silhouette.FrameHeight}";
        }

        /// <summary>
        /// One-line prediction. A body flies facing-first when its center of mass is ahead of the area center
        /// (where drag acts on average), the way an arrowhead is heavier than the fletching.
        /// </summary>
        private string FlightHint()
        {
            if (WorkshopValues.PhysicsMode == ProjectilePhysicsMode.Simple)
                return "Always faces where it's going";

            SpriteSilhouette silhouette = Silhouette;
            if (silhouette == null)
                return "[c/FFA500:Sprite can't be read: flies like Simple]";

            Vector2 centerOfMass = _target.CenterOfMass * new Vector2(silhouette.FrameWidth, silhouette.FrameHeight);
            Vector2 facing = new Vector2(MathF.Cos(_target.Facing), MathF.Sin(_target.Facing));
            float lead = Vector2.Dot(centerOfMass - silhouette.AreaCentroid, facing);

            if (lead > StableMargin)
                return "Straightens out, facing first";
            if (lead < -StableMargin)
                return "Flips around, back first";
            return "Balanced: keeps its spin / tumbles";
        }
    }
}
