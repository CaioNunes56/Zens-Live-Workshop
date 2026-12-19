using Terraria;
using Terraria.ID;
using Terraria.IO;
using Terraria.WorldBuilding;

namespace ZensLiveWorkshop.Content.World
{
    /// <summary>
    /// Builds the workshop arena: the user's map (<see cref="ArenaMap"/>) when it's usable, otherwise this generated
    /// one (every size and position: <see cref="ArenaLayout"/>). The only gen pass of
    /// <see cref="WorkshopArena"/>, so it runs only when that subworld is generated: normal worlds never see it (it is
    /// not added through ModSystem.ModifyWorldGenTasks).
    /// <para>
    /// SubworldLibrary (SubworldSystem.LoadSubworld, read in its IL) has already sized and cleared the world
    /// (WorldGen.setWorldSize + clearWorld, every tile empty), set Main.worldSurface/rockLayer to 30%/50% of the height
    /// and Main.spawnTileX/Y to the world's centre before calling the passes, so this pass overrides those. Tiles are
    /// written directly (no sounds, dust or tile-break checks, unlike WorldGen.PlaceTile) and framed once at the end.
    /// </para>
    /// </summary>
    public class ArenaGenPass : GenPass
    {
        private const string PassName = "Workshop Arena";
        private const double PassWeight = 1d;   // the only pass: its weight is the whole progress bar
        private const string ProgressMessage = "Building the workshop arena";
        private const string MapProgressMessage = "Loading the workshop arena map";

        public ArenaGenPass() : base(PassName, PassWeight)
        {
        }

        protected override void ApplyPass(GenerationProgress progress, GameConfiguration configuration)
        {
            // The user's map (stage mode step 7) when it's usable; it sets the spawn point and layers itself.
            progress.Message = MapProgressMessage;
            if (ArenaMap.TryLoadInto())
            {
                WorldGen.EveryTileFrame();
                return;
            }

            progress.Message = ProgressMessage;

            Main.worldSurface = ArenaLayout.SurfaceLayerY;
            Main.rockLayer = ArenaLayout.RockLayerY;

            BuildFloorAndWalls();
            BuildStage();
            BuildCeiling();
            BuildPlatforms();
            BuildHill();
            BuildSteps();
            BuildPillar();
            BuildPool();

            // Player.Spawn (no bed here) -> Spawn_SetPositionAtWorldSpawn: the 3x3 tiles above (spawnTileX, spawnTileY)
            // are empty, so the player stands centred on that tile, feet on its top (tModLoader IL, Player.Spawn_*).
            Main.spawnTileX = ArenaLayout.StageCenterX;
            Main.spawnTileY = ArenaLayout.FloorTopY;

            // Frames every tile and wall once (blocks join their neighbours, platforms get their ends): tiles written
            // directly have no frame yet, while WorldGen.PlaceTile would frame each one (it calls SquareTileFrame).
            WorldGen.EveryTileFrame();
        }

        private static void BuildFloorAndWalls()
        {
            int floorWidth = ArenaLayout.RightWallX + ArenaLayout.WallThickness - ArenaLayout.LeftWallX;
            Fill(ArenaLayout.LeftWallX, ArenaLayout.FloorTopY, floorWidth, ArenaLayout.FloorThickness, ArenaLayout.StructureBlock);

            FillAboveFloor(ArenaLayout.LeftWallX, ArenaLayout.WallThickness, ArenaLayout.WallHeight);
            FillAboveFloor(ArenaLayout.RightWallX, ArenaLayout.WallThickness, ArenaLayout.WallHeight);
        }

        private static void BuildStage()
        {
            Fill(ArenaLayout.StageLeftX, ArenaLayout.FloorTopY, ArenaLayout.StageWidth, 1, ArenaLayout.StageBlock);
        }

        private static void BuildCeiling()
        {
            int bottomRow = ArenaLayout.RowAboveFloor(ArenaLayout.CeilingClearance + 1);
            int topRow = bottomRow - ArenaLayout.CeilingThickness + 1;
            int right = ArenaLayout.CeilingStartX + ArenaLayout.CeilingWidth - 1;
            Fill(ArenaLayout.CeilingStartX, topRow, ArenaLayout.CeilingWidth, ArenaLayout.CeilingThickness, ArenaLayout.StructureBlock);

            // Sloped lower corners (tModLoader's SlopeType docs: SlopeUpRight = only top and right solid).
            SetBlock(ArenaLayout.CeilingStartX, bottomRow, ArenaLayout.StructureBlock, SlopeType.SlopeUpRight);
            SetBlock(right, bottomRow, ArenaLayout.StructureBlock, SlopeType.SlopeUpLeft);
        }

