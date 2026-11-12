using ZensLiveWorkshop.Content.Parameters;

namespace ZensLiveWorkshop.Content.Workshop
{
    /// <summary>
    /// The projectile's settings that aren't motion (the Stats panel's Projectile group): today its lifetime.
    /// <see cref="WorkshopValues.Lifetime"/> reads and writes through it, so the previewer, the timeline, the in-world
    /// interpreter (Definitions.ProjectileDefinition.LifetimeTicks) and the generated projectile all use the same value.
    /// </summary>
    public class ProjectileStats : IConfigurable
    {
        public const float DefaultLifetimeSeconds = 10f;
        /// <summary>Shortest lifetime: a few ticks, so a projectile always exists long enough to be seen.</summary>
        public const float MinLifetimeSeconds = 0.1f;
        public const float MaxLifetimeSeconds = 10f;
        private const int LifetimeDecimals = 1;

        public static readonly FloatParameter LifetimeParameter =
            new("Lifetime", "Lifetime (seconds)", DefaultLifetimeSeconds, MinLifetimeSeconds, MaxLifetimeSeconds)
            {
                StoredDecimals = LifetimeDecimals,
                DisplayDecimals = LifetimeDecimals,
            };

        private static readonly Parameter[] Declared = { LifetimeParameter };

        private ParameterSet _settings;

        /// <summary>The projectile's editable settings (created with the defaults on first use).</summary>
        public ParameterSet Settings => _settings ??= new ParameterSet(Declared);

        /// <summary>How long the projectile lives, in seconds (WeaponCompiler.LifetimeTicks turns it into ticks).</summary>
        public float Lifetime
        {
            get => Settings.Get(LifetimeParameter);
            set => Settings.Set(LifetimeParameter, value);
        }
    }
}
