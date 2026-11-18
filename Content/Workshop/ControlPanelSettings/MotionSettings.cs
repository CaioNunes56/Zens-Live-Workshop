using ZensLiveWorkshop.Content.Parameters;

namespace ZensLiveWorkshop.Content.Workshop.ControlPanelSettings
{
    /// <summary>
    /// The Motion panel's "Flight" values (UI.ControlPanels.ProjectileMotionPanel's sliders) as parameters, so an
    /// automation lane can bind them (Plans/AutomationTracks.md). <see cref="WorkshopValues.Gravity"/>,
    /// <see cref="WorkshopValues.AirDrag"/>... are properties delegating to <see cref="WorkshopValues.Motion"/>, so their
    /// readers (the previewer, Definitions.ProjectileDefinition, the code generator) didn't change. The ranges are the
    /// sliders' ranges and the defaults the values the panel started with (the air drag's old start, 0, was below its
    /// slider's range: it starts at the range's bottom now). The panel builds its sliders from these parameters
    /// (ParameterControls.Create), so a range, label or default changed here is what the slider shows.
    /// </summary>
    public class MotionSettings : IConfigurable
    {
        private const float MaxGravity = 0.25f;
        private const float MaxLaunchSpeed = 30f;
        private const float MinAirDrag = 0.8f;
        private const float MaxAirDrag = 1f;
        private const float MinWeight = 0.1f;
        private const float MaxWeight = 5f;
        private const float DefaultWeight = 1f;
        private const float DefaultStability = 0.3f;
        private const float MaxLaunchSpin = 0.5f;
        /// <summary>Decimals the rigid-body sliders show (the others show LinearSlider's default).</summary>
        public const int RigidBodyDisplayDecimals = 2;

        /// <summary>Added to velocity.Y per tick while gravity is on (px/tick², Y down).</summary>
        public static readonly FloatParameter GravityParameter = new("Gravity", "Gravity", 0f, 0f, MaxGravity);

        /// <summary>
        /// The launch speed (Item.shootSpeed, px/tick). Not automatable: it is only read at the launch, when the
        /// projectile's age is 0, so a lane would only ever use its first point.
        /// </summary>
        public static readonly FloatParameter SpeedParameter = new("Speed", "Speed", 0f, 0f, MaxLaunchSpeed) { Automatable = false };

        /// <summary>Simple mode: velocity multiplier per tick; rigid body: turned into a drag coefficient (RigidBodyPhysics.DragCoefficient).</summary>
        public static readonly FloatParameter AirDragParameter = new("AirDrag", "Air Drag", MinAirDrag, MinAirDrag, MaxAirDrag);

        /// <summary>Rigid body: mass per opaque pixel. Heavier projectiles lose less speed to drag.</summary>
        public static readonly FloatParameter WeightParameter =
            new("Weight", "Weight", DefaultWeight, MinWeight, MaxWeight) { DisplayDecimals = RigidBodyDisplayDecimals };

        /// <summary>Rigid body: 0..1, how quickly wobbling and spinning die down.</summary>
        public static readonly FloatParameter StabilityParameter =
            new("Stability", "Stability", DefaultStability, 0f, 1f) { DisplayDecimals = RigidBodyDisplayDecimals };

        /// <summary>Rigid body: spin at launch (radians per tick, negative = counter-clockwise). Not automatable: read once, at the launch.</summary>
        public static readonly FloatParameter LaunchSpinParameter =
            new("LaunchSpin", "Launch Spin", 0f, -MaxLaunchSpin, MaxLaunchSpin) { DisplayDecimals = RigidBodyDisplayDecimals, Automatable = false };

        private static readonly Parameter[] Declared =
        {
            GravityParameter, SpeedParameter, AirDragParameter, WeightParameter, StabilityParameter, LaunchSpinParameter,
        };

        private ParameterSet _settings;

        /// <summary>The flight values (created with the defaults on first use).</summary>
        public ParameterSet Settings => _settings ??= new ParameterSet(Declared);

        public float Gravity
        {
            get => Settings.Get(GravityParameter);
            set => Settings.Set(GravityParameter, value);
        }

        public float Speed
        {
            get => Settings.Get(SpeedParameter);
            set => Settings.Set(SpeedParameter, value);
        }

        public float AirDrag
        {
            get => Settings.Get(AirDragParameter);
            set => Settings.Set(AirDragParameter, value);
        }

        public float Weight
        {
            get => Settings.Get(WeightParameter);
            set => Settings.Set(WeightParameter, value);
        }

        public float Stability
        {
            get => Settings.Get(StabilityParameter);
            set => Settings.Set(StabilityParameter, value);
        }

        public float LaunchSpin
        {
            get => Settings.Get(LaunchSpinParameter);
            set => Settings.Set(LaunchSpinParameter, value);
        }
    }
}
