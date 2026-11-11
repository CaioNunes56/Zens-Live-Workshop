using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace ZensLiveWorkshop.Content.World
{
    /// <summary>
    /// The arena's target dummy (stage mode decision 7): our own NPC that behaves like vanilla's Target Dummy. It takes
    /// hits and shows their damage numbers but never dies (<c>NPC.immortal</c>), deals no damage, doesn't move, fall or
    /// get knocked back, never despawns and draws no health bar. Not vanilla's dummy because that one is a tile with a
    /// tile entity, which the frozen arena doesn't update and which can't be moved by the position buttons.
    /// <see cref="StageDummySystem"/> spawns, places and removes them; this class only holds them still.
    /// A dummy in the world is what finally lets the workshop's "On hit NPC" event run (the menu previewer has no NPCs).
    /// Sprite: vanilla's Target Dummy item image (<see cref="Texture"/>), so it looks like the real dummy.
    /// </summary>
    public class StageDummy : ModNPC
    {
        /// <summary>Vanilla's placed Target Dummy is 2 x 3 tiles; the hitbox matches it.</summary>
        private const int HitboxWidth = 32;
        private const int HitboxHeight = 48;

        /// <summary>A vanilla texture path instead of a .png next to this file (UNVERIFIED that it is the dummy's look).</summary>
        public override string Texture => $"Terraria/Images/Item_{ItemID.TargetDummy}";
        /// <summary>Never reached in practice (immortal), but Terraria needs a positive maximum.</summary>
        private const int DummyLifeMax = 1000;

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
    }
}
