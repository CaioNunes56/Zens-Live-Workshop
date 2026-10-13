using Ionic.Zip;
using Microsoft.Xna.Framework;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Terraria;
using Terraria.ModLoader;
using ZensLiveWorkshop.Content.Items;
using ZensLiveWorkshop.Content.LogicElements.ActionBlock;

namespace ZensLiveWorkshop.Content.DataControl
{
    public enum ActionBlockId
    {
        FreezeBlock,
    }

    public enum PlayerModelPosition
    {
        Left,
        Center,
        Right
    }

    /// <summary>
    /// CLass responsible for holding all the runtime values of the live previewer. Any slider changes will affect thh values here. This is the main source for the WeaponCompiler class which will use the values to generate the class with the appropriate behavior
    /// </summary>
    internal static class WorkshopValues
    {
        public static Vector2 PreviewerShootingAngle = new(7, 3);
        public static PlayerModelPosition PlayerModelPosition = PlayerModelPosition.Left;
        public static int SwingInterval = 20;
        public static float Gravity;
        public static float SpeedMultiplier;
        public static float AirDrag;
        public static float Lifetime = 10;
        public static List<ActionBlock> SelectedActionBlocks = new List<ActionBlock>();
        public static Item RuntimeItem = new();
        public static string RuntimeProjectileTexturePath;
        public static WeaponState CurrentWeapon = new();
        public static string OutputPath;
        public static List<ActionBlock> AvailableBlocks = new List<ActionBlock>()
        {
        };

        public static string RuntimeProjectileName => Path.GetFileNameWithoutExtension(RuntimeProjectileTexturePath);

        public static string TempLog => ActionBlockLoader.Count.ToString();

        public static string TempLog2
        {
            get;
            set;
        }

        public static void ResetValues()
        {
            Gravity = 0.1f;
            SpeedMultiplier = 1f;
            AirDrag = 0.99f;
            Lifetime = 300f;
            SelectedActionBlocks.Clear();
        }
    }

    public enum WeaponClass
    {
        Melee,
        Ranged,
        Magic,
        Summon,
        Throwing
    }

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