        private static void BuildPlatforms()
        {
            int row = ArenaLayout.RowAboveFloor(ArenaLayout.PlatformHeightAboveFloor);
            Fill(ArenaLayout.PlatformStartX, row, ArenaLayout.PlatformWidth, 1, ArenaLayout.PlatformTile);
        }

        private static void BuildHill()
        {
            int height = ArenaLayout.HillHeight;
            int topLeft = ArenaLayout.HillStartX + height;
            int downLeft = topLeft + ArenaLayout.HillTopWidth;

            for (int step = 1; step <= height; step++)
            {
                // Rising to the right: the top tile's bottom and right sides are solid (◢).
                BuildSlopedColumn(ArenaLayout.HillStartX + step - 1, step, SlopeType.SlopeDownRight);
                // Falling to the right: bottom and left solid (◣).
                BuildSlopedColumn(downLeft + height - step, step, SlopeType.SlopeDownLeft);
            }

            FillAboveFloor(topLeft, ArenaLayout.HillTopWidth, height);
        }

        private static void BuildSteps()
        {
            for (int step = 1; step <= ArenaLayout.StepCount; step++)
            {
                int left = ArenaLayout.StepsStartX + (step - 1) * ArenaLayout.StepWidth;
                int fullRows = step / ArenaLayout.HalfBlocksPerTile;
                bool endsInHalfBlock = step % ArenaLayout.HalfBlocksPerTile != 0;

                FillAboveFloor(left, ArenaLayout.StepWidth, fullRows);
                if (!endsInHalfBlock)
                    continue;

                for (int x = left; x < left + ArenaLayout.StepWidth; x++)
                    SetBlock(x, ArenaLayout.RowAboveFloor(fullRows + 1), ArenaLayout.StructureBlock, SlopeType.Solid, halfBlock: true);
            }
        }

        private static void BuildPillar() =>
            FillAboveFloor(ArenaLayout.PillarStartX, ArenaLayout.PillarWidth, ArenaLayout.PillarHeight);

        private static void BuildPool()
        {
            for (int x = ArenaLayout.PoolStartX; x < ArenaLayout.PoolStartX + ArenaLayout.PoolWidth; x++)
            {
                for (int y = ArenaLayout.FloorTopY; y < ArenaLayout.FloorTopY + ArenaLayout.PoolDepth; y++)
                {
                    Tile tile = Main.tile[x, y];
                    tile.ClearTile();
                    tile.LiquidType = LiquidID.Water;
                    tile.LiquidAmount = byte.MaxValue;   // a full tile of water
                }
            }
        }

        /// <summary>A column <paramref name="height"/> tiles tall standing on the floor, its top tile sloped.</summary>
        private static void BuildSlopedColumn(int x, int height, SlopeType topSlope)
        {
            FillAboveFloor(x, 1, height - 1);
            SetBlock(x, ArenaLayout.RowAboveFloor(height), ArenaLayout.StructureBlock, topSlope);
        }

        /// <summary>Solid structure blocks standing on the floor: <paramref name="height"/> rows, from the row above the floor up.</summary>
        private static void FillAboveFloor(int left, int width, int height)
        {
            if (height <= 0)
                return;

            Fill(left, ArenaLayout.RowAboveFloor(height), width, height, ArenaLayout.StructureBlock);
        }

        private static void Fill(int left, int top, int width, int height, ushort type)
        {
            for (int x = left; x < left + width; x++)
            {
                for (int y = top; y < top + height; y++)
                    SetBlock(x, y, type, SlopeType.Solid);
            }
        }

        private static void SetBlock(int x, int y, ushort type, SlopeType slope, bool halfBlock = false)
        {
            Tile tile = Main.tile[x, y];
            tile.HasTile = true;
            tile.TileType = type;
            tile.Slope = slope;
            tile.IsHalfBlock = halfBlock;
        }
    }
}
