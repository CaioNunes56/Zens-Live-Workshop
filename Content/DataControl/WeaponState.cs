namespace ZensLiveWorkshop.Content.DataControl
{
    public class WeaponState
    {
        //TEST
        private readonly string _name = "MyWeapon";
        private readonly string _description = "Test";
        private readonly uint _damage = 20;
        private readonly float _knockback = 1f;
        private readonly float _useSpeed = 2f;
        private readonly uint _critChance = 10;
        private readonly WeaponClass _class = WeaponClass.Melee;
        private readonly string _spritePath = string.Empty;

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

        public uint Damage
        {
            get => _damage;
        }

        public float Knockback
        {
            get => _knockback;
        }

        public float UseSpeed
        {
            get => _useSpeed;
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
