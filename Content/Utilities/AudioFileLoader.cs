using Microsoft.Xna.Framework.Audio;
using NVorbis;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Terraria;
using Terraria.ModLoader;
using Terraria.ModLoader.Assets;
using XPT.Core.Audio.MP3Sharp;

namespace ZensLiveWorkshop.Content.Utilities
{
    /// <summary>
    /// Sound files on disk (the workshop input folder): lists them, loads them into a SoundEffect with the same readers
    /// tModLoader uses for a mod's own .wav/.ogg/.mp3 sounds, and plays them in the previewer at the game's sound
    /// volume. Loaded sounds are cached per file and reloaded when the file changes on disk; <see cref="Unload"/>
    /// disposes them. See the audio-files pattern (DRAFT).
    /// </summary>
    internal static class AudioFileLoader
    {
        /// <summary>The extensions tModLoader can load as a mod sound (AssetInitializer registers a reader for each).</summary>
        public static readonly IReadOnlyList<string> SupportedExtensions = new[] { ".wav", ".ogg", ".mp3" };

        private const float NoPitch = 0f;
        private const float CenterPan = 0f;
        /// <summary>16-bit PCM, as OggReader writes it.</summary>
        private const int BytesPerSample = 2;

        private sealed class CachedSound
        {
            public DateTime LastWrite;
            /// <summary>Null when the file couldn't be read (kept, so a broken file isn't re-read every time it plays).</summary>
            public SoundEffect Sound;
        }

        private static readonly Dictionary<string, CachedSound> Cache = new Dictionary<string, CachedSound>(StringComparer.OrdinalIgnoreCase);

        public static bool IsSupported(string path) =>
            !string.IsNullOrEmpty(path) && SupportedExtensions.Contains(Path.GetExtension(path).ToLowerInvariant());

        /// <summary>The supported sound files directly in <paramref name="folder"/>, sorted by name; empty if the folder is missing.</summary>
        public static IReadOnlyList<string> FindAudioFiles(string folder)
        {
            if (!Directory.Exists(folder))
                return Array.Empty<string>();

            return Directory.GetFiles(folder)
                .Where(IsSupported)
                .OrderBy(Path.GetFileName, StringComparer.OrdinalIgnoreCase)
                .ToList();
        }

        /// <summary>Plays the file once at the game's sound volume. Does nothing (and returns false) when it can't be read.</summary>
        public static bool Play(string path)
        {
            SoundEffect sound = Load(path);
            return sound != null && sound.Play(Main.soundVolume, NoPitch, CenterPan);
        }

        /// <summary>The file as a SoundEffect (cached), or null when it is missing, unsupported or can't be decoded.</summary>
        public static SoundEffect Load(string path)
        {
            if (!IsSupported(path) || !File.Exists(path))
                return null;

            DateTime lastWrite = File.GetLastWriteTimeUtc(path);
            if (Cache.TryGetValue(path, out CachedSound cached) && cached.LastWrite == lastWrite)
                return cached.Sound;

            cached?.Sound?.Dispose();
            SoundEffect sound = Read(path);
            Cache[path] = new CachedSound { LastWrite = lastWrite, Sound = sound };
            return sound;
        }

        public static void Unload()
        {
            foreach (CachedSound cached in Cache.Values)
            {
                cached.Sound?.Dispose();
            }
            Cache.Clear();
        }

        private static SoundEffect Read(string path)
        {
            try
            {
                using FileStream stream = File.OpenRead(path);
                return Path.GetExtension(path).ToLowerInvariant() switch
                {
                    ".wav" => SoundEffect.FromStream(stream),
                    ".ogg" => ReadOgg(stream),
                    _ => ReadMp3(stream),
                };
            }
            catch (Exception exception)
            {
                ModContent.GetInstance<ZensLiveWorkshop>().Logger.Warn($"Couldn't read the sound file \"{path}\": {exception.Message}");
                return null;
            }
        }

        // The decoding below copies tModLoader's own readers (Terraria.ModLoader.Assets: WavReader, OggReader,
        // MP3Reader), so the previewer hears a file the way the exported mod will. Their synchronous FromStream is not
        // public, hence the copy.

        private static SoundEffect ReadOgg(Stream stream)
        {
            using VorbisReader reader = new VorbisReader(stream, true);

            byte[] buffer = new byte[reader.TotalSamples * BytesPerSample * reader.Channels];
            float[] samples = new float[buffer.Length / BytesPerSample];

            reader.ReadSamples(samples, 0, samples.Length);
            OggReader.Convert(samples, buffer);

            return new SoundEffect(buffer, reader.SampleRate, (AudioChannels)reader.Channels);
        }

        private static SoundEffect ReadMp3(Stream stream)
        {
            using MP3Stream mp3Stream = new MP3Stream(stream);
            using MemoryStream decoded = new MemoryStream();

            mp3Stream.CopyTo(decoded);

            // Like MP3Reader: always stereo (its MP3Sharp version has no channel count).
            return new SoundEffect(decoded.ToArray(), mp3Stream.Frequency, AudioChannels.Stereo);
        }
    }
}
