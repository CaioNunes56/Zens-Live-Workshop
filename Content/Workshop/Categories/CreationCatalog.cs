using Microsoft.Xna.Framework;
using Terraria.ID;

namespace ZensLiveWorkshop.Content.Workshop.Categories
{
    /// <summary>
    /// The whole creation tree in one declaration (Plans/SelectionCards.md): what the selection cards show, level by
    /// level. Turning an upcoming card on = drop its <c>upcoming</c> and give it children or a leaf value. Card art is
    /// vanilla items for now (<see cref="CardArt.Item"/>); the user's own art replaces it later (<see cref="CardArt.ModTexture"/>).
    /// </summary>
    public static class CreationCatalog
    {
        /// <summary>The root's own key; its label is the breadcrumb's first word.</summary>
        public const string RootKey = "Create";
        public const string RootLabel = "Create";

        private static readonly Color WeaponsAccent = new Color(96, 64, 160);
        private static readonly Color MeleeAccent = new Color(160, 72, 56);
        private static readonly Color RangedAccent = new Color(56, 120, 72);
        private static readonly Color MagicAccent = new Color(64, 96, 176);
        private static readonly Color SummonAccent = new Color(176, 128, 48);
        private static readonly Color BossAccent = new Color(140, 40, 40);
        private static readonly Color BiomesAccent = new Color(48, 128, 96);
        private static readonly Color OtherAccent = new Color(96, 96, 112);
        private static readonly Color ProjectsAccent = new Color(40, 104, 136);

        /// <summary>The "My projects" card's key and label (the saved projects list, Plans/ProjectSaveLoad.md).</summary>
        public const string ProjectsKey = "Projects";
        public const string ProjectsLabel = "My projects";

        public static readonly CreationCategory Root = new CreationCategory(RootKey, RootLabel, CardArt.Item(ItemID.HammerStatue), OtherAccent, children: new[]
        {
            new CreationCategory(ProjectsKey, ProjectsLabel, CardArt.Item(ItemID.Book), ProjectsAccent, opensProjects: true),
            new CreationCategory("Weapons", "Weapons", CardArt.Item(ItemID.TerraBlade), WeaponsAccent, children: new[]
            {
                new CreationCategory("Weapons.Melee", "Melee", CardArt.Item(ItemID.NightsEdge), MeleeAccent, weaponClass: SupportedWeaponClass.Melee),
                new CreationCategory("Weapons.Ranged", "Ranged", CardArt.Item(ItemID.Megashark), RangedAccent, upcoming: true),
                new CreationCategory("Weapons.Magic", "Magic", CardArt.Item(ItemID.WaterBolt), MagicAccent, upcoming: true),
                new CreationCategory("Weapons.Summon", "Summon", CardArt.Item(ItemID.StardustDragonStaff), SummonAccent, upcoming: true),
            }),
            new CreationCategory("Boss", "Boss", CardArt.Item(ItemID.EyeofCthulhuTrophy), BossAccent, upcoming: true),
            new CreationCategory("Biomes", "Biomes", CardArt.Item(ItemID.WorldGlobe), BiomesAccent, upcoming: true),
            new CreationCategory("Other", "Other", CardArt.Item(ItemID.GoldChest), OtherAccent, upcoming: true),
        });
    }
}
