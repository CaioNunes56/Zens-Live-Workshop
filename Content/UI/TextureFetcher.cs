using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using System;
using System.Collections.Generic;
using Terraria;
using Terraria.GameContent;
using Terraria.ModLoader;
using ZensLiveWorkshop.Content.Workshop.Categories;

namespace ZensLiveWorkshop.Content.UI
{
    /// <summary>
    /// Class to fetch the sprite for any given object for the mod. A bit of a mess right now.
    /// </summary>
    internal static class TextureFetcher
    {
        public static Asset<Texture2D> TopMenuToggleButtonTexture
        {
            get
            {
                Main.instance.LoadItem(Terraria.ID.ItemID.Acorn);
                return TextureAssets.Item[Terraria.ID.ItemID.Acorn];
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

        /// <summary>
        /// The texture of a selection card's art (<see cref="CardArt"/>, data in the creation catalogue): a vanilla
        /// item's sprite (loaded on demand like the icons above) or one of this mod's textures.
        /// </summary>
        public static Asset<Texture2D> GetCardArt(CardArt art)
        {
            switch (art.Source)
            {
                case CardArtSource.ModTexture:
                    return ModContent.Request<Texture2D>(art.TexturePath);
                case CardArtSource.Item:
                default:
                    Main.instance.LoadItem(art.ItemId);
                    return TextureAssets.Item[art.ItemId];
            }
        }
    }
}
