using Terraria.ID;

namespace ZensLiveWorkshop.Content.Workshop
{
    /// <summary>
    /// The item rarities a weapon can have (the Stats panel's Rarity), lowest first. Each member is named like the matching
    /// <c>Terraria.ID.ItemRarityID</c> field, so the generated item writes <c>ItemRarityID.{name}</c>, and
    /// <see cref="WeaponRarityExtensions.ToItemRare"/> gives that field's value for the in-world weapon: both set the same
    /// Item.rare. The special rarities (Expert, Master, Quest) also set flags and are left out. The member names are the
    /// stable values in save files: never rename one.
    /// <para>
    /// The members are numbered 0, 1, 2... on purpose: <c>Enum.GetValues</c> (the order OptionParameter shows them in)
    /// sorts by the unsigned value, so Gray = -1 would come last.
    /// </para>
    /// </summary>
    public enum WeaponRarity
    {
        Gray,
        White,
        Blue,
        Green,
        Orange,
        LightRed,
        Pink,
        LightPurple,
        Lime,
        Yellow,
        Cyan,
        Red,
        Purple,
    }

    public static class WeaponRarityExtensions
    {
        /// <summary>
        /// The Item.rare value: ItemRarityID.Gray (-1) up to ItemRarityID.Purple (11) are consecutive (tModLoader.xml,
        /// 2026.9), in the same order as <see cref="WeaponRarity"/>.
        /// </summary>
        public static int ToItemRare(this WeaponRarity rarity) => ItemRarityID.Gray + (int)rarity;
    }
}
