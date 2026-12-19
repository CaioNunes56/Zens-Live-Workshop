using System;
using Terraria;
using Terraria.ModLoader;
using ZensLiveWorkshop.Content.Workshop.ControlPanelSettings;

namespace ZensLiveWorkshop.Content.Workshop.Definitions
{
    /// <summary>
    /// The weapon's stats as the in-world RuntimeItem applies them (RuntimeItem.ApplyWorkshopStats / ApplyDisplayStats),
    /// read through <see cref="WorkshopProject"/>. Same sources and values as the generated item
    /// (CodeGeneration.WeaponCompiler.GenerateWeaponCode): <see cref="WorkshopValues.CurrentWeapon"/>'s parameters (the
    /// Stats panel) and class, and <see cref="WorkshopValues.SpeedMultiplier"/> for the launch speed. A live view: every
    /// read returns the current value.
    /// </summary>
    public sealed class ItemDefinition
    {
        /// <summary>
        /// Shortest use time / use animation, in ticks: Terraria can't start a use with a useAnimation of 0.
        /// </summary>
        public const int MinUseTicks = 1;

        private static WeaponStateSettings Weapon => WorkshopValues.CurrentWeapon;

        /// <summary>The display name as typed (Item.SetNameOverride in a world); the generated class name is made from it (WeaponCompiler.ItemClassName).</summary>
        public string Name => Weapon.Name;

        /// <summary>Item.damage: the Stats panel's Damage (<see cref="WeaponStateSettings.DamageParameter"/>).</summary>
        public int Damage => Weapon.Damage;

        /// <summary>Item.knockBack.</summary>
        public float Knockback => Weapon.Knockback;

        /// <summary>Whether an automation lane drives the projectile's damage (Workshop.StatAutomation); <see cref="Damage"/> is then the lane's value inside a projectile's clock.</summary>
        public bool DamageAutomated => StatAutomation.DamageAutomated(Weapon);

        /// <summary>The Damage the user set, ignoring automation (what the lane's value is compared with).</summary>
        public int BaseDamage => Weapon.Settings.GetBase(WeaponStateSettings.DamageParameter);

        /// <summary>Whether an automation lane drives the projectile's knockback.</summary>
        public bool KnockbackAutomated => StatAutomation.KnockbackAutomated(Weapon);

        /// <summary>The Knockback the user set, ignoring automation.</summary>
        public float BaseKnockback => Weapon.Settings.GetBase(WeaponStateSettings.KnockbackParameter);

        /// <summary>Item.crit (bonus crit chance in percent).</summary>
        public int CritChance => Weapon.CritChance;

        /// <summary>
        /// Item.useTime and Item.useAnimation, in ticks: the Stats panel's "Use time" (<see cref="WeaponStateSettings.UseTime"/>),
        /// the one use time the menu previewer swings with, the in-world RuntimeItem uses (arena auto-swing included) and
        /// the generated item exports.
        /// </summary>
        public int UseTicks => Math.Max(MinUseTicks, Weapon.UseTime);

        /// <summary>Item.autoReuse.</summary>
        public bool AutoReuse => Weapon.AutoReuse;

        /// <summary>Item.noMelee: the blade doesn't hit, only the projectile does.</summary>
        public bool NoMelee => !Weapon.BladeHits;

        /// <summary>Item.scale.</summary>
        public float Scale => Weapon.Scale;

        /// <summary>Item.rare (an ItemRarityID value).</summary>
        public int Rarity => Weapon.Rarity.ToItemRare();

        /// <summary>The sell price as coins: Item.value = Item.sellPrice(Platinum, Gold, Silver, Copper), like the generated item.</summary>
        public CoinPrice SellPrice => Weapon.SellPrice;

        /// <summary>Item.value, from <see cref="SellPrice"/> through the same Item.sellPrice the generated item calls.</summary>
        public int Value
        {
            get
            {
                CoinPrice price = SellPrice;
                return Item.sellPrice(price.Platinum, price.Gold, price.Silver, price.Copper);
            }
        }

        /// <summary>Item.shootSpeed: the launch speed in pixels per tick, as the previewer launches (PlayerPreviewer) and the generated item exports.</summary>
        public float ShootSpeed => WorkshopValues.SpeedMultiplier;

        /// <summary>Item.DamageType: the DamageClass named like <see cref="WeaponStateSettings.Class"/> (the generated item writes <c>DamageClass.{Class}</c>).</summary>
        public DamageClass DamageType => Weapon.Class switch
        {
            WeaponClass.Ranged => DamageClass.Ranged,
            WeaponClass.Magic => DamageClass.Magic,
            WeaponClass.Summon => DamageClass.Summon,
            WeaponClass.Throwing => DamageClass.Throwing,
            _ => DamageClass.Melee,
        };
    }
}
