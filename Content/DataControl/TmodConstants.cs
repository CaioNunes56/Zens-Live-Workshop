using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace TmodCreationTool.Constants
{

    /// <summary>
    /// Constants used by the normal terraria Item class to set the mod item's properties
    /// Exists to maintain the weaponcompiler scalable by centralizing all the values here. If for any reason an update changes the name of a property, we only need to update the values here
    /// </summary>
    public static class TmodConstants
    {

        public const string MOD_ITEM_DAMAGE = "Item.damage";
        public const string MOD_ITEM_KNOCKBACK = "Item.knockBack";
        public const string MOD_ITEM_USE_TIME = "Item.useTime";
        public const string MOD_ITEM_CRIT = "Item.crit";
        public const string MOD_ITEM_DAMAGE_TYPE = "Item.DamageType";
        public const string MOD_ITEM_USE_STYLE = "Item.useStyle";
        public const string MOD_ITEM_USE_ANIMATION = "Item.useAnimation";
        public const string MOD_ITEM_WIDTH = "Item.width";
        public const string MOD_ITEM_HEIGHT = "Item.height";
        public const string MOD_ITEM_VALUE = "Item.value";
        public const string MOD_ITEM_RARITY = "Item.rare";
        public const string MOD_ITEM_USE_SOUND = "Item.UseSound";
        public const string MOD_ITEM_USE_SHOOT = "Item.shoot";
    }
}