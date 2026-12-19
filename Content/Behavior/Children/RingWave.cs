using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ZensLiveWorkshop.Content.Workshop;

namespace ZensLiveWorkshop.Content.Behavior.Children
{
    /// <summary>The Wave Block's settings a ring takes with it when it is spawned (what can't change per spawn: not automatable).</summary>
    public sealed class RingWaveSettings
    {
        public float EdgeWidth { get; init; }

        public int FadeStartPercent { get; init; }

        public WaveGrowth Growth { get; init; }

        public WaveColor Color { get; init; }

        /// <summary>The user's sprite, or null for the built-in ring (also when its file can't be read).</summary>
        public ProjectileSprite Sprite { get; init; }

        /// <summary>Ticks per animation frame of the own sprite (the projectile's frame time).</summary>
        public int FrameTicks { get; init; }

        public bool DealsDamage { get; init; }
    }

    /// <summary>
    /// One Wave Block ring (shape Ring): grows from where it was spawned, from its start to its end radius over its
    /// duration (the per-spawn values ai[0] = start radius, ai[1] = end radius, ai[2] = duration in ticks), fades, and touches
    /// each enemy its edge band reaches (<see cref="WaveRing"/>; once per wave through the host's local NPC immunity).
    /// Drawn as the built-in ring's segments, exactly <see cref="RingWaveSettings.EdgeWidth"/> thick at every size, or as
    /// the user's sprite scaled to the ring's diameter. Generated twin: CodeGeneration.ChildCodeGenerator.
    /// </summary>
    public sealed class RingWave : ChildBehavior
    {
        public const int StartRadiusAi = 0;
        public const int EndRadiusAi = 1;
        public const int DurationAi = 2;

        private readonly RingWaveSettings _settings;
        private int _frameIndex;
        private int _frameTickCounter;

        public RingWave(RingWaveSettings settings)
        {
            _settings = settings;
        }

        public override bool DealsDamage => _settings.DealsDamage;

        public override int LifetimeTicks(IChildBody body) => Duration(body);

        private static int Duration(IChildBody body) => System.Math.Max(1, (int)body.Ai(DurationAi));

        private float RadiusAt(IChildBody body, int age) =>
            WaveRing.RadiusAt(age, Duration(body), body.Ai(StartRadiusAi), body.Ai(EndRadiusAi), _settings.Growth);

        /// <summary>The own sprite's animation, the projectile's rule: if (++counter &gt;= frameTicks) next frame.</summary>
        public override void Tick(IChildBody body)
        {
            SpriteSheetCut cut = _settings.Sprite?.Cut;
            if (cut == null || !cut.IsAnimated)
                return;

            if (++_frameTickCounter >= _settings.FrameTicks)
            {
                _frameTickCounter = 0;
                _frameIndex = (_frameIndex + 1) % cut.FrameCount;
            }
        }

        public override bool TryGetDamageBand(IChildBody body, out float innerRadius, out float outerRadius)
        {
            WaveRing.Band(body.AgeTicks, Duration(body), body.Ai(StartRadiusAi), body.Ai(EndRadiusAi), _settings.Growth, _settings.EdgeWidth,
                out innerRadius, out outerRadius);
            return _settings.DealsDamage;
        }

        public override bool Touches(IChildBody body, Rectangle enemyHitbox)
        {
            WaveRing.Band(body.AgeTicks, Duration(body), body.Ai(StartRadiusAi), body.Ai(EndRadiusAi), _settings.Growth, _settings.EdgeWidth,
                out float inner, out float outer);
            return WaveRing.Touches(body.Center, inner, outer, enemyHitbox);
        }

        public override int HitDirection(IChildBody body, Rectangle enemyHitbox) => WaveRing.HitDirection(body.Center, enemyHitbox);

        public override void Draw(IChildBody body, IChildCanvas canvas)
        {
            float radius = RadiusAt(body, body.AgeTicks);
            if (radius <= 0f)
                return;

            Color color = WaveRing.ColorOf(_settings.Color) * WaveRing.OpacityAt(body.AgeTicks, Duration(body), _settings.FadeStartPercent);
            Texture2D sprite = _settings.Sprite != null ? canvas.TextureOf(_settings.Sprite) : null;
            if (sprite != null)
            {
                DrawSprite(body, canvas, sprite, radius, color);
                return;
            }

            DrawSegments(body, canvas, radius, color);
        }

        /// <summary>The own sprite's current frame, unrotated, its width the ring's diameter.</summary>
        private void DrawSprite(IChildBody body, IChildCanvas canvas, Texture2D texture, float radius, Color color)
        {
            SpriteSheetCut cut = _settings.Sprite.AnimatedCutFor(texture.Width, texture.Height);
            Rectangle frame = cut != null ? cut.Frames[_frameIndex % cut.FrameCount] : new Rectangle(0, 0, texture.Width, texture.Height);
            canvas.DrawCentered(texture, body.Center, frame, color, 2f * radius / frame.Width);
        }

        /// <summary>The built-in ring: segments around the circle, each its chord long and the edge width thick.</summary>
        private void DrawSegments(IChildBody body, IChildCanvas canvas, float radius, Color color)
        {
            Texture2D segment = canvas.RingSegment;
            if (segment == null)
                return;

            int segments = WaveRing.SegmentCount(radius);
            float length = WaveRing.SegmentLength(radius, segments);
            Vector2 origin = new Vector2(segment.Width / 2f, segment.Height / 2f);
            Vector2 scale = new Vector2(length / segment.Width, _settings.EdgeWidth / segment.Height);
            Rectangle source = new Rectangle(0, 0, segment.Width, segment.Height);
            float margin = System.Math.Max(length, _settings.EdgeWidth);
            for (int i = 0; i < segments; i++)
            {
                float angle = MathHelper.TwoPi * i / segments;
                Vector2 position = body.Center + new Vector2(System.MathF.Cos(angle), System.MathF.Sin(angle)) * radius;
                if (!canvas.IsVisible(position, margin))
                    continue;
                canvas.Draw(segment, position, source, color, angle + MathHelper.PiOver2, origin, scale);
            }
        }
    }
}
