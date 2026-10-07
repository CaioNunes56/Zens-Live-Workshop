using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using System;
using System.Collections.Generic;
using Terraria;
using Terraria.GameContent;
using ZensLiveWorkshop.Content.UIComponents.ActionBlocks;

namespace ZensLiveWorkshop.Content.DataControl
{

    /// <summary>
    /// Class to fetch the sprite for any given object for the mod. A bit of a mess right now.
    /// </summary>
    internal static class TextureFetcher
    {

        private static Dictionary<int, Asset<Texture2D>> _actionBlockTextures = new Dictionary<int, Asset<Texture2D>>();

        public static Asset<Texture2D> GetActionBlockTexture(int actionBlockId)
        {
            if (_actionBlockTextures.TryGetValue(actionBlockId, out var texture))
            {
                return texture;
                
            }
            throw new KeyNotFoundException($"No texture registered for ActionBlockId {actionBlockId}");
        }

        public static Asset<Texture2D> GetMenuCreationCardTexture(SupportedWeaponClass requestedClass)
        {
            switch (requestedClass)
            {
                case SupportedWeaponClass.Melee:
                    Main.instance.LoadItem(Terraria.ID.ItemID.TerraBlade);
                    return TextureAssets.Item[Terraria.ID.ItemID.TerraBlade];
                default:
                    return null;
                    
            }

        }

            



        public static void RegisterActionBlockTexture(int actionBlockId, Asset<Texture2D> texture)
        {
            if (!_actionBlockTextures.ContainsKey(actionBlockId))
            {

                _actionBlockTextures[actionBlockId] = texture;
            }
        }

        public static Asset<Texture2D> TopMenuToggleButtonTexture 
            {
            get
            {
                Main.instance.LoadItem(Terraria.ID.ItemID.Skull);
                return TextureAssets.Item[Terraria.ID.ItemID.Skull];
            }
        }
        public static Asset<Texture2D> CreateWeaponButton
        {
            get
            {
                Main.instance.LoadItem(Terraria.ID.ItemID.HammerStatue);
                return TextureAssets.Item[Terraria.ID.ItemID.HammerStatue];
            }
        }

        public static Asset<Texture2D> RemoveLaneButton
        {
            get
            {
                Main.instance.LoadItem(Terraria.ID.ItemID.TrashCan);
                return TextureAssets.Item[Terraria.ID.ItemID.TrashCan];
            }
        }

        public static Asset<Texture2D> ConfirmChoiceButton
        {
            get
            {
                Main.instance.LoadItem(Terraria.ID.ItemID.ArrowSign);
                return TextureAssets.Item[Terraria.ID.ItemID.ArrowSign];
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

        //public static Asset<Texture2D> GetActionBlockButtonTexture(ActionBlockType type)
        //{
        //    Asset<Texture2D> texture = type switch
        //    {
        //        ActionBlockType.Timed => TimedActionBlockTexture,
        //        ActionBlockType.Reactive => ReactiveActionBlockTexture,
        //        ActionBlockType.Control => ControlActionBlockTexture,
        //        _ => throw new ArgumentOutOfRangeException(nameof(type), $"No texture defined for ActionBlockType {type}")
        //    };
        //    return texture;
        //}

        
    }
}
