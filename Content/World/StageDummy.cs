using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.ObjectData;
using ZensLiveWorkshop.Content.Utilities;
using ZensLiveWorkshop.Content.Workshop.Definitions;

namespace ZensLiveWorkshop.Content.World
{
    /// <summary>
    /// The arena's target dummy (stage mode decision 7): our own NPC that behaves like vanilla's Target Dummy. It takes
    /// hits and shows their damage numbers but never dies, deals no damage, doesn't move, fall or get knocked back, never
    /// despawns and draws no health bar. Not <c>NPC.immortal</c> (Plans/NewBlocks.md Q5, 2026-11-13): vanilla's
    /// <c>NPC.CanBeChasedBy</c> is false for an immortal NPC, so homing (the Homing Block, its generated code and every
    /// vanilla homing weapon) would ignore it. Instead its life is refilled every tick (<see cref="AI"/>) and
    /// <see cref="CheckDead"/> refuses to die, so even a hit bigger than its life can't kill it. Not vanilla's dummy because that one is a tile with a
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
        /// <summary>Refilled every tick and on a would-be death (<see cref="CheckDead"/>), so its size only has to be positive.</summary>
        private const int DummyLifeMax = 1000;
        /// <summary>Pushable mode: the share of its horizontal speed a dummy on the floor keeps each tick (aiStyle -1 has no friction of its own).</summary>
        private const float GroundFriction = 0.9f;
        /// <summary>Pushable mode: below this horizontal speed (pixels per tick) a dummy on the floor stops.</summary>
        private const float StopSpeed = 0.1f;
        /// <summary>Pushable mode: full knockback (multiplies every push and hit knockback).</summary>
        private const float PushableKnockBackResist = 1f;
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
            NPC.immortal = false;       // chaseable by homing (CanBeChasedBy); never dies: AI and CheckDead refill its life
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

        /// <summary>
        /// Ticks in a row it stood still (pushable mode); <see cref="StageDummySystem"/> puts it back on its spot once this
        /// reaches <see cref="ArenaLayout.DummyReturnTicks"/>.
        /// </summary>
        public int TicksStill { get; private set; }

        /// <summary>
        /// Refills its life. Normally holds still (<see cref="StageDummySystem"/> sets the position). With "Dummies can be
        /// pushed" (WorkshopProject.Current.Stage.DummiesPushable, read every tick so the checkbox applies at once) it gets
        /// gravity, tile collision (both applied by NPC.UpdateNPC after AI for any aiStyle) and full knockback, slows down on
        /// the floor, and counts the ticks it stands still.
        /// </summary>
        public override void AI()
        {
            NPC.life = NPC.lifeMax;

            bool pushable = WorkshopProject.Current.Stage.DummiesPushable;
            NPC.noGravity = !pushable;
            NPC.noTileCollide = !pushable;
            NPC.knockBackResist = pushable ? PushableKnockBackResist : 0f;
            if (!pushable)
            {
                NPC.velocity = Vector2.Zero;
                TicksStill = 0;
                return;
            }

            if (NPC.velocity.Y == 0f)
            {
                NPC.velocity.X *= GroundFriction;
                if (System.Math.Abs(NPC.velocity.X) < StopSpeed)
                    NPC.velocity.X = 0f;
            }
            TicksStill = NPC.velocity == Vector2.Zero ? TicksStill + 1 : 0;
        }

        /// <summary>
        /// Reached when a hit (or damage over time) took its life to 0 (NPC.checkDead calls NPCLoader.CheckDead before it
        /// kills: NPC.cs.patch; ModNPC.CheckDead docs: "Return false to stop this NPC from being killed"): refill and live.
        /// </summary>
        public override bool CheckDead()
        {
            NPC.life = NPC.lifeMax;
            return false;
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
        /// <summary>Whether this is the active stage dummy with the lowest index (the one that draws the shared flashes).</summary>
        private bool IsFirstDummy()
        {
            for (int i = 0; i < NPC.whoAmI; i++)
            {
                if (Main.npc[i].active && Main.npc[i].type == Type)
                    return false;
            }
            return true;
        }

        public override bool PreDraw(SpriteBatch spriteBatch, Vector2 screenPos, Color drawColor)
        {
            // The splash flashes (Splash Burst, the splash on hit) with "Show damage area": drawn once per frame, by the first
            // dummy (a dummy is always there in the arena; the flash may outlive the projectile, e.g. a burst on death).
            if (WorkshopProject.Current.Stage.ShowDamageArea && IsFirstDummy())
                DamageAreaFlashes.InWorld.Draw(spriteBatch, worldPosition => worldPosition - screenPos, 1f);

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
