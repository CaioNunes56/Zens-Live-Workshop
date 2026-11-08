using Microsoft.Xna.Framework;
using Terraria.ID;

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
        public const int StageHalfWidth = 6;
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
        /// <summary>Light every tile emits (WorkshopArena.GetLight): full white, so the whole arena is fully lit.</summary>
        public static readonly Vector3 FullLight = Vector3.One;

        /// <summary>No enemies spawn in the arena (ArenaSpawnBlocker): they would interrupt a test.</summary>
        public const int MaxNaturalSpawns = 0;

        /// <summary>Row <paramref name="rowsAboveFloor"/> rows above the floor's top row (1 = the row just above the floor).</summary>
        public static int RowAboveFloor(int rowsAboveFloor) => FloorTopY - rowsAboveFloor;
    }
}
