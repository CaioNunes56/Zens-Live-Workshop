using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using Microsoft.Xna.Framework;

namespace ZensLiveWorkshop.Content.Items
{
    internal class RuntimeItem : ModItem
    {
       
        public Texture2D CustomRuntimeTexture { get; set; }

        public override void SetDefaults()
        {
            Item.damage = 1;
            Item.DamageType = DamageClass.Melee;
            Item.width = 40;
            Item.height = 40;
            Item.useTime = 20;
            Item.useAnimation = 20;
            Item.useStyle = ItemUseStyleID.Swing;
            Item.knockBack = 6;
            Item.value = 0;
            Item.rare = ItemRarityID.White;
        }

        
        public override bool PreDrawInInventory(SpriteBatch spriteBatch, Vector2 position, Rectangle frame, Color drawColor, Color itemColor, Vector2 origin, float scale) => true;

        
        public Texture2D GetActiveTexture()
        {
            return CustomRuntimeTexture ?? ModContent.Request<Texture2D>(Texture).Value;
        }
    }
}