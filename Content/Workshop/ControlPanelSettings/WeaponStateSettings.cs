using System.Linq;
using Terraria.GameContent.UI;
using ZensLiveWorkshop.Content.Parameters;

namespace ZensLiveWorkshop.Content.Workshop.ControlPanelSettings
{
    /// <summary>
    /// The weapon item's stats, as parameters (<see cref="Settings"/>), shown by the Stats panel
    /// (UI.ControlPanels.ItemStatsPanel) in the groups below. Read through Definitions.ItemDefinition by the in-world
    /// RuntimeItem and by CodeGeneration.WeaponCompiler, and by the menu previewer for the use time and scale, so the
    /// three always agree. The defaults are the values the generated item had before they were editable. Name,
    /// description and class are still fixed values (name and pierce are deferred).
    /// </summary>
    public class WeaponStateSettings : IConfigurable
    {
        public const int DefaultDamage = 20;
        /// <summary>Item.damage of 0 would not hit at all.</summary>
        public const int MinDamage = 1;
        public const int MaxDamage = 9999;

        public const int DefaultCritChance = 10;
        public const int MaxCritChance = 100;

        public const float DefaultKnockback = 1f;
        public const float MaxKnockback = 20f;
        private const int KnockbackDecimals = 1;

        /// <summary>Use time in ticks (1/60 s): the old "Swing Interval" slider's range and default, up to 3 seconds.</summary>
        public const int DefaultUseTime = 20;
        public const int MinUseTime = 2;
        public const int MaxUseTime = 180;

        public const float DefaultScale = 1f;
        public const float MinScale = 0.5f;
        public const float MaxScale = 3f;
        private const int ScaleDecimals = 2;

        /// <summary>The generated item's class name before the name was editable.</summary>
        public const string DefaultName = "MyWeapon";
        public const int MaxNameLength = 32;

        public const WeaponRarity DefaultRarity = WeaponRarity.Green;
        /// <summary>Width of the rarity dropdown, wide enough for "Light purple".</summary>
        private const float RarityDropdownWidth = 120f;

        /// <summary>1 gold: the generated item's old <c>Item.sellPrice(0, 1, 0, 0)</c>.</summary>
        public static readonly int DefaultSellPriceCopper = new CoinPrice(0, 1, 0, 0).TotalCopper;

        // Combat
        /// <summary>Item.damage, typed into a box (large range, exact values).</summary>
        public static readonly IntParameter DamageParameter =
            new("Damage", "Damage", DefaultDamage, MinDamage, MaxDamage) { Control = IntControl.Field };

        /// <summary>Item.crit: bonus critical strike chance in percent (the player's own 4 % comes on top).</summary>
        public static readonly IntParameter CritChanceParameter =
            new("CritChance", "Crit chance (%)", DefaultCritChance, 0, MaxCritChance) { Automatable = false };

        public static readonly FloatParameter KnockbackParameter =
            new("Knockback", "Knockback", DefaultKnockback, 0f, MaxKnockback)
            {
                StoredDecimals = KnockbackDecimals,
                DisplayDecimals = KnockbackDecimals,
            };

        // Use
        /// <summary>Item.useTime and Item.useAnimation, in ticks: also the menu previewer's swing length.</summary>
        public static readonly IntParameter UseTimeParameter =
            new("UseTime", "Use time (ticks)", DefaultUseTime, MinUseTime, MaxUseTime) { Automatable = false };

        /// <summary>Item.autoReuse: holding the button keeps swinging.</summary>
        public static readonly BoolParameter AutoReuseParameter = new("AutoReuse", "Auto-reuse", false);

        /// <summary>Item.noMelee = !BladeHits: whether the swung blade itself hits, or only the projectile.</summary>
        public static readonly BoolParameter BladeHitsParameter = new("BladeHits", "Blade deals damage", true);

        // Item
        /// <summary>The weapon's name: its display name in a world (Item.SetNameOverride) and, as a C# class name
        /// (CodeGeneration.GeneratedIdentifiers.ToClassName), the generated item's class and file name.</summary>
        public static readonly TextParameter NameParameter =
            new("Name", "Name", DefaultName)
            {
                MaxLength = MaxNameLength,
                AllowedCharacter = IsNameCharacter,
            };

        /// <summary>Item.scale: the size of the swung sprite (and of its melee hitbox).</summary>
        public static readonly FloatParameter ScaleParameter =
            new("Scale", "Size", DefaultScale, MinScale, MaxScale)
            {
                StoredDecimals = ScaleDecimals,
                DisplayDecimals = ScaleDecimals,
                Automatable = false,
            };

