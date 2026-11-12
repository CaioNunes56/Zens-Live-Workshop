using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.ObjectData;

namespace ZensLiveWorkshop.Content.World
{
    /// <summary>
    /// The arena's target dummy (stage mode decision 7): our own NPC that behaves like vanilla's Target Dummy. It takes
    /// hits and shows their damage numbers but never dies (<c>NPC.immortal</c>), deals no damage, doesn't move, fall or
    /// get knocked back, never despawns and draws no health bar. Not vanilla's dummy because that one is a tile with a
    /// tile entity, which the frozen arena doesn't update and which can't be moved by the position buttons.
    /// <see cref="StageDummySystem"/> spawns, places and removes them; this class only holds them still.
    /// A dummy in the world is what finally lets the workshop's "On hit NPC" event run (the menu previewer has no NPCs).
    /// Sprite: the placed Target Dummy tile's art (<see cref="PreDraw"/>), the same size as the hitbox. Hidden from the
    /// Bestiary (<see cref="SetStaticDefaults"/>): it only exists in the arena.
    /// </summary>
    public class StageDummy : ModNPC
    {
        /// <summary>Vanilla's placed Target Dummy is 2 x 3 tiles; the hitbox matches it.</summary>
        private const int HitboxWidth = 32;
        private const int HitboxHeight = 48;

        /// <summary>The placed dummy's tile sheet (a vanilla texture path instead of a .png next to this file).</summary>
        public override string Texture => $"Terraria/Images/Tiles_{TileID.TargetDummy}";
        /// <summary>Never reached in practice (immortal), but Terraria needs a positive maximum.</summary>
        private const int DummyLifeMax = 1000;
        /// <summary>The tile style drawn (0 = the only Target Dummy style), its first frame (facing as placed).</summary>
        private const int TileStyle = 0;

        public override void SetStaticDefaults()
        {
            // Hide = true: BestiaryDatabaseNPCsPopulator leaves it out and ContentSamples.BestiaryHelper hides it.
            NPCID.Sets.NPCBestiaryDrawOffset[Type] = new NPCID.Sets.NPCBestiaryDrawModifiers() { Hide = true };
        }

        public override void SetDefaults()
        {
            NPC.width = HitboxWidth;
            NPC.height = HitboxHeight;
            NPC.lifeMax = DummyLifeMax;
            NPC.immortal = true;
            NPC.damage = 0;
            NPC.defense = 0;
            NPC.knockBackResist = 0f;
            NPC.aiStyle = -1;           // our own AI below
            NPC.noGravity = true;
            NPC.noTileCollide = true;
            NPC.friendly = false;       // the player's weapons and projectiles hit it
            NPC.value = 0f;
            NPC.npcSlots = 0f;
            NPC.HitSound = SoundID.NPCHit1;
        }

        /// <summary>Holds still: <see cref="StageDummySystem"/> sets the position.</summary>
        public override void AI()
        {
            NPC.velocity = Vector2.Zero;
        }

        /// <summary>False = Terraria's despawn check never removes it (only StageDummySystem does).</summary>
        public override bool CheckActive() => false;

        /// <summary>No health bar, like vanilla's dummy.</summary>
        public override bool? DrawHealthBar(byte hbPosition, ref float scale, ref Vector2 position) => false;

        /// <summary>
        /// Draws the placed dummy the way the tile is drawn: each cell of the first frame from the tile sheet, one tile
        /// apart, bottom row on the NPC's bottom (a cell taller than a tile reaches into the floor, as on a real tile).
        /// Cell sizes come from the tile's TileObjectData, not hard-coded. False = skip vanilla's NPC drawing.
        /// </summary>
        public override bool PreDraw(SpriteBatch spriteBatch, Vector2 screenPos, Color drawColor)
        {
            TileObjectData data = TileObjectData.GetTileData(TileID.TargetDummy, TileStyle);
            if (data == null)
                return true;

            Main.instance.LoadTiles(TileID.TargetDummy);
            Texture2D sheet = TextureAssets.Tile[TileID.TargetDummy].Value;

            Vector2 topLeft = NPC.Bottom - new Vector2(data.Width * ArenaLayout.TilePixels / 2f, data.Height * ArenaLayout.TilePixels) - screenPos;
            int sourceY = 0;
            for (int row = 0; row < data.Height; row++)
            {
                int cellHeight = data.CoordinateHeights[row];
                for (int column = 0; column < data.Width; column++)
                {
                    Rectangle source = new Rectangle(column * (data.CoordinateWidth + data.CoordinatePadding), sourceY, data.CoordinateWidth, cellHeight);
                    Vector2 cellPosition = topLeft + new Vector2(column * ArenaLayout.TilePixels, row * ArenaLayout.TilePixels);
                    spriteBatch.Draw(sheet, cellPosition, source, drawColor);
                }
                sourceY += cellHeight + data.CoordinatePadding;
            }
            return false;
        }
    }
}
