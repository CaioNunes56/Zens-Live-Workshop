using ZensLiveWorkshop.Content.Parameters;

namespace ZensLiveWorkshop.Content.Workshop
{
    /// <summary>
    /// The weapon item's stats. The ones the user edits are parameters (<see cref="Settings"/>, shown by the Stats panel,
    /// UI.ControlPanels.ItemStatsPanel): today only <see cref="Damage"/>; the rest are still fixed test values. Read
    /// through Definitions.ItemDefinition by the in-world RuntimeItem and by CodeGeneration.WeaponCompiler, so the
    /// weapon in a world and the generated item always agree.
    /// </summary>
    public class WeaponState : IConfigurable
    {
        public const int DefaultDamage = 20;
        /// <summary>Item.damage of 0 would not hit at all.</summary>
        public const int MinDamage = 1;
        public const int MaxDamage = 9999;

        /// <summary>Item.damage, typed into a box (large range, exact values).</summary>
        public static readonly IntParameter DamageParameter =
            new("Damage", "Damage", DefaultDamage, MinDamage, MaxDamage) { Control = IntControl.Field };

        private static readonly Parameter[] Declared = { DamageParameter };

        //TEST
        private readonly string _name = "MyWeapon";
        private readonly string _description = "Test";
        private readonly float _knockback = 1f;
        private readonly uint _critChance = 10;
        private readonly WeaponClass _class = WeaponClass.Melee;
        private readonly string _spritePath = string.Empty;

        private ParameterSet _settings;

        /// <summary>The weapon's editable stats (created with the defaults on first use).</summary>
        public ParameterSet Settings => _settings ??= new ParameterSet(Declared);

        public string SpritePath
        {
            get => _spritePath;
        }

        public string Name
        {
            get => _name;
        }

        public string Description
        {
            get => _description;
        }

        /// <summary>Item.damage: the in-world weapon (RuntimeItem) and the generated item.</summary>
        public int Damage
        {
            get => Settings.Get(DamageParameter);
            set => Settings.Set(DamageParameter, value);
        }

        public float Knockback
        {
            get => _knockback;
        }

        public uint CritChance
        {
            get => _critChance;
        }

        public WeaponClass Class
        {
            get => _class;
        }

        // --- Commented-out / temporary code ---

        //private string _name = string.Empty;
        //private string _description = string.Empty;
        //private uint _damage = 0;
        //private float _knockback = 0f;
        //private float _useSpeed = 0f;
        //private uint _critChance = 0;
        //private WeaponClass _class;
        //private string _spritePath = string.Empty;
    }
}
