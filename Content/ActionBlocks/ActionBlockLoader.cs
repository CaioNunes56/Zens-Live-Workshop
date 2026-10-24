using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using System.Collections.Generic;
using Terraria.ModLoader;

namespace ZensLiveWorkshop.Content.ActionBlocks
{
    /// <summary>
    /// API/Manager used to add new action blocks to the mod. Handles all the operations to add an action block implementation to the menu and make it work.
    /// </summary>
    public static class ActionBlockLoader
    {
        private static readonly List<ActionBlock> _registeredBlocks = new();
        private static readonly Dictionary<int, Asset<Texture2D>> _textures = new();

        public static int Count => _registeredBlocks.Count;

        // Call this inside your main Mod.Unload() to prevent memory leaks
        public static void Unload()
        {
            _registeredBlocks.Clear();
            _textures.Clear();
        }

        public static Asset<Texture2D> GetTexture(int type) => _textures[type];

        public static BlockUseType GetUseType(int type) => _registeredBlocks[type].UseType;

        public static string GetDescription(int type)
        {
            return _registeredBlocks[type].BlockName;
        }

        // FACTORY PATTERN
        public static ActionBlock CreateFreshInstance(int type)
        {
            return _registeredBlocks[type].Clone();
        }

        /// <summary>One template per block class, in registration order (index = the block's Type).</summary>
        public static IEnumerable<ActionBlock> GetTemplates()
        {
            return _registeredBlocks.AsReadOnly();
        }

        internal static int Register(ActionBlock block)
        {
            _registeredBlocks.Add(block);
            int assignedId = _registeredBlocks.Count - 1;

            // 1. Try loading it with the absolute path string
            if (ModContent.HasAsset(block.TexturePath))
            {
                _textures[assignedId] = ModContent.Request<Texture2D>(block.TexturePath);
            }
            // 2. Fallback: Automatically try stripping out 'Content/' to fix namespace exclusions
            else if (ModContent.HasAsset(block.TexturePath.Replace("Content/", "")))
            {
                _textures[assignedId] = ModContent.Request<Texture2D>(block.TexturePath.Replace("Content/", ""));
            }
            // 3. Absolute Hard Fallback to your Default icon asset
            else
            {
                // Try both paths for your default icon too
                string defaultPath = "ZensLiveWorkshop/Content/Assets/Textures/DefaultIcon";
                if (!ModContent.HasAsset(defaultPath))
                {
                    defaultPath = "ZensLiveWorkshop/Assets/Textures/DefaultIcon";
                }
                _textures[assignedId] = ModContent.Request<Texture2D>(defaultPath);
            }

            return assignedId;
        }
    }
}
