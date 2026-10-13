using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ZensLiveWorkshop.Content.CodeGeneration
{
    /// <summary>
    /// Constants used by the normal terraria Item class to set the mod item's properties
    /// Exists to maintain the weaponcompiler scalable by centralizing all the values here. If for any reason an update changes the name of a property, we only need to update the values here
    /// </summary>
    public static class GeneratedCodeConstants
    {
        public const string ModItemDamage = "Item.damage";
        public const string ModItemKnockback = "Item.knockBack";
        public const string ModItemUseTime = "Item.useTime";
        public const string ModItemCrit = "Item.crit";
        public const string ModItemDamageType = "Item.DamageType";
        public const string ModItemUseStyle = "Item.useStyle";
        public const string ModItemUseAnimation = "Item.useAnimation";
        public const string ModItemWidth = "Item.width";
        public const string ModItemHeight = "Item.height";
        public const string ModItemValue = "Item.value";
        public const string ModItemRarity = "Item.rare";
        public const string ModItemUseSound = "Item.UseSound";
        public const string ModItemUseShoot = "Item.shoot";
    }
}
