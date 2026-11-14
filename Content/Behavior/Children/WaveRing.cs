using Microsoft.Xna.Framework;
using System;

namespace ZensLiveWorkshop.Content.Behavior.Children
{
    /// <summary>How a wave's radius goes from its start to its end radius. Stored by name: never rename a member.</summary>
    public enum WaveGrowth
    {
        /// <summary>The same number of pixels every tick.</summary>
        Steady,
        /// <summary>Ease-out: fast at first, slowing down to the end radius (1 - (1 - t)^2).</summary>
        FastThenSlow,
    }

    /// <summary>The built-in ring's colours (also a tint for an own sprite; White = as drawn). Stored by name: never rename a member.</summary>
    public enum WaveColor
    {
        White,
        Gold,
        Orange,
        Red,
        Pink,
        Purple,
        Blue,
        Cyan,
        Green,
    }

    /// <summary>
    /// The ONE ring rule (Plans/EffectBlocks.md) the menu previewer and the in-world interpreter use through
    /// <see cref="RingWave"/>, and that the generated child (CodeGeneration.ChildCodeGenerator) writes out with the same
    /// float operations: the radius over the wave's life, its fade, the band that can hit this tick, the hit test, the
    /// knockback side and the built-in ring's segments.
    /// </summary>
    public static class WaveRing
    {
        /// <summary>The built-in ring is drawn as one segment per this many pixels of circumference.</summary>
        public const float SegmentSpacing = 8f;
        public const int MinSegments = 12;
        public const int MaxSegments = 256;
        /// <summary>Each segment is this much longer than its chord, so neighbours overlap and no gap shows.</summary>
        public const float SegmentOverlap = 1f;
        /// <summary>The fade setting is a percent of the wave's life.</summary>
        public const float PercentScale = 100f;
        /// <summary>A whole percent that means "never fades before the end".</summary>
        public const int NoFadePercent = 100;

        /// <summary>
        /// How far through its growth the wave is on tick <paramref name="age"/>: 0 on its first tick, 1 on its last
        /// (<paramref name="duration"/> - 1), so it ends exactly on the end radius.
        /// </summary>
        public static float GrowthProgress(int age, int duration) => Math.Min(1f, age / (float)Math.Max(1, duration - 1));

        /// <summary>The ring's radius on tick <paramref name="age"/> (the generated RadiusAt).</summary>
        public static float RadiusAt(int age, int duration, float startRadius, float endRadius, WaveGrowth growth)
        {
            float t = GrowthProgress(age, duration);
            if (growth == WaveGrowth.FastThenSlow)
                t = 1f - (1f - t) * (1f - t);
            return startRadius + (endRadius - startRadius) * t;
        }

        /// <summary>
        /// Its opacity on tick <paramref name="age"/>: 1 until <paramref name="fadeStartPercent"/> of its life, then linear
        /// down to 0 at the end of its life (age / duration, so the last tick drawn is still faintly visible).
        /// </summary>
        public static float OpacityAt(int age, int duration, int fadeStartPercent)
        {
            float life = age / (float)Math.Max(1, duration);
            float fadeStart = fadeStartPercent / PercentScale;
            if (fadeStartPercent >= NoFadePercent || life <= fadeStart)
                return 1f;
            return Math.Clamp(1f - (life - fadeStart) / (1f - fadeStart), 0f, 1f);
        }

        /// <summary>
        /// The band the edge swept since the last tick, <paramref name="edgeWidth"/> wide around it: from the smaller of this
        /// and the last tick's radius minus half the edge to the larger plus half the edge. A fast ring skips nobody.
        /// </summary>
        public static void Band(int age, int duration, float startRadius, float endRadius, WaveGrowth growth, float edgeWidth,
            out float innerRadius, out float outerRadius)
        {
            float now = RadiusAt(age, duration, startRadius, endRadius, growth);
            float before = RadiusAt(Math.Max(0, age - 1), duration, startRadius, endRadius, growth);
            innerRadius = Math.Max(0f, Math.Min(now, before) - edgeWidth / 2f);
            outerRadius = Math.Max(now, before) + edgeWidth / 2f;
        }

        /// <summary>
        /// Whether an enemy's hitbox reaches into the band: its nearest point is inside the outer circle and its farthest
        /// corner outside the inner one (an enemy wholly inside the inner circle is not touched).
        /// </summary>
        public static bool Touches(Vector2 center, float innerRadius, float outerRadius, Rectangle hitbox)
        {
            Vector2 nearest = Vector2.Clamp(center, new Vector2(hitbox.Left, hitbox.Top), new Vector2(hitbox.Right, hitbox.Bottom));
            if (Vector2.DistanceSquared(nearest, center) > outerRadius * outerRadius)
                return false;

            float farX = Math.Max(Math.Abs(hitbox.Left - center.X), Math.Abs(hitbox.Right - center.X));
            float farY = Math.Max(Math.Abs(hitbox.Top - center.Y), Math.Abs(hitbox.Bottom - center.Y));
            return farX * farX + farY * farY >= innerRadius * innerRadius;
        }

        /// <summary>Knockback away from the centre: the side of it the enemy's hitbox centre is on (generated: target.Hitbox.Center.X).</summary>
        public static int HitDirection(Vector2 center, Rectangle hitbox) => hitbox.Center.X < center.X ? -1 : 1;

        /// <summary>How many segments draw a ring of <paramref name="radius"/>.</summary>
        public static int SegmentCount(float radius) =>
            Math.Clamp((int)MathF.Ceiling(MathHelper.TwoPi * radius / SegmentSpacing), MinSegments, MaxSegments);

        /// <summary>A segment's drawn length: its chord, plus the overlap.</summary>
        public static float SegmentLength(float radius, int segments) => 2f * radius * MathF.Sin(MathHelper.Pi / segments) + SegmentOverlap;

        /// <summary>The colour of an offered choice (written as <c>new Color(r, g, b)</c> in the generated child).</summary>
        public static Color ColorOf(WaveColor color) => color switch
        {
            WaveColor.Gold => new Color(255, 215, 80),
            WaveColor.Orange => new Color(255, 150, 40),
            WaveColor.Red => new Color(255, 70, 60),
            WaveColor.Pink => new Color(255, 120, 200),
            WaveColor.Purple => new Color(170, 90, 255),
            WaveColor.Blue => new Color(80, 130, 255),
            WaveColor.Cyan => new Color(80, 230, 255),
            WaveColor.Green => new Color(90, 230, 110),
            _ => Color.White,
        };
    }
}
