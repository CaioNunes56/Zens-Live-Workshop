using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using ZensLiveWorkshop.Content.Workshop;

namespace ZensLiveWorkshop.Content.World
{
    /// <summary>
    /// Every size and position of the workshop arena (<see cref="WorkshopArena"/>, built by <see cref="ArenaGenPass"/>),
    /// in tiles, Terraria coordinates (x to the right, y down, (0, 0) = top-left of the world). Rows are given by their
    /// distance above the floor's top row (<see cref="FloorTopY"/>), so moving the floor moves everything with it.
    /// <code>
    ///  wall |  ceiling   platforms      [stage]      hill   steps  pillar   pool   | wall
    ///  ##   |  ########                                                           |   ##
    ///  ##   |  ◥######◤   ========                    ◢##◣         ##             |   ##
    ///  ##   |                              S         ◢####◣  ▄█    ##             |   ##
    ///  ######################################################################~~~~~~#####
    /// </code>
    /// </summary>
    public static class ArenaLayout
    {
        // World. SubworldLibrary removes space, the oceans and the underworld from a subworld, so it can be this small;
        // Terraria keeps the camera and players ~41 tiles away from the world's edges, so the arena sits well inside.
        public const int WorldWidth = 400;
        public const int WorldHeight = 240;

        // Floor: one solid slab under the whole arena, thick enough for the pool dug into it.
        public const int FloorTopY = 150;
        public const int FloorThickness = 10;

        // Boundary walls: the arena's left and right ends (their leftmost columns), from the floor up.
        public const int LeftWallX = 100;
        public const int RightWallX = 300;
        public const int WallThickness = 4;
        public const int WallHeight = 40;

        // Stage: where the player spawns (Main.spawnTileX/Y: the tile under the player's feet, centred), on a pad of
        // a different block so it's easy to find. Nothing is built above it.
        public const int StageCenterX = 200;
        public const int StageHalfWidth = 11;   // wide enough for the side spots (StageSideOffsetTiles)
        public const int StageLeftX = StageCenterX - StageHalfWidth;
        public const int StageWidth = StageHalfWidth + 1 + StageHalfWidth;   // both halves + the centre column

        // Ceiling section (left of the stage): a low roof to test hitting a ceiling; its two lower corners are sloped.
        public const int CeilingStartX = 108;
        public const int CeilingWidth = 33;
        public const int CeilingClearance = 6;   // empty rows between the floor and the ceiling (the player is 3 tall)
        public const int CeilingThickness = 3;

        // One-way platforms (between the ceiling and the stage).
        public const int PlatformStartX = 150;
        public const int PlatformWidth = 25;
        public const int PlatformHeightAboveFloor = 8;

        // Hill of full slopes (right of the stage): a ramp up, a flat top, a ramp down.
        public const int HillStartX = 218;
        public const int HillHeight = 5;         // = the width of each ramp: one tile up per column
        public const int HillTopWidth = 6;

        // Half-block steps: each step is half a tile higher than the last.
        public const int StepsStartX = 240;
        public const int StepCount = 4;
        public const int StepWidth = 3;

        // A free-standing pillar: a wall closer to the stage than the boundary walls.
        public const int PillarStartX = 258;
        public const int PillarWidth = 3;
        public const int PillarHeight = 12;

        // Water pool dug into the floor near the right wall (must stay shallower than FloorThickness).
        public const int PoolStartX = 268;
        public const int PoolWidth = 23;
        public const int PoolDepth = 5;

        // Blocks.
        public const ushort StructureBlock = TileID.GrayBrick;   // floor, walls, ceiling, hill, steps, pillar
        public const ushort StageBlock = TileID.StoneSlab;       // the stage pad in the floor
        public const ushort PlatformTile = TileID.Platforms;     // frame row 0 = the wooden style
        public const int HalfBlocksPerTile = 2;

        // Map layers: the arena counts as "surface" (sky background) down to the bottom of the floor.
        public const int SurfaceLayerY = FloorTopY + FloorThickness;
        public const int RockLayerY = SurfaceLayerY + FloorThickness;

        // Environment.
        /// <summary>Light every open tile emits (WorkshopArena.GetLight): full white; solid blocks are shaded by the light spreading in.</summary>
        public static readonly Vector3 FullLight = Vector3.One;

