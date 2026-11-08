using Microsoft.Xna.Framework;
using SubworldLibrary;
using System.Collections.Generic;
using Terraria;
using Terraria.Utilities;
using Terraria.WorldBuilding;

namespace ZensLiveWorkshop.Content.World
{
    /// <summary>
    /// The workshop arena: a small SubworldLibrary subworld to test the workshop weapon in (flat floor, walls, slopes,
    /// half blocks, platforms, a ceiling, a water pool, a stage to spawn on; <see cref="ArenaLayout"/>). Entered from
    /// any world with <c>/zlw arena</c>, left with <c>/zlw leave</c> (SubworldSystem.Enter&lt;WorkshopArena&gt;() / Exit()).
    /// Autoloaded like any ModType; its id for SubworldSystem.Enter(string) is its FullName "ZensLiveWorkshop/WorkshopArena".
    /// <para>
    /// Flag semantics, read in SubworldLibrary 2.2.3.3's IL (pattern <c>subworld-arena.md</c>):
    /// <list type="bullet">
    /// <item><b>ShouldSave = false</b>: a fresh arena on every entry. SubworldSystem.LoadWorld skips loading a file and
    /// LoadSubworld runs <see cref="Tasks"/> and doesn't save; the IL edit on WorldFile.SaveWorld returns early while
    /// a non-saving subworld is loaded, and Player.SavePlayer skips the map. Nothing of the arena is ever written to disk,
    /// and a layout change shows up on the next entry.</item>
    /// <item><b>NoPlayerSaving = false</b>: the player is saved as usual. With true, SavePlayer skips writing the player
    /// file while in the arena and leaving reloads the player from disk, which would throw away anything done here
    /// (e.g. a workshop weapon taken with <c>/zlw item</c> inside the arena). The inventory is saved on the way in and
    /// on the way out either way (ExitWorldCallBack calls SavePlayer before switching worlds).</item>
    /// <item><b>NormalUpdates = false</b> (default, kept): in the arena, Main.UpdateTime is skipped (time stands
    /// still) and WorldGen.UpdateWorld_Inner is replaced by Subworld.Update: no tile updates, liquid flow, wiring or
    /// tile-entity updates. Players, NPCs and projectiles update as in any world. So the water pool never moves and
    /// nothing grows; tile entities (e.g. Target Dummies) would not run (TODOS.md follow-up).</item>
    /// <item><b>ReturnDestination</b> (default -1, kept): SubworldSystem.Exit() goes back to the main world the player
    /// came from (the world file SubworldSystem remembered when entering).</item>
    /// </list>
    /// </para>
    /// <para>
    /// Multiplayer (not built; decision 5): a client's Enter() sends a packet and the main server moves only that
    /// player to the arena's subserver, a separate server process (SubworldSystem.StartSubserver), so each player
    /// enters on their own. That process has its own statics: the workshop project (WorkshopProject.Current) must be
    /// synced to it too, or the weapon fires the default projectile there.
    /// </para>
    /// </summary>
    public class WorkshopArena : Subworld
    {
        private readonly List<GenPass> _tasks = [new ArenaGenPass()];

        public override int Width => ArenaLayout.WorldWidth;

        public override int Height => ArenaLayout.WorldHeight;

        /// <summary>Our own passes only: SubworldLibrary runs exactly these, so normal worlds are never affected.</summary>
        public override List<GenPass> Tasks => _tasks;

        public override bool ShouldSave => false;

        public override bool NoPlayerSaving => false;

        /// <summary>
        /// Fully lit: SubworldLibrary's IL edit on TileLightScanner.GetTileLight calls this for every tile (light colour
        /// already zeroed) and, on true, uses <paramref name="color"/> as that tile's light instead of vanilla's.
        /// </summary>
        public override bool GetLight(Tile tile, int x, int y, ref FastRandom rand, ref Vector3 color)
        {
            color = ArenaLayout.FullLight;
            return true;
        }
    }
}
