using Terraria.ModLoader;

namespace ZensLiveWorkshop.Content.Saving
{
    /// <summary>
    /// Writes the open project when the player saves and quits a world (ModSystem.PreSaveAndQuit, in tModLoader's
    /// ModSystem.cs), whatever else happens around it: the save only touches the project's own files, so its timing
    /// against SubworldLibrary's world switch doesn't matter. Plans/ProjectSaveLoad.md, decision 1.
    /// </summary>
    public sealed class ProjectSaveSystem : ModSystem
    {
        public override void PreSaveAndQuit()
        {
            ProjectSession.SaveIfChanged();
        }
    }
}
