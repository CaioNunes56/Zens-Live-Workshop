namespace ZensLiveWorkshop.Content.Workshop.Categories
{
    /// <summary>Where a <see cref="CardArt"/>'s picture comes from.</summary>
    public enum CardArtSource
    {
        /// <summary>A vanilla item's sprite (<see cref="CardArt.ItemId"/>).</summary>
        Item,

        /// <summary>A texture inside this mod (<see cref="CardArt.TexturePath"/>), for the user's own card art later.</summary>
        ModTexture,
    }

    /// <summary>
    /// The picture on a selection card, as data (no UI or graphics types, so the catalogue stays plain data):
    /// <see cref="Item"/> = a vanilla item's sprite, <see cref="ModTexture"/> = one of this mod's textures. Only
    /// <c>UI.TextureFetcher.GetCardArt</c> turns it into a texture.
    /// </summary>
    public sealed class CardArt
    {
        public CardArtSource Source { get; }

        /// <summary>The vanilla item whose sprite is the art (<see cref="CardArtSource.Item"/>).</summary>
        public int ItemId { get; }

        /// <summary>The mod texture's request path (<see cref="CardArtSource.ModTexture"/>), e.g. "ZensLiveWorkshop/Content/Assets/Cards/Boss".</summary>
        public string TexturePath { get; }

        private CardArt(CardArtSource source, int itemId, string texturePath)
        {
            Source = source;
            ItemId = itemId;
            TexturePath = texturePath;
        }

        public static CardArt Item(int itemId) => new CardArt(CardArtSource.Item, itemId, null);

        public static CardArt ModTexture(string path) => new CardArt(CardArtSource.ModTexture, 0, path);
    }
}
