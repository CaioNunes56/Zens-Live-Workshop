using SubworldLibrary;
using Terraria;
using Terraria.ModLoader;

namespace ZensLiveWorkshop.Content.World
{
    /// <summary>
    /// No enemies spawn in the workshop arena: NPC.SpawnNPC (tModLoader NPC.cs.patch) calls NPCLoader.EditSpawnRate per
    /// player, then spawns only while <c>player.nearbyActiveNPCs &lt; maxSpawns</c>, so a max of 0 stops every natural spawn
    /// near that player. Other worlds are untouched. In multiplayer spawning runs on the arena's subserver, where
    /// IsActive should be true as well (not verified: multiplayer isn't built yet).
    /// </summary>
    public class ArenaSpawnBlocker : GlobalNPC
    {
        public override void EditSpawnRate(Player player, ref int spawnRate, ref int maxSpawns)
        {
            if (SubworldSystem.IsActive<WorkshopArena>())
                maxSpawns = ArenaLayout.MaxNaturalSpawns;
        }
    }
}
