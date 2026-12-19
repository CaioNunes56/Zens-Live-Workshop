using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using System.IO;
using Terraria;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;
using ZensLiveWorkshop.Content.Projectiles;
using ZensLiveWorkshop.Content.Workshop;
using ZensLiveWorkshop.Content.Workshop.Definitions;
using ZensLiveWorkshop.Content.World;

namespace ZensLiveWorkshop.Content.Items
{
    /// <summary>
    /// CLass representing the weapon/item held by the player in the previewer. Allows to change the sprite and its properties at runtime.
    /// In a world (get it with the /zlw item command) it is the workshop's weapon: it shoots the interpreter projectile
    /// with the workshop's current stats (<see cref="CanUseItem"/>).
    /// </summary>
    internal class RuntimeItem : ModItem
    {
        public Texture2D CustomRuntimeTexture { get; set; }

        public override void SetDefaults()
        {
            Item.DamageType = DamageClass.Melee;
            Item.useStyle = ItemUseStyleID.Swing;
            Item.knockBack = 6;
            // The workshop's rarity and price, as the generated item has them (they used to be White / 0 here).
            ApplyDisplayStats(WorkshopProject.Current.Weapon);
        }

        /// <summary>
        /// Every tick while in an inventory: the stats that only show (rarity colour, price) follow the Stats panel right
        /// away instead of waiting for the next use. The use stats stay in <see cref="CanUseItem"/>, between uses.
        /// </summary>
        public override void UpdateInventory(Player player)
        {
            ApplyDisplayStats(WorkshopProject.Current.Weapon);
        }

        /// <summary>
        /// In a world: right before each use starts, the item takes the workshop's current weapon stats and shoots the
        /// interpreter projectile (<see cref="ApplyWorkshopStats"/>), so a weapon edited in the menu needs no rebuild.
        /// Player.ItemCheck_Inner only reaches CanUseItem when no use is running (itemAnimation == 0), and before
        /// ItemCheck_StartActualUse reads useAnimation / UseSound and ItemCheck_Shoot reads shoot / shootSpeed, so the
        /// stats never change in the middle of a swing. The menu previewer never calls it (it draws the item, it doesn't
        /// use it), so its item keeps SetDefaults' values and its own swing settings.
        /// <para>
        /// Multiplayer: other machines would apply their own workshop state; the stats must come from the synced project
        /// and reach other clients like ExampleMod's UseStyleShowcase does (NetSend / NetReceive + Item.NetStateChanged()).
        /// </para>
        /// </summary>
        public override bool CanUseItem(Player player)
        {
            ApplyWorkshopStats(WorkshopProject.Current.Weapon);
            return base.CanUseItem(player);
        }

        /// <summary>The generated item's SetDefaults stats (WeaponCompiler.GenerateWeaponCode), from the same sources.</summary>
        /// <summary>
        /// Arena auto-swing (stage mode decision 1) aims with the previewer's shooting angle instead of the cursor, which
        /// is usually over the workshop UI. Same launch speed, only the direction changes. Manual mode and other worlds
        /// keep vanilla's aim at the cursor.
        /// </summary>
        public override void ModifyShootStats(Player player, ref Vector2 position, ref Vector2 velocity, ref int type, ref int damage, ref float knockback)
        {
            StageDefinition stage = WorkshopProject.Current.Stage;
            if (player.whoAmI == Main.myPlayer && WorkshopArena.IsPlayerInside && stage.AutoSwing)
                velocity = stage.AutoSwingDirection * velocity.Length();
        }

        private void ApplyWorkshopStats(ItemDefinition weapon)
        {
            Item.damage = weapon.Damage;
            Item.knockBack = weapon.Knockback;
            Item.crit = weapon.CritChance;
            Item.DamageType = weapon.DamageType;
            Item.useStyle = ItemUseStyleID.Swing;
            Item.useTime = weapon.UseTicks;
            Item.useAnimation = weapon.UseTicks;
            Item.autoReuse = weapon.AutoReuse;
            Item.noMelee = weapon.NoMelee;
            Item.scale = weapon.Scale;
            Item.UseSound = SoundID.Item1;
            Item.shoot = ModContent.ProjectileType<InterpreterProjectile>();
            Item.shootSpeed = weapon.ShootSpeed;
            ApplyDisplayStats(weapon);
        }

        /// <summary>
        /// Name, rarity and price. Item.rare and Item.value as the generated item sets them; the name through
        /// Item.SetNameOverride (the generated item's name comes from its mod's localization file instead, see
        /// WeaponCompiler.GenerateWeaponCode).
        /// </summary>
        private void ApplyDisplayStats(ItemDefinition weapon)
        {
            Item.SetNameOverride(weapon.Name);
            Item.rare = weapon.Rarity;
            Item.value = weapon.Value;
        }

        public void InjectUserTextureSafely(string localPngFilePath, int chameleonItemType)
        {
            if (!File.Exists(localPngFilePath)) return;

            using (FileStream stream = new FileStream(localPngFilePath, FileMode.Open))
            {
                Asset<Texture2D> customAsset = Main.Assets.CreateUntracked<Texture2D>(stream, ".png");

                Terraria.GameContent.TextureAssets.Item[chameleonItemType] = customAsset;
            }

            if (WorkshopValues.RuntimeItem != null)
            {
                WorkshopValues.RuntimeItem.width = Terraria.GameContent.TextureAssets.Item[chameleonItemType].Value.Width;
                WorkshopValues.RuntimeItem.height = Terraria.GameContent.TextureAssets.Item[chameleonItemType].Value.Height;
            }
        }
    }
}
