using ZensLiveWorkshop.Content.Parameters;

namespace ZensLiveWorkshop.Content.Workshop
{
    /// <summary>
    /// The projectile's settings that aren't motion (the Stats panel's Projectile group): its lifetime and pierce.
    /// <see cref="WorkshopValues.Lifetime"/> reads and writes through it, so the previewer, the timeline, the in-world
    /// interpreter (Definitions.ProjectileDefinition.LifetimeTicks) and the generated projectile all use the same value.
    /// Pierce only matters on enemy hits, which the menu previewer doesn't simulate (no NPCs): the in-world interpreter
    /// (Definitions.ProjectileDefinition) and the generated projectile use it.
    /// </summary>
    public class ProjectileStats : IConfigurable
    {
        public const float DefaultLifetimeSeconds = 10f;
        /// <summary>Shortest lifetime: a few ticks, so a projectile always exists long enough to be seen.</summary>
        public const float MinLifetimeSeconds = 0.1f;
        /// <summary>Longest lifetime: 60 s (3600 ticks), above vanilla's usual 10 s, for slow or lingering projectiles.</summary>
        public const float MaxLifetimeSeconds = 60f;
        private const int LifetimeDecimals = 1;

        public static readonly FloatParameter LifetimeParameter =
            new("Lifetime", "Lifetime (seconds)", DefaultLifetimeSeconds, MinLifetimeSeconds, MaxLifetimeSeconds)
            {
                StoredDecimals = LifetimeDecimals,
                DisplayDecimals = LifetimeDecimals,
                Hint = LifetimeHint,
            };

        /// <summary>The Lifetime slider's hover warning: shortening it moves the timeline blocks (Behavior.TimelineFit).</summary>
        public const string LifetimeHint =
            "Careful: a shorter lifetime moves your timeline blocks.\nIf blocks would end after it, they all shrink in proportion to fit.";

        /// <summary>Projectile.penetrate of a projectile that dies on its first enemy hit (Terraria's default).</summary>
        public const int SingleHit = 1;
        /// <summary>Projectile.penetrate meaning "never stops" (tModLoader.xml: "A value of -1 means ... infinitely").</summary>
        public const int InfinitePenetrate = -1;
        /// <summary>Projectile.localNPCHitCooldown meaning "hits a specific NPC only once" (tModLoader.xml).</summary>
        public const int HitEachNPCOnce = -1;
        public const int MaxPierce = 20;

        /// <summary>How many enemies the projectile hits before it dies (Projectile.penetrate); 1 = dies on the first.</summary>
        public static readonly IntParameter PierceParameter = new("Pierce", "Enemies hit", SingleHit, SingleHit, MaxPierce);

        /// <summary>Never dies from hitting enemies (Projectile.penetrate = -1); <see cref="PierceParameter"/> is ignored then.</summary>
        public static readonly BoolParameter InfinitePierceParameter = new("InfinitePierce", "Pierce infinitely", false);

        private static readonly Parameter[] Declared = { LifetimeParameter, PierceParameter, InfinitePierceParameter };

        private ParameterSet _settings;

        /// <summary>The projectile's editable settings (created with the defaults on first use).</summary>
        public ParameterSet Settings => _settings ??= new ParameterSet(Declared);

        /// <summary>How long the projectile lives, in seconds (WeaponCompiler.LifetimeTicks turns it into ticks).</summary>
        public float Lifetime
        {
            get => Settings.Get(LifetimeParameter);
            set => Settings.Set(LifetimeParameter, value);
        }

        public int Pierce
        {
            get => Settings.Get(PierceParameter);
            set => Settings.Set(PierceParameter, value);
        }

        public bool InfinitePierce
        {
            get => Settings.Get(InfinitePierceParameter);
            set => Settings.Set(InfinitePierceParameter, value);
        }

        /// <summary>Projectile.penetrate: <see cref="InfinitePenetrate"/> or the number of enemies.</summary>
        public int Penetrate => InfinitePierce ? InfinitePenetrate : Pierce;

        /// <summary>
        /// A piercing projectile keeps its own immunity per NPC and hits each NPC once (Projectile.usesLocalNPCImmunity +
        /// localNPCHitCooldown = <see cref="HitEachNPCOnce"/>). Without it, vanilla's default puts the NPC's per-player
        /// immunity on, so the piercing projectile would also stop the sword and the other shots from hitting it for a
        /// moment. A non-piercing projectile (penetrate 1) keeps vanilla's default, as before.
        /// </summary>
        public bool UsesLocalNPCImmunity => Penetrate != SingleHit;
    }
}
