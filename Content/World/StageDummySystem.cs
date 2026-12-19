using Microsoft.Xna.Framework;
using SubworldLibrary;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;
using ZensLiveWorkshop.Content.Workshop.Definitions;

namespace ZensLiveWorkshop.Content.World
{
    /// <summary>
    /// Keeps the arena's dummies (<see cref="StageDummy"/>) where stage mode wants them (decision 3): every tick, after
    /// NPCs update, it makes the dummies in the world match <see cref="ArenaLayout.DummySpotsWorldX"/> for
    /// WorkshopProject.Current.Stage.PlayerPosition: missing ones are spawned, extra ones removed, the rest moved onto
    /// their spot standing on the floor. So they appear on entry (the arena is generated fresh each time, with no NPCs)
    /// and follow the position buttons right away, with no separate "on entry" or "on click" code.
    /// Runs where NPCs are authoritative: singleplayer and the server, never on a multiplayer client.
    /// Multiplayer: the arena's subserver reads its own workshop state, so a client's position buttons don't reach it
    /// until the project is synced (WorkshopProject, decision 5); spawning and removal are sent to the clients.
    /// </summary>
    public class StageDummySystem : ModSystem
    {
        private static bool ArenaRunning => !Main.gameMenu && SubworldSystem.IsActive<WorkshopArena>();

        public override void PostUpdateNPCs()
        {
            if (Main.netMode == NetmodeID.MultiplayerClient || !ArenaRunning)
                return;

            float[] spots = ArenaLayout.DummySpotsWorldX(WorkshopProject.Current.Stage.PlayerPosition);
            int dummyType = ModContent.NPCType<StageDummy>();
            int placed = 0;
            bool pushable = WorkshopProject.Current.Stage.DummiesPushable;

            for (int i = 0; i < Main.maxNPCs; i++)
            {
                NPC npc = Main.npc[i];
                if (!npc.active || npc.type != dummyType)
                    continue;

                if (placed < spots.Length)
                {
                    // Pushable dummies are left where a push threw them until they stood still for a while.
                    if (!pushable || (npc.ModNPC is StageDummy dummy && dummy.TicksStill >= ArenaLayout.DummyReturnTicks))
                        Place(npc, spots[placed]);
                    placed++;
                }
                else
                {
                    Remove(i);
                }
            }

            for (; placed < spots.Length; placed++)
            {
                // NewNPC takes the bottom-centre; it returns Main.maxNPCs when every slot is taken.
                int index = NPC.NewNPC(new EntitySource_WorldEvent(), (int)spots[placed], (int)ArenaLayout.FloorWorldYAt(spots[placed]), dummyType);
                if (index < Main.maxNPCs)
                    Place(Main.npc[index], spots[placed]);
            }
        }

        /// <summary>Stands the dummy's bottom-centre on the floor at <paramref name="spotX"/>; syncs only when it moved.</summary>
        private static void Place(NPC npc, float spotX)
        {
            Vector2 bottom = new Vector2(spotX, ArenaLayout.FloorWorldYAt(spotX));
            if (npc.Bottom == bottom)
                return;

            npc.Bottom = bottom;
            npc.velocity = Vector2.Zero;
            npc.netUpdate = true;
        }

        private static void Remove(int index)
        {
            Main.npc[index].active = false;
            if (Main.netMode == NetmodeID.Server)
                NetMessage.SendData(MessageID.SyncNPC, number: index);
        }
    }
}
