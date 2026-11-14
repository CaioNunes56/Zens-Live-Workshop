using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace ZensLiveWorkshop.Content.Utilities
{
    /// <summary>
    /// Short flashes of the splash area where a splash struck (Splash Burst, also repeating on the timeline, and the automatic splash on hit), drawn
    /// with "Show damage area" so the user sees every pulse even without enemies. A visual only: nothing reads it back, and the
    /// generated code has no flash. One list for the menu previewer (owned by Previewer.PreviewEffects, stepped with the
    /// simulation) and one for the world (<see cref="InWorld"/>, stepped by World.DamageAreaFlashSystem and drawn from the
    /// arena's stage dummy, which is always there). Positions are in the space of whoever adds them (simulation space in the
    /// menu, world pixels in a world).
    /// </summary>
    internal sealed class DamageAreaFlashes
    {
        /// <summary>How long a flash lasts (ticks), fading out linearly.</summary>
        public const int FlashTicks = 12;
        /// <summary>At most this many flashes at once (a fast pulse on many projectiles drops the oldest).</summary>
        private const int MaxFlashes = 64;

        /// <summary>The world's flashes (the in-world interpreter's RealWorld adds them).</summary>
        public static readonly DamageAreaFlashes InWorld = new DamageAreaFlashes();

        private struct Flash
        {
            public Vector2 Center;
            public float Radius;
            public int Age;
        }

        private readonly List<Flash> _flashes = new List<Flash>();

        public void Add(Vector2 center, float radius)
        {
            if (radius <= 0f)
                return;
            if (_flashes.Count >= MaxFlashes)
                _flashes.RemoveAt(0);
            _flashes.Add(new Flash { Center = center, Radius = radius });
        }

        /// <summary>One tick: every flash ages; finished ones go.</summary>
        public void Step()
        {
            for (int i = _flashes.Count - 1; i >= 0; i--)
            {
                Flash flash = _flashes[i];
                flash.Age++;
                if (flash.Age >= FlashTicks)
                    _flashes.RemoveAt(i);
                else
                    _flashes[i] = flash;
            }
        }

        public void Clear() => _flashes.Clear();

        /// <summary>Draws the flashes (DamageAreaOverlay.DrawFlash), <paramref name="toScreen"/> = their position on screen, <paramref name="zoom"/> = screen pixels per unit.</summary>
        public void Draw(SpriteBatch spriteBatch, Func<Vector2, Vector2> toScreen, float zoom)
        {
            foreach (Flash flash in _flashes)
            {
                DamageAreaOverlay.DrawFlash(spriteBatch, toScreen(flash.Center), flash.Radius * zoom, 1f - flash.Age / (float)FlashTicks);
            }
        }
    }
}
