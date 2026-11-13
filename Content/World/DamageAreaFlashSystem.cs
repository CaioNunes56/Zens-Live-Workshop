using Terraria.ModLoader;
using ZensLiveWorkshop.Content.Utilities;

namespace ZensLiveWorkshop.Content.World
{
    /// <summary>
    /// Ages the world's splash flashes (<see cref="DamageAreaFlashes.InWorld"/>) once per game tick, like the menu previewer
    /// steps its own with the simulation, and drops them when the world unloads. They are drawn by the arena's
    /// <see cref="StageDummy"/> (always present there, and its PreDraw already draws in world space), so they show in the
    /// arena, not in a normal world (Plans/BlackHole.md). A visual only.
    /// </summary>
    public class DamageAreaFlashSystem : ModSystem
    {
        public override void PostUpdateEverything() => DamageAreaFlashes.InWorld.Step();

        public override void OnWorldUnload() => DamageAreaFlashes.InWorld.Clear();
    }
}
