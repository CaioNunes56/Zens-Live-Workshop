using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using System.IO;
using Terraria;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;
using ZensLiveWorkshop.Content.DataControl;

namespace ZensLiveWorkshop.Content.Items
{
    internal class RuntimeItem : ModItem
    {
        
        public Texture2D CustomRuntimeTexture { get; set; }

        public override void SetDefaults()
        {
            Item.DamageType = DamageClass.Melee;
            Item.useStyle = ItemUseStyleID.Swing;
            Item.knockBack = 6;
            Item.value = 0;
            Item.rare = ItemRarityID.White;
 

            
        }

       
        
    

        public void InjectUserTextureSafely(string localPngFilePath, int chameleonItemType)
        {
            if (!File.Exists(localPngFilePath)) return;


            using (FileStream stream = new FileStream(localPngFilePath, FileMode.Open))
            {
                Asset<Texture2D> customAsset = Main.Assets.CreateUntracked<Texture2D>(stream, ".png");


                Terraria.GameContent.TextureAssets.Item[chameleonItemType] = customAsset;
            }

            if (WorkshopValues.RUNTIME_ITEM != null)
            {

                WorkshopValues.RUNTIME_ITEM.width = Terraria.GameContent.TextureAssets.Item[chameleonItemType].Value.Width;
                WorkshopValues.RUNTIME_ITEM.height = Terraria.GameContent.TextureAssets.Item[chameleonItemType].Value.Height;
            }
        }

        public override void AddRecipes()
        {
            Recipe recipe = CreateRecipe();
            recipe.AddIngredient(ItemID.DirtBlock, 10);
            recipe.AddTile(TileID.WorkBenches);
            recipe.Register();
        }
    }
}