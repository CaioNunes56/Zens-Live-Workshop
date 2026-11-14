using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using System;
using System.Collections.Generic;
using Terraria.GameContent;

using ZensLiveWorkshop.Content.Utilities;

namespace ZensLiveWorkshop.Content.Previewer
{
    /// <summary>
    /// The menu previewer's stand-in for what only a world has (Plans/NewBlocks.md M6): particles (vanilla dust is only
    /// updated in a world) and screen shake (the menu has no game camera). Owned by <see cref="PlayerPreviewer"/>, stepped
    /// at the simulation's fixed 1/60 s with the projectiles, filled through <see cref="PreviewWorld"/> (the blocks'
    /// IBehaviorWorld in the menu). Positions are in simulation space (spawn-relative, unzoomed, Y down, like
    /// SimulatorProjectile.Center). An approximation by design: each vanilla dust type has its own update code, so only the
    /// arena shows the real look. See the preview-effects pattern (DRAFT).
    /// </summary>
    internal sealed class PreviewEffects
    {
        // --- Particles: a generic dust update (what the old commented-out DrawDust approximated), not any one dust type.
        /// <summary>Velocity kept per tick (air drag).</summary>
        private const float ParticleDrag = 0.98f;
        /// <summary>Added to the falling speed per tick unless the particle has no gravity (px/tick^2).</summary>
        private const float ParticleGravity = 0.1f;
        /// <summary>Scale lost per tick: a particle of scale 1 lasts about a second.</summary>
        private const float ParticleShrinkPerTick = 0.015f;
        /// <summary>Spin per tick for each px/tick of horizontal speed (radians).</summary>
        private const float ParticleSpinPerSpeed = 0.1f;
        /// <summary>Oldest particles are dropped beyond this many (a Repeat in front of a big burst could flood the box).</summary>
        private const int MaxParticles = 600;

        // --- Dust sheet (TextureAssets.Dust), from the IL of vanilla Dust.NewDust in tModLoader.dll: frame.X = 10 * type,
        // frame.Y = 10 * Main.rand.Next(3); while type >= 100: type -= 100, X -= 1000, Y += 30; an 8 x 8 frame.
        private const int DustCellSize = 10;
        private const int DustFrameSize = 8;
        private const int DustVariants = 3;
        private const int DustTypesPerRow = 100;
        private const int DustRowBlockHeight = DustCellSize * DustVariants;
        private static readonly Vector2 DustOrigin = new Vector2(DustFrameSize / 2f, DustFrameSize / 2f);

        /// <summary>Ticks per second of the shake formula (PunchCameraModifier counts frames at 60 per second).</summary>
        private const float ShakeFramesPerSecond = 60f;

        private struct Particle
        {
            public Vector2 Position;
            public Vector2 Velocity;
            public float Scale;
            public float Rotation;
            public Rectangle Frame;
            public bool NoGravity;
        }

        private sealed class Shake
        {
            public Vector2 From;
            public Vector2 Direction;
            public float Strength;
            public float VibrationsPerSecond;
            public int Frames;
            public float Range;
            public int FramesLasted;
        }

        private readonly List<Particle> _particles = new List<Particle>();

        /// <summary>Splash flashes (Splash Burst, the automatic splash on hit), stepped with the simulation, drawn by PlayerPreviewer with "Show damage area".</summary>
        public DamageAreaFlashes Flashes { get; } = new DamageAreaFlashes();
        private readonly List<Shake> _shakes = new List<Shake>();
        private readonly Random _random = new Random();

        public void AddParticle(Vector2 position, int dustType, Vector2 velocity, float scale, bool noGravity)
        {
            if (_particles.Count >= MaxParticles)
                _particles.RemoveAt(0);

            _particles.Add(new Particle
            {
                Position = position,
                Velocity = velocity,
                Scale = scale,
                Frame = DustFrame(dustType, _random.Next(DustVariants)),
                NoGravity = noGravity,
            });
        }

        public void AddShake(Vector2 from, Vector2 direction, float strength, float vibrationsPerSecond, int frames, float range)
        {
            if (frames <= 0)
                return;

            _shakes.Add(new Shake
            {
                From = from,
                Direction = direction,
                Strength = strength,
                VibrationsPerSecond = vibrationsPerSecond,
                Frames = frames,
                Range = range,
            });
        }