        /// <summary>No enemies spawn in the arena (ArenaSpawnBlocker): they would interrupt a test.</summary>
        public const int MaxNaturalSpawns = 0;

        // Stage mode (Plans/StageMode.md): how the screen is split while in the arena, and where the player stands.
        /// <summary>
        /// The left part of the screen the workshop UI covers in the arena (WorkshopUIState, layout ArenaLeftPart);
        /// the rest shows the stage: <see cref="StageCamera"/> centres the stage spot in that uncovered part.
        /// </summary>
        public const float UIScreenWidthFraction = 0.5f;

        /// <summary>
        /// How far down the visible world the stage's floor sits (0 = top edge, 1 = bottom edge): <see cref="StageCamera"/>
        /// keeps the floor under the stage spot (<see cref="FloorWorldYAt"/>) there, so most of the view is the air above
        /// the stage, not the ground under it.
        /// </summary>
        public const float StageFloorScreenFraction = 2f / 3f;

        /// <summary>World pixels per tile.</summary>
        public const int TilePixels = 16;

        /// <summary>
        /// The stage spot in world pixels: the centre of the stage's centre column (the spawn tile). <see cref="StagePlayer"/>
        /// keeps the player's centre on it and <see cref="StageCamera"/> frames it. The Left / Right player spots and the
        /// dummies (<see cref="PlayerSpotWorldX"/>, <see cref="DummySpotsWorldX"/>) are offsets from here.
        /// </summary>
        public static float StageSpotWorldX => (Main.spawnTileX + 0.5f) * TilePixels;

        /// <summary>
        /// How far the side spots are from <see cref="StageSpotWorldX"/>, in tiles (inside the stage pad,
        /// <see cref="StageHalfWidth"/>). Left / Right put the player on one side spot and a dummy on the other; Center puts
        /// the player on the stage spot and a dummy on each side spot (decision 3).
        /// </summary>
        public const int StageSideOffsetTiles = 10;
        public const float StageSideOffset = StageSideOffsetTiles * TilePixels;

        /// <summary>How far above the spawn row the floor search starts (the player is 3 tiles tall).</summary>
        private const int FloorSearchStartAboveSpawn = 3;
        /// <summary>How many rows down the floor search looks (like Player.Spawn's own descent).</summary>
        private const int FloorSearchRows = 50;

        /// <summary>
        /// The top edge, in world pixels, of the first solid tile (or platform) in the column under
        /// <paramref name="worldX"/>, searching down from just above the spawn row: where a dummy stands there. The
        /// spawn row itself when nothing is found. Works for the generated arena and the user's map alike.
        /// </summary>
        public static float FloorWorldYAt(float worldX)
        {
            int x = (int)(worldX / TilePixels);
            int startY = Main.spawnTileY - FloorSearchStartAboveSpawn;
            for (int y = startY; y < startY + FloorSearchRows; y++)
            {
                if (!WorldGen.InWorld(x, y))
                    break;

                Tile tile = Main.tile[x, y];
                if (tile.HasTile && (Main.tileSolid[tile.TileType] || Main.tileSolidTop[tile.TileType]))
                    return y * TilePixels;
            }
            return Main.spawnTileY * TilePixels;
        }

        /// <summary>Where the player's centre stands for <paramref name="position"/>, in world pixels.</summary>
        public static float PlayerSpotWorldX(PlayerModelPosition position) => position switch
        {
            PlayerModelPosition.Left => StageSpotWorldX - StageSideOffset,
            PlayerModelPosition.Right => StageSpotWorldX + StageSideOffset,
            _ => StageSpotWorldX,
        };

        /// <summary>Where the dummies' centres stand for <paramref name="position"/>: the spots the player doesn't take.</summary>
        public static float[] DummySpotsWorldX(PlayerModelPosition position) => position switch
        {
            PlayerModelPosition.Left => [StageSpotWorldX + StageSideOffset],
            PlayerModelPosition.Right => [StageSpotWorldX - StageSideOffset],
            _ => [StageSpotWorldX - StageSideOffset, StageSpotWorldX + StageSideOffset],
        };

        /// <summary>Row <paramref name="rowsAboveFloor"/> rows above the floor's top row (1 = the row just above the floor).</summary>
        public static int RowAboveFloor(int rowsAboveFloor) => FloorTopY - rowsAboveFloor;
    }
}
