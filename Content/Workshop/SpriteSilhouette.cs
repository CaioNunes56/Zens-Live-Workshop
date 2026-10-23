using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using System;
using System.Collections.Generic;
using System.IO;
using Terraria.ModLoader;

namespace ZensLiveWorkshop.Content.Workshop
{
    /// <summary>
    /// The shape of the projectile sprite as the rigid-body physics sees it, measured from the opaque pixels of the
    /// first animation frame. All positions are in frame pixels (Y down), relative to the frame's top-left corner.
    /// <para>
    /// Drag is looked up per airflow direction in <see cref="SampleCount"/> pre-computed samples: for each direction,
    /// the width of the shadow the sprite casts across the flow (<see cref="ShadowWidth"/>) and where the middle of that
    /// shadow is (<see cref="ShadowCenter"/>), which is the line the drag force acts along.
    /// </para>
    /// </summary>
    public sealed class SpriteSilhouette
    {
        public const int SampleCount = 64;
        /// <summary>Pixels with an alpha at or below this are treated as empty.</summary>
        private const byte AlphaThreshold = 16;

        /// <summary>Analyses by (path, cut), each with the file's write time when analysed. Several sprites can be in use at
        /// once (the projectile's own sprite and Transform Block sprites), so one entry per sprite.</summary>
        private static readonly Dictionary<(string Path, SpriteSheetCut Cut), (DateTime WriteTime, SpriteSilhouette Silhouette)> _cache = new();

        private readonly float[] _shadowWidth = new float[SampleCount];
        private readonly float[] _shadowCenter = new float[SampleCount];

        public int FrameWidth { get; }

        public int FrameHeight { get; }

        /// <summary>Number of opaque pixels. Mass is weight x this.</summary>
        public int PixelCount { get; }

        /// <summary>Center of the opaque area: where the center of mass is for a sprite of even density.</summary>
        public Vector2 AreaCentroid { get; }

        /// <summary>Sum of squared distances of the opaque pixels to <see cref="AreaCentroid"/>.</summary>
        public float SecondMomentAboutCentroid { get; }

        private SpriteSilhouette(byte[] rgba, int sheetWidth, Rectangle frame)
        {
            FrameWidth = frame.Width;
            FrameHeight = frame.Height;

            int count = 0;
            Vector2 sum = Vector2.Zero;
            for (int y = 0; y < frame.Height; y++)
            {
                for (int x = 0; x < frame.Width; x++)
                {
                    if (IsOpaque(rgba, sheetWidth, frame.X + x, frame.Y + y))
                    {
                        count++;
                        sum += new Vector2(x + 0.5f, y + 0.5f);
                    }
                }
            }

            PixelCount = count;
            AreaCentroid = count > 0 ? sum / count : new Vector2(frame.Width / 2f, frame.Height / 2f);

            float secondMoment = 0f;
            Vector2[] pixels = new Vector2[count];
            int index = 0;
            for (int y = 0; y < frame.Height; y++)
            {
                for (int x = 0; x < frame.Width; x++)
                {
                    if (IsOpaque(rgba, sheetWidth, frame.X + x, frame.Y + y))
                    {
                        Vector2 relative = new Vector2(x + 0.5f, y + 0.5f) - AreaCentroid;
                        pixels[index++] = relative;
                        secondMoment += relative.LengthSquared();
                    }
                }
            }
            SecondMomentAboutCentroid = secondMoment;

            BuildShadowTable(pixels);
        }

        /// <summary>
        /// Silhouette of the first frame of <paramref name="path"/> cut with <paramref name="cut"/> (null = whole image).
        /// Cached per path/cut/file version, so the panel, every previewer projectile and the exporter share one analysis.
        /// Returns null when the file can't be read or has no opaque pixels.
        /// </summary>
        public static SpriteSilhouette Get(string path, SpriteSheetCut cut)
        {
            if (string.IsNullOrEmpty(path) || !File.Exists(path))
                return null;

            DateTime writeTime = File.GetLastWriteTimeUtc(path);
            if (_cache.TryGetValue((path, cut), out var entry) && entry.WriteTime == writeTime)
                return entry.Silhouette;

            SpriteSilhouette silhouette = Analyze(path, cut);
            _cache[(path, cut)] = (writeTime, silhouette);
            return silhouette;
        }

