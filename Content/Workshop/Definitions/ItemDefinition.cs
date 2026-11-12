using System;
using Terraria.ModLoader;

namespace ZensLiveWorkshop.Content.Workshop.Definitions
{
    /// <summary>
    /// The weapon's stats as the in-world RuntimeItem applies them (RuntimeItem.ApplyWorkshopStats), read through
    /// <see cref="WorkshopProject"/>. Same sources and values as the generated item (CodeGeneration.WeaponCompiler.
    /// GenerateWeaponCode): <see cref="WorkshopValues.CurrentWeapon"/> for damage, knockback, use time, crit and class, and
    /// <see cref="WorkshopValues.SpeedMultiplier"/> for the launch speed. A live view: every read returns the current value.
    /// </summary>
    public sealed class ItemDefinition
    {
        /// <summary>
        /// Shortest use time / use animation, in ticks: Terraria can't start a use with a useAnimation of 0.
        /// </summary>
        public const int MinUseTicks = 1;

        private static WeaponState Weapon => WorkshopValues.CurrentWeapon;

        /// <summary>Item.damage: the Stats panel's Damage (<see cref="WeaponState.DamageParameter"/>).</summary>
        public int Damage => Weapon.Damage;

        /// <summary>Item.knockBack.</summary>
        public float Knockback => Weapon.Knockback;

        /// <summary>Item.crit (bonus crit chance in percent).</summary>
        public int CritChance => (int)Weapon.CritChance;

        /// <summary>
        /// Item.useTime and Item.useAnimation, in ticks: the "Swing Interval" slider (<see cref="WorkshopValues.SwingInterval"/>),
        /// the one use time the menu previewer swings with, the in-world RuntimeItem uses (arena auto-swing included) and
        /// the generated item exports.
        /// </summary>
        public int UseTicks => Math.Max(MinUseTicks, WorkshopValues.SwingInterval);

        /// <summary>Item.shootSpeed: the launch speed in pixels per tick, as the previewer launches (PlayerPreviewer) and the generated item exports.</summary>
        public float ShootSpeed => WorkshopValues.SpeedMultiplier;

        /// <summary>Item.DamageType: the DamageClass named like <see cref="WeaponState.Class"/> (the generated item writes <c>DamageClass.{Class}</c>).</summary>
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
