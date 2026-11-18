using System.Linq;
using ZensLiveWorkshop.Content.Parameters;

namespace ZensLiveWorkshop.Content.Workshop
{
    /// <summary>How a splash hurts the enemies around the hit (Behavior.Targets.SplashDamage). Stored by name: never rename one.</summary>
    public enum SplashDamageStyle
    {
        /// <summary>Every splashed enemy takes the hit's damage.</summary>
        Full,
        /// <summary>Every splashed enemy takes the percentage of the hit's damage.</summary>
        PartOfHit,
        /// <summary>Full damage at the centre, down to the percentage at the edge (linear on the distance to the enemy's hitbox).</summary>
        FallsOff,
    }

    /// <summary>
    /// The projectile's settings that aren't motion (the Stats panel's Projectile group): its lifetime, pierce and splash.
    /// <see cref="WorkshopValues.Lifetime"/> reads and writes through it, so the previewer, the timeline, the in-world
    /// interpreter (Definitions.ProjectileDefinition.LifetimeTicks) and the generated projectile all use the same value.
    /// Pierce only matters on enemy hits, which the menu previewer doesn't simulate (no NPCs): the in-world interpreter
    /// (Definitions.ProjectileDefinition) and the generated projectile use it.
    /// </summary>
    public class ProjectileStatsSettings : IConfigurable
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
                // The lifetime is the automation lanes' time axis itself.
                Automatable = false,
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
        public static readonly IntParameter PierceParameter = new("Pierce", "Enemies hit", SingleHit, SingleHit, MaxPierce) { Automatable = false };

        /// <summary>Never dies from hitting enemies (Projectile.penetrate = -1); <see cref="PierceParameter"/> is ignored then.</summary>
        public static readonly BoolParameter InfinitePierceParameter = new("InfinitePierce", "Pierce infinitely", false);

        /// <summary>
        /// Projectile.tileCollide: off = it flies through tiles (and, in the menu previewer, through the box's edges), so
        /// it never hits a tile and the On impact actions never run.
        /// </summary>
        public static readonly BoolParameter CollidesWithTilesParameter = new("CollidesWithTiles", "Collides with tiles", true)
        {
            Hint = "Off: the projectile flies through tiles.\nIt never hits one, so On impact actions never run.",
        };

        /// <summary>The splash radius slider's top (pixels): about 25 tiles, room for a black hole.</summary>
        public const float MaxSplashRadius = 400f;
        public const int DefaultSplashPercent = 50;
        /// <summary>The style dropdown's narrowest button: "Part of the hit  v" fits (the Dropdown widens it to its longest option anyway).</summary>
        private const float SplashStyleOptionWidth = 90f;

        /// <summary>
        /// The splash area: a circle of this radius (pixels) around the projectile's centre. When the projectile hits an
        /// enemy, every OTHER enemy whose hitbox reaches into the circle takes splash damage (Behavior.Targets.SplashDamage).
        /// 0 = no splash. Each projectile starts with this value and reads its own (IBehaviorProjectile.SplashRadius), so a
        /// later block or automation track can change it in flight.
        /// </summary>
        public static readonly FloatParameter SplashRadiusParameter =
            new("SplashRadius", "Splash radius (px)", 0f, 0f, MaxSplashRadius)
            {
                StoredDecimals = 0,
                DisplayDecimals = 0,
                Hint = "When it hits an enemy, every other enemy within this radius takes splash damage.\n0 = no splash. \"Show damage area\" draws it.",
            };

        // Style before Percent: the percent's visibility rule reads it (static fields initialize in order).
        public static readonly OptionParameter<SplashDamageStyle> SplashStyleParameter =
            new("SplashDamage", "Splash damage", SplashDamageStyle.Full, "Full", "Part of the hit", "Falls off")
            {
                OptionWidth = SplashStyleOptionWidth,
                // A dropdown: one 28 px line, so the Splash group fits the menu's 200 px Stats panel with the percent under it.
                Presentation = OptionPresentation.Dropdown,
                VisibleWhen = HasSplash,
                Hint = "Full: the hit's damage. Part of the hit: the percentage of it.\nFalls off: full at the centre, down to the percentage at the edge.",
            };

        public static readonly IntParameter SplashPercentParameter =
            new("SplashPercent", "Splash (% of the hit)", DefaultSplashPercent, 1, 100)
            {
                VisibleWhen = values => HasSplash(values) && values.Get(SplashStyleParameter) != SplashDamageStyle.Full,
            };

        /// <summary>A splash exists: a radius above 0, or an automation lane on the radius (it may grow from 0 in flight).</summary>
        private static bool HasSplash(ParameterSet values) =>
            values.Get(SplashRadiusParameter) > 0f || values.IsAutomated(SplashRadiusParameter);

        /// <summary>The Stats panel's groups (ItemStatsPanel): the projectile itself, and its splash area.</summary>
        public static readonly Parameter[] ProjectileParameters = { LifetimeParameter, PierceParameter, InfinitePierceParameter, CollidesWithTilesParameter };
        public static readonly Parameter[] SplashParameters = { SplashRadiusParameter, SplashStyleParameter, SplashPercentParameter };

        private static readonly Parameter[] Declared = ProjectileParameters.Concat(SplashParameters).ToArray();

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

        public float SplashRadius
        {
            get => Settings.Get(SplashRadiusParameter);
            set => Settings.Set(SplashRadiusParameter, value);
        }

        public SplashDamageStyle SplashStyle
        {
            get => Settings.Get(SplashStyleParameter);
            set => Settings.Set(SplashStyleParameter, value);
        }

        public int SplashPercent
        {
            get => Settings.Get(SplashPercentParameter);
            set => Settings.Set(SplashPercentParameter, value);
        }

        /// <summary>Projectile.tileCollide (<see cref="CollidesWithTilesParameter"/>).</summary>
        public bool CollidesWithTiles
        {
            get => Settings.Get(CollidesWithTilesParameter);
            set => Settings.Set(CollidesWithTilesParameter, value);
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
