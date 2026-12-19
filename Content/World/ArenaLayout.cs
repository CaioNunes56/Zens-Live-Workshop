using System;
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
        public const int StageHalfWidth = 11;   // the generated arena's pad (the side spots are set for the user's map)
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
        /// The stage spot in world pixels: the centre of the spawn tile's column. The two side spots, where the player and
        /// the dummies stand (<see cref="PlayerSpotWorldX"/>, <see cref="DummySpotsWorldX"/>), are offsets from here.
        /// </summary>
        public static float StageSpotWorldX => (Main.spawnTileX + 0.5f) * TilePixels;

        /// <summary>
        /// The side spots, in tiles from <see cref="StageSpotWorldX"/> (negative = left), chosen by the user on their map
        /// (2026-11-12): the left one on the stage pad, the right one just left of the picnic table. Every position uses
        /// the same two spots, so the scene and the camera (<see cref="SceneCentreWorldX"/>) don't change with it
        /// (decision 3): Left = player on the left spot, a dummy on the right one; Right = swapped; Center = the player
        /// halfway between them and a dummy on each. Not mirrored around the spawn: on the map the building left of the
        /// stage would put a dummy on its roof.
        /// </summary>
        public const int LeftSpotOffsetTiles = -10;
        public const int RightSpotOffsetTiles = 28;
        public static float LeftSpotWorldX => StageSpotWorldX + (LeftSpotOffsetTiles * TilePixels);
        public static float RightSpotWorldX => StageSpotWorldX + (RightSpotOffsetTiles * TilePixels);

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
            PlayerModelPosition.Left => LeftSpotWorldX,
            PlayerModelPosition.Right => RightSpotWorldX,
            _ => (LeftSpotWorldX + RightSpotWorldX) / 2f,
        };

        /// <summary>
        /// "Dummies can be pushed" (Push Block tests): a pushed dummy is put back on its spot after standing still this many
        /// ticks (2 s), so it can be seen flying and landing first.
        /// </summary>
        public const int DummyReturnTicks = 120;

        /// <summary>Where the dummies' centres stand for <paramref name="position"/>: the side spots the player doesn't take.</summary>
        public static float[] DummySpotsWorldX(PlayerModelPosition position) => position switch
        {
            PlayerModelPosition.Left => [RightSpotWorldX],
            PlayerModelPosition.Right => [LeftSpotWorldX],
            _ => [LeftSpotWorldX, RightSpotWorldX],
        };

        /// <summary>
        /// The middle of the scene for <paramref name="position"/>, in world pixels: halfway between the leftmost and the
        /// rightmost of the player's spot and the dummies' spots. <see cref="StageCamera"/> centres it in the uncovered
        /// part of the screen, so the player and the dummies stay in view at any resolution and spacing (2026-11-12).
        /// </summary>
        public static float SceneCentreWorldX(PlayerModelPosition position)
        {
            float left = PlayerSpotWorldX(position);
            float right = left;
            foreach (float dummyX in DummySpotsWorldX(position))
            {
                left = MathF.Min(left, dummyX);
                right = MathF.Max(right, dummyX);
            }
            return (left + right) / 2f;
        }

        /// <summary>Row <paramref name="rowsAboveFloor"/> rows above the floor's top row (1 = the row just above the floor).</summary>
        public static int RowAboveFloor(int rowsAboveFloor) => FloorTopY - rowsAboveFloor;
    }
}
