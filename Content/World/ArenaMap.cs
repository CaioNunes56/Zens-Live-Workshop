using System;
using System.IO;
using Terraria;
using Terraria.ID;
using Terraria.IO;
using Terraria.ModLoader;

namespace ZensLiveWorkshop.Content.World
{
    /// <summary>
    /// The user's arena map (stage mode step 7): a world file made in TEdit, shipped in the mod
    /// (<see cref="MapPath"/>), whose tiles become the arena instead of the generated one (<see cref="ArenaGenPass"/>
    /// falls back to building its own when the map can't be used, and logs why).
    /// <para>
    /// On mod load the file's bytes are cached and its header read for the world size, spawn point (= the stage spot:
    /// where the player stands) and surface/cavern heights. On arena generation <see cref="TryLoadInto"/> reads its
    /// tiles, walls and liquids with Terraria's own loader (WorldFile.LoadFileFormatHeader + LoadWorldTiles, both
    /// public in tModLoader 2026.9); chests, signs, NPCs and tile entities in the map are not loaded.
    /// </para>
    /// <para>
    /// The header is read by hand (not with WorldFile.LoadHeader, which would overwrite the world's name, id, bosses,
    /// time...), in the field order of LoadHeader's IL for versions <see cref="OldestReadableVersion"/> and up. This
    /// tModLoader reads world versions up to Main.curRelease (279 = Terraria 1.4.4.9): a map saved by a newer TEdit
    /// format (e.g. 326) has extra fields and is refused, so save it from TEdit as 1.4.4.9. Pattern <c>arena-map.md</c>.
    /// </para>
    /// </summary>
    public class ArenaMap : ModSystem
    {
        /// <summary>The map's path inside the mod (the .wld is packed into the .tmod like any other file).</summary>
        public const string MapPath = "Content/World/WorkshopArena.wld";

        /// <summary>The header layout read below holds from this version (every LoadHeader field gate is at or below it).</summary>
        private const int OldestReadableVersion = 267;
        /// <summary>File-format header (version >= 135): version, magic + file type, revision, favourite flags.</summary>
        private const int FormatHeaderBytes = sizeof(int) + sizeof(ulong) + sizeof(uint) + sizeof(ulong);
        private const int GuidBytes = 16;
        /// <summary>drunk, getGood, tenthAnniversary, dontStarve, notTheBees, remix, noTraps, zenith (versions 222..267).</summary>
        private const int SecretSeedFlags = 8;
        /// <summary>treeX[3], treeStyle[4], caveBackX[3], caveBackStyle[4], iceBackStyle, jungleBackStyle, hellBackStyle.</summary>
        private const int BackgroundInts = 17;
        /// <summary>positions[] index of the tiles section (0 = the header).</summary>
        private const int TilesSection = 1;

        private static byte[] _bytes;

        /// <summary>True when the map was found and its header is usable; false = the generated arena is built instead.</summary>
        public static bool IsAvailable { get; private set; }
        /// <summary>Why the map isn't used (null when it is).</summary>
        public static string Problem { get; private set; }

        public static int Width { get; private set; }
        public static int Height { get; private set; }
        public static int SpawnTileX { get; private set; }
        public static int SpawnTileY { get; private set; }
        private static double _worldSurface;
        private static double _rockLayer;

        public override void OnModLoad()
        {
            Read();
            if (IsAvailable)
                Mod.Logger.Info($"Arena map {MapPath}: {Width} x {Height} tiles, stage (spawn) at {SpawnTileX}, {SpawnTileY}.");
            else
                Mod.Logger.Warn($"Arena map not used, the generated arena is built instead: {Problem}");
        }

        public override void Unload()
        {
            _bytes = null;
            IsAvailable = false;
            Problem = null;
        }

