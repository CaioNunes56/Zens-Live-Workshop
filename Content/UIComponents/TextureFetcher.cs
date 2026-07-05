using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using System;
using Terraria;
using Terraria.GameContent;
using ZensLiveWorkshop.Content.UIComponents.ActionBlocks;

namespace ZensLiveWorkshop.Content.UIComponents
{
    internal static class TextureFetcher
    {

        public static Asset<Texture2D> TopMenuToggleButtonTexture 
            {
            get
            {
                Main.instance.LoadItem(Terraria.ID.ItemID.Skull);
                return TextureAssets.Item[Terraria.ID.ItemID.Skull];
            }
        }
        private static Asset<Texture2D> TimedActionBlockTexture
        {

            get
            {
                Main.instance.LoadProjectile(Terraria.ID.ProjectileID.WoodenArrowFriendly);
                return TextureAssets.Projectile[Terraria.ID.ProjectileID.WoodenArrowFriendly];

            }
        }
        private static Asset<Texture2D> ReactiveActionBlockTexture
        {
            get
            {
                Main.instance.LoadProjectile(Terraria.ID.ProjectileID.FireArrow);
                return TextureAssets.Projectile[Terraria.ID.ProjectileID.FireArrow];
            }
        }

        private static Asset<Texture2D> ControlActionBlockTexture
        {
            get
            {
                Main.instance.LoadProjectile(Terraria.ID.ProjectileID.CursedArrow);
                return TextureAssets.Projectile[Terraria.ID.ProjectileID.CursedArrow];
            }
        }

        public static Asset<Texture2D> GetActionBlockButtonTexture(ActionBlockType type)
        {
            Asset<Texture2D> texture = type switch
            {
                ActionBlockType.Timed => TimedActionBlockTexture,
                ActionBlockType.Reactive => ReactiveActionBlockTexture,
                ActionBlockType.Control => ControlActionBlockTexture,
                _ => throw new ArgumentOutOfRangeException(nameof(type), $"No texture defined for ActionBlockType {type}")
            };
            return texture;
        }

        
    }
}