        private static SpriteSilhouette Analyze(string path, SpriteSheetCut cut)
        {
            try
            {
                // Raw RGBA without creating a GPU texture (texture-file-io pattern, DRAFT).
                int width, height;
                byte[] rgba;
                using (FileStream source = File.OpenRead(path))
                {
                    Texture2D.TextureDataFromStreamEXT(source, out width, out height, out rgba);
                }

                Rectangle frame = cut != null && cut.SheetWidth == width && cut.SheetHeight == height
                    ? cut.Frames[0]
                    : new Rectangle(0, 0, width, height);

                SpriteSilhouette silhouette = new SpriteSilhouette(rgba, width, frame);
                return silhouette.PixelCount > 0 ? silhouette : null;
            }
            catch (Exception exception)
            {
                ModContent.GetInstance<ZensLiveWorkshop>()?.Logger.Warn($"Could not analyze sprite '{path}': {exception.Message}");
                return null;
            }
        }

        /// <summary>
        /// Shadow width across the flow, in pixels, for air flowing along <paramref name="flowAngle"/>
        /// (radians, frame space, Y down).
        /// </summary>
        public float ShadowWidth(float flowAngle) => Lerp(_shadowWidth, flowAngle);

        /// <summary>The raw <see cref="ShadowWidth"/> samples (index i = flow angle i * 2pi / SampleCount), for the code generator.</summary>
        public IReadOnlyList<float> ShadowWidthSamples => _shadowWidth;

        /// <summary>The raw <see cref="ShadowCenter"/> samples, same indexing as <see cref="ShadowWidthSamples"/>.</summary>
        public IReadOnlyList<float> ShadowCenterSamples => _shadowCenter;

        /// <summary>
        /// Where the middle of the shadow is, measured across the flow from <see cref="AreaCentroid"/> along
        /// (-sin, cos) of <paramref name="flowAngle"/>. The drag force acts along this line.
        /// </summary>
        public float ShadowCenter(float flowAngle) => Lerp(_shadowCenter, flowAngle);

        /// <summary>Moment of inertia around <paramref name="pivot"/> (frame pixels) for a sprite of even density, per unit weight.</summary>
        public float MomentOfInertia(Vector2 pivot) =>
            SecondMomentAboutCentroid + PixelCount * Vector2.DistanceSquared(pivot, AreaCentroid);

        /// <summary>
        /// For each sampled flow direction, project every opaque pixel onto the axis across the flow and count the
        /// 1 px bins that are hit: that's the shadow's width, and the mean of the hit bins is its center.
        /// </summary>
        private void BuildShadowTable(Vector2[] pixels)
        {
            int maxExtent = (int)MathF.Ceiling(MathF.Sqrt(FrameWidth * FrameWidth + FrameHeight * FrameHeight)) + 2;
            bool[] bins = new bool[maxExtent * 2 + 1];

            for (int sample = 0; sample < SampleCount; sample++)
            {
                float angle = sample * MathHelper.TwoPi / SampleCount;
                Vector2 across = new Vector2(-MathF.Sin(angle), MathF.Cos(angle));

                Array.Clear(bins, 0, bins.Length);
                foreach (Vector2 pixel in pixels)
                {
                    int bin = (int)MathF.Round(Vector2.Dot(pixel, across)) + maxExtent;
                    bins[Math.Clamp(bin, 0, bins.Length - 1)] = true;
                }

                int hitCount = 0;
                float hitSum = 0f;
                for (int bin = 0; bin < bins.Length; bin++)
                {
                    if (bins[bin])
                    {
                        hitCount++;
                        hitSum += bin - maxExtent;
                    }
                }

                _shadowWidth[sample] = hitCount;
                _shadowCenter[sample] = hitCount > 0 ? hitSum / hitCount : 0f;
            }
        }

        /// <summary>Linear interpolation in a circular angle table. The generated projectile contains the same function.</summary>
        private static float Lerp(float[] table, float angle)
        {
            float position = MathHelper.WrapAngle(angle) / MathHelper.TwoPi * SampleCount;
            if (position < 0f)
                position += SampleCount;

            int lower = (int)position % SampleCount;
            int upper = (lower + 1) % SampleCount;
            return MathHelper.Lerp(table[lower], table[upper], position - MathF.Floor(position));
        }

        private static bool IsOpaque(byte[] rgba, int sheetWidth, int x, int y)
        {
            int alphaIndex = ((y * sheetWidth) + x) * 4 + 3;
            return alphaIndex < rgba.Length && rgba[alphaIndex] > AlphaThreshold;
        }
    }
}