        /// <summary>One simulation tick: particles move, slow down, fall (unless they float), spin and shrink; shakes age.</summary>
        public void Step()
        {
            for (int i = _particles.Count - 1; i >= 0; i--)
            {
                Particle particle = _particles[i];
                particle.Position += particle.Velocity;
                particle.Velocity *= ParticleDrag;
                if (!particle.NoGravity)
                    particle.Velocity.Y += ParticleGravity;
                particle.Rotation += particle.Velocity.X * ParticleSpinPerSpeed;
                particle.Scale -= ParticleShrinkPerTick;

                if (particle.Scale <= 0f)
                    _particles.RemoveAt(i);
                else
                    _particles[i] = particle;
            }

            Flashes.Step();

            for (int i = _shakes.Count - 1; i >= 0; i--)
            {
                _shakes[i].FramesLasted++;
                if (_shakes[i].FramesLasted >= _shakes[i].Frames)
                    _shakes.RemoveAt(i);
            }
        }

        /// <summary>
        /// The camera offset of the running shakes (simulation pixels; the picture moves by minus this), seen from
        /// <paramref name="viewCentre"/> (the menu's stand-in for the camera: the player). PunchCameraModifier.Update's formula,
        /// read from its IL: direction * cos(framesLasted / 60 * vibrations * 2 pi) * strength * (1 - framesLasted / frames)
        /// * (1 - distance / range), each factor clamped to [0, 1].
        /// </summary>
        public Vector2 ShakeOffset(Vector2 viewCentre)
        {
            Vector2 offset = Vector2.Zero;
            foreach (Shake shake in _shakes)
            {
                float wave = MathF.Cos(shake.FramesLasted / ShakeFramesPerSecond * shake.VibrationsPerSecond * MathHelper.TwoPi);
                float fade = 1f - Math.Clamp(shake.FramesLasted / (float)shake.Frames, 0f, 1f);
                float falloff = shake.Range > 0f ? 1f - Math.Clamp(Vector2.Distance(shake.From, viewCentre) / shake.Range, 0f, 1f) : 1f;
                offset += shake.Direction * wave * shake.Strength * fade * falloff;
            }
            return offset;
        }

        /// <summary>
        /// Draws the particles from the vanilla dust sheet. <paramref name="toScreen"/> converts a simulation position to
        /// the screen (shake included); particles outside <paramref name="visibleArea"/> are dropped.
        /// </summary>
        public void DrawParticles(SpriteBatch spriteBatch, Func<Vector2, Vector2> toScreen, float zoom, Rectangle visibleArea)
        {
            if (_particles.Count == 0)
                return;

            Texture2D sheet = TextureAssets.Dust?.Value;
            for (int i = _particles.Count - 1; i >= 0; i--)
            {
                Particle particle = _particles[i];
                Vector2 screen = toScreen(particle.Position);
                if (!visibleArea.Contains((int)screen.X, (int)screen.Y))
                {
                    _particles.RemoveAt(i);
                    continue;
                }
                if (sheet == null)
                    continue;

                spriteBatch.Draw(sheet, screen, particle.Frame, Color.White, particle.Rotation, DustOrigin, particle.Scale * zoom, SpriteEffects.None, 0f);
            }
        }

        /// <summary>Clears everything (the previewer was rebuilt).</summary>
        public void Clear()
        {
            _particles.Clear();
            _shakes.Clear();
        }

        /// <summary>The sheet cell of a vanilla dust type (see the constants above); modded dust types aren't offered.</summary>
        private static Rectangle DustFrame(int dustType, int variant)
        {
            int type = Math.Max(0, dustType);
            int x = DustCellSize * type;
            int y = DustCellSize * variant;
            while (type >= DustTypesPerRow)
            {
                type -= DustTypesPerRow;
                x -= DustCellSize * DustTypesPerRow;
                y += DustRowBlockHeight;
            }
            return new Rectangle(x, y, DustFrameSize, DustFrameSize);
        }
    }
}
