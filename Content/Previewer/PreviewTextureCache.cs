using Microsoft.Xna.Framework.Graphics;
using System;
using System.Collections.Generic;
using System.IO;
using ZensLiveWorkshop.Content.Utilities;

namespace ZensLiveWorkshop.Content.Previewer
{
    /// <summary>
    /// Textures of the sprite files the previewer projectiles draw (the projectile's own sprite and Transform Block
    /// sprites), loaded once per file version instead of once per spawned projectile.
    /// A texture replaced because its file changed is not disposed: projectiles already in flight may still draw it.
    /// </summary>
    internal static class PreviewTextureCache
    {
        private static readonly Dictionary<string, (DateTime WriteTime, Texture2D Texture)> _textures = new();

        /// <summary>The texture for the image at <paramref name="path"/>, or null when the file can't be read.</summary>
        public static Texture2D Get(string path)
        {
            if (string.IsNullOrEmpty(path) || !File.Exists(path))
                return null;

            DateTime writeTime = File.GetLastWriteTimeUtc(path);
            if (_textures.TryGetValue(path, out var entry) && entry.WriteTime == writeTime)
                return entry.Texture;

            try
            {
                Texture2D texture = TextureFileLoader.Load(path);
                _textures[path] = (writeTime, texture);
                return texture;
            }
            catch (Exception)
            {
                return null;
            }
        }
    }
}
