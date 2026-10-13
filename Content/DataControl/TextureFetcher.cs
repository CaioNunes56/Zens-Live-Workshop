using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using System;
using System.Collections.Generic;
using Terraria;
using Terraria.GameContent;
using ZensLiveWorkshop.Content.Workshop;

namespace ZensLiveWorkshop.Content.DataControl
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
    }
}