        // Shop
        /// <summary>Item.rare. The labels follow the enum order; each is drawn in its rarity's colour.</summary>
        public static readonly OptionParameter<WeaponRarity> RarityParameter =
            new("Rarity", "Rarity", DefaultRarity,
                "Gray", "White", "Blue", "Green", "Orange", "Light red", "Pink", "Light purple", "Lime", "Yellow", "Cyan", "Red", "Purple")
            {
                Presentation = OptionPresentation.Dropdown,
                OptionWidth = RarityDropdownWidth,
                OptionColors = rarity => ItemRarity.GetColor(rarity.ToItemRare()),
            };

        /// <summary>What a merchant pays for it, in copper (Item.value = Item.sellPrice(platinum, gold, silver, copper)).</summary>
        public static readonly IntParameter SellPriceParameter =
            new("SellPrice", "Sell price", DefaultSellPriceCopper, 0, CoinPrice.MaxCopper) { Control = IntControl.Coins, Automatable = false };

        /// <summary>The Stats panel's groups, in panel order.</summary>
        public static readonly Parameter[] CombatParameters = { DamageParameter, CritChanceParameter, KnockbackParameter };
        public static readonly Parameter[] UseParameters = { UseTimeParameter, AutoReuseParameter, BladeHitsParameter };
        public static readonly Parameter[] ItemParameters = { NameParameter, ScaleParameter };
        public static readonly Parameter[] ShopParameters = { RarityParameter, SellPriceParameter };

        private static readonly Parameter[] Declared =
            CombatParameters.Concat(UseParameters).Concat(ItemParameters).Concat(ShopParameters).ToArray();

        //TEST
        private readonly string _description = "Test";
        private readonly string _spritePath = string.Empty;

        private ParameterSet _settings;

        /// <summary>The weapon's editable stats (created with the defaults on first use).</summary>
        public ParameterSet Settings => _settings ??= new ParameterSet(Declared);

        public string SpritePath
        {
            get => _spritePath;
        }

        /// <summary>The name as typed (letters, digits, spaces, ' and -): the in-world display name.</summary>
        public string Name
        {
            get => Settings.Get(NameParameter);
            set => Settings.Set(NameParameter, value);
        }

        /// <summary>What a weapon name may contain: what a display name needs; the class name keeps only letters and digits.</summary>
        public static bool IsNameCharacter(char c) => char.IsLetterOrDigit(c) || c == ' ' || c == '\'' || c == '-';

        public string Description
        {
            get => _description;
        }

        /// <summary>Item.damage.</summary>
        public int Damage
        {
            get => Settings.Get(DamageParameter);
            set => Settings.Set(DamageParameter, value);
        }

        /// <summary>Item.crit (bonus crit chance in percent).</summary>
        public int CritChance
        {
            get => Settings.Get(CritChanceParameter);
            set => Settings.Set(CritChanceParameter, value);
        }

        /// <summary>Item.knockBack.</summary>
        public float Knockback
        {
            get => Settings.Get(KnockbackParameter);
            set => Settings.Set(KnockbackParameter, value);
        }

        /// <summary>Item.useTime and Item.useAnimation, in ticks.</summary>
        public int UseTime
        {
            get => Settings.Get(UseTimeParameter);
            set => Settings.Set(UseTimeParameter, value);
        }

        /// <summary>Item.autoReuse.</summary>
        public bool AutoReuse
        {
            get => Settings.Get(AutoReuseParameter);
            set => Settings.Set(AutoReuseParameter, value);
        }

        /// <summary>The blade hits too (Item.noMelee = false).</summary>
        public bool BladeHits
        {
            get => Settings.Get(BladeHitsParameter);
            set => Settings.Set(BladeHitsParameter, value);
        }

        /// <summary>Item.scale.</summary>
        public float Scale
        {
            get => Settings.Get(ScaleParameter);
            set => Settings.Set(ScaleParameter, value);
        }

        public WeaponRarity Rarity
        {
            get => Settings.Get(RarityParameter);
            set => Settings.Set(RarityParameter, value);
        }

        /// <summary>The sell price in copper.</summary>
        public int SellPriceCopper
        {
            get => Settings.Get(SellPriceParameter);
            set => Settings.Set(SellPriceParameter, value);
        }

        /// <summary>The sell price as coins (what Item.sellPrice takes).</summary>
        public CoinPrice SellPrice => CoinPrice.FromCopper(SellPriceCopper);

        /// <summary>
        /// The damage class (Item.DamageType): the class picked in the class selection step (set through
        /// <see cref="WorkshopValues.SelectedWeaponClass"/>). Only the damage type follows it today; ammo, mana and use
        /// styles per class are a later feature (TODOS "Next features").
        /// </summary>
        public WeaponClass Class { get; set; } = WeaponClass.Melee;
    }
}