        private void Read()
        {
            if (!Mod.FileExists(MapPath))
            {
                Problem = $"{MapPath} isn't in the mod.";
                return;
            }

            byte[] bytes = Mod.GetFileBytes(MapPath);
            try
            {
                using BinaryReader reader = new BinaryReader(new MemoryStream(bytes));
                int version = reader.ReadInt32();
                if (version < OldestReadableVersion || version > Main.curRelease)
                {
                    Problem = $"it was saved as world version {version}, this tModLoader reads {OldestReadableVersion} to {Main.curRelease}: save it from TEdit as Terraria 1.4.4.9.";
                    return;
                }

                reader.BaseStream.Position = FormatHeaderBytes;
                short sectionCount = reader.ReadInt16();
                int headerPosition = reader.ReadInt32();
                if (sectionCount <= TilesSection)
                {
                    Problem = "its file header has no tiles section.";
                    return;
                }

                reader.BaseStream.Position = headerPosition;
                ReadHeader(reader);
            }
            catch (Exception e) when (e is EndOfStreamException or IOException)
            {
                Problem = $"it couldn't be read ({e.Message}).";
                return;
            }

            if (SpawnTileX <= 0 || SpawnTileX >= Width || SpawnTileY <= 0 || SpawnTileY >= Height)
            {
                Problem = $"its spawn point ({SpawnTileX}, {SpawnTileY}) is outside the world: set it on the stage in TEdit.";
                return;
            }

            _bytes = bytes;
            IsAvailable = true;
        }

        /// <summary>WorldFile.LoadHeader's fields up to rockLayer, for versions >= <see cref="OldestReadableVersion"/>.</summary>
        private static void ReadHeader(BinaryReader reader)
        {
            reader.ReadString();                        // world name
            reader.ReadString();                        // seed
            reader.ReadUInt64();                        // world generator version
            reader.ReadBytes(GuidBytes);                // unique id
            reader.ReadInt32();                         // world id
            for (int i = 0; i < 4; i++)
                reader.ReadInt32();                     // left, right, top, bottom (pixels)
            Height = reader.ReadInt32();
            Width = reader.ReadInt32();
            reader.ReadInt32();                         // game mode
            for (int i = 0; i < SecretSeedFlags; i++)
                reader.ReadBoolean();
            reader.ReadInt64();                         // creation time
            reader.ReadByte();                          // moon type
            for (int i = 0; i < BackgroundInts; i++)
                reader.ReadInt32();
            SpawnTileX = reader.ReadInt32();
            SpawnTileY = reader.ReadInt32();
            _worldSurface = reader.ReadDouble();
            _rockLayer = reader.ReadDouble();
        }

        /// <summary>
        /// Fills the world being generated with the map's tiles and sets the spawn point and layer heights from it.
        /// Only during arena generation, with the world already sized to the map (<see cref="WorkshopArena.Width"/>).
        /// False if the map isn't available or doesn't fit; then nothing was loaded and the caller builds its own arena.
        /// </summary>
        public static bool TryLoadInto()
        {
            if (!IsAvailable)
                return false;

            if (Main.maxTilesX != Width || Main.maxTilesY != Height)
            {
                ModContent.GetInstance<ZensLiveWorkshop>().Logger.Warn($"Arena map is {Width} x {Height}, the world {Main.maxTilesX} x {Main.maxTilesY}: building the generated arena.");
                return false;
            }

            using BinaryReader reader = new BinaryReader(new MemoryStream(_bytes));
            // Also sets WorldFile's version number, which LoadWorldTiles reads to decode the tiles.
            if (!WorldFile.LoadFileFormatHeader(reader, out bool[] importance, out int[] positions))
                return false;

            reader.BaseStream.Position = positions[TilesSection];
            WorldFile.LoadWorldTiles(reader, importance);
            RemovePots();

            Main.spawnTileX = SpawnTileX;
            Main.spawnTileY = SpawnTileY;
            Main.worldSurface = _worldSurface;
            Main.rockLayer = _rockLayer;
            return true;
        }

        /// <summary>
        /// Takes every pot out of the loaded map (the user's map had one on the stage, where the player stands). The arena
        /// keeps none: a projectile or a swing breaks a pot into coins, hearts and items, which don't belong on a test
        /// stage. Each tile of a pot is cleared before the gen pass frames the world (WorldGen.EveryTileFrame), so no
        /// break effect or drop ever happens.
        /// </summary>
        private static void RemovePots()
        {
            for (int x = 0; x < Main.maxTilesX; x++)
            {
                for (int y = 0; y < Main.maxTilesY; y++)
                {
                    Tile tile = Main.tile[x, y];
                    if (tile.HasTile && tile.TileType == TileID.Pots)
                        tile.ClearTile();
                }
            }
        }
    }
}
