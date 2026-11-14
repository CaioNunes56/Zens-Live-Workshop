using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using System;
using System.Collections.Generic;
using ZensLiveWorkshop.Content.Behavior.Children;
using ZensLiveWorkshop.Content.Utilities;
using ZensLiveWorkshop.Content.Workshop;

namespace ZensLiveWorkshop.Content.Previewer
{
    /// <summary>
    /// The menu previewer's child projectiles (Plans/EffectBlocks.md), owned by PlayerPreviewer like PreviewEffects and
    /// filled through PreviewWorld.SpawnChild. A child spawned during a tick takes its first tick on the next one (in a
    /// world it is the same tick or the next, depending on the free projectile slot it gets: Main.projectile is updated
    /// in index order and NewProjectile takes the first free slot, tModLoader.dll IL). Stepped in the previewer's fixed
    /// 1/60 s loop after the projectiles; drawn inside the previewer's box.
    /// </summary>
    internal sealed class PreviewChildren
    {
        private readonly List<PreviewChild> _children = new List<PreviewChild>();
        private readonly List<PreviewChild> _spawned = new List<PreviewChild>();

        public void Add(ChildSpawn spawn) => _spawned.Add(new PreviewChild(spawn));

        /// <summary>One tick: every child already out, then the ones spawned during this tick join for the next.</summary>
        public void Step()
        {
            foreach (PreviewChild child in _children)
                child.Step();
            _children.RemoveAll(child => !child.Active);
            _children.AddRange(_spawned);
            _spawned.Clear();
        }

        /// <summary>Draws every child. <paramref name="toScreen"/> = PlayerPreviewer.DrawPosition (zoom, spawn point, shake).</summary>
        public void Draw(SpriteBatch spriteBatch, Func<Vector2, Vector2> toScreen, float zoom, Rectangle visibleArea)
        {
            if (_children.Count == 0)
                return;

            Canvas canvas = new Canvas(spriteBatch, toScreen, zoom, visibleArea);
            foreach (PreviewChild child in _children)
                child.Behavior.Draw(child, canvas);
        }

        /// <summary>"Show damage area": each child's band that can hit this tick (DamageAreaOverlay.DrawBand).</summary>
        public void DrawDamageBands(SpriteBatch spriteBatch, Func<Vector2, Vector2> toScreen, float zoom)
        {
            foreach (PreviewChild child in _children)
            {
                if (child.Behavior.TryGetDamageBand(child, out float inner, out float outer))
                    DamageAreaOverlay.DrawBand(spriteBatch, toScreen(child.Center), inner * zoom, outer * zoom);
            }
        }

        /// <summary>The menu's <see cref="IChildCanvas"/>: zoomed, spawn-relative, culled and cropped to the previewer's box.</summary>
        private sealed class Canvas : IChildCanvas
        {
            private readonly SpriteBatch _spriteBatch;
            private readonly Func<Vector2, Vector2> _toScreen;
            private readonly float _zoom;
            private readonly Rectangle _area;

            public Canvas(SpriteBatch spriteBatch, Func<Vector2, Vector2> toScreen, float zoom, Rectangle area)
            {
                _spriteBatch = spriteBatch;
                _toScreen = toScreen;
                _zoom = zoom;
                _area = area;
            }

            public Texture2D RingSegment => ChildTextures.RingSegment;

            public Texture2D TextureOf(ProjectileSprite sprite) => PreviewTextureCache.Get(sprite.TexturePath);

            public bool IsVisible(Vector2 position, float margin)
            {
                Vector2 screen = _toScreen(position);
                float screenMargin = margin * _zoom;
                return screen.X >= _area.Left - screenMargin && screen.X <= _area.Right + screenMargin
                    && screen.Y >= _area.Top - screenMargin && screen.Y <= _area.Bottom + screenMargin;
            }

            public void Draw(Texture2D texture, Vector2 position, Rectangle source, Color color, float rotation, Vector2 origin, Vector2 scale) =>
                _spriteBatch.Draw(texture, _toScreen(position), source, color, rotation, origin, scale * _zoom, SpriteEffects.None, 0f);

            /// <summary>
            /// The frame cropped to the box (no scissor: the source rectangle is cut instead, the ui-texture-fit-overlay
            /// pattern's "draw and crop"), so a big own-sprite ring never draws over the UI around the previewer.
            /// </summary>
            public void DrawCentered(Texture2D texture, Vector2 center, Rectangle source, Color color, float scale)
            {
                float screenScale = scale * _zoom;
                if (screenScale <= 0f)
                    return;

                Vector2 screenCenter = _toScreen(center);
                float left = screenCenter.X - source.Width * screenScale / 2f;
                float top = screenCenter.Y - source.Height * screenScale / 2f;
                float right = left + source.Width * screenScale;
                float bottom = top + source.Height * screenScale;

                float clipLeft = Math.Max(left, _area.Left);
                float clipTop = Math.Max(top, _area.Top);
                float clipRight = Math.Min(right, _area.Right);
                float clipBottom = Math.Min(bottom, _area.Bottom);
                if (clipRight <= clipLeft || clipBottom <= clipTop)
                    return;

                int sourceLeft = source.X + (int)((clipLeft - left) / screenScale);
                int sourceTop = source.Y + (int)((clipTop - top) / screenScale);
                int sourceRight = source.X + (int)MathF.Ceiling((clipRight - left) / screenScale);
                int sourceBottom = source.Y + (int)MathF.Ceiling((clipBottom - top) / screenScale);
                Rectangle cropped = new Rectangle(sourceLeft, sourceTop,
                    Math.Min(sourceRight, source.Right) - sourceLeft, Math.Min(sourceBottom, source.Bottom) - sourceTop);
                if (cropped.Width <= 0 || cropped.Height <= 0)
                    return;

                Vector2 drawAt = new Vector2(left + (cropped.X - source.X) * screenScale, top + (cropped.Y - source.Y) * screenScale);
                _spriteBatch.Draw(texture, drawAt, cropped, color, 0f, Vector2.Zero, screenScale, SpriteEffects.None, 0f);
            }
        }
    }
}
