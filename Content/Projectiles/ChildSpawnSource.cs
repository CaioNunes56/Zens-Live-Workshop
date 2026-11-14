using Terraria;
using Terraria.DataStructures;
using ZensLiveWorkshop.Content.Behavior.Children;

namespace ZensLiveWorkshop.Content.Projectiles
{
    /// <summary>
    /// The spawn source of a <see cref="ChildProjectile"/>: an <see cref="EntitySource_Parent"/> (public, unsealed,
    /// EntitySource_Parent.cs.patch) with the spawning projectile, so tModLoader passes the parent's crit chance and armor
    /// penetration on to the child (Projectile.ApplyStatsFromSource) and other mods still see a parent source, plus the
    /// child's spawner. Only the spawning machine sees a source: NewProjectile calls OnSpawn with it BEFORE it sends the new
    /// projectile (SendData 27, tModLoader.dll IL), so ChildProjectile.SendExtraAI can already send the spawner's index.
    /// </summary>
    internal sealed class ChildSpawnSource : EntitySource_Parent
    {
        /// <summary>The source's context (IEntitySource.Context), for mods that look at it.</summary>
        public const string SourceContext = "ZensLiveWorkshop/ChildProjectile";

        public IChildSpawner Spawner { get; }

        public ChildSpawnSource(Projectile parent, IChildSpawner spawner) : base(parent, SourceContext)
        {
            Spawner = spawner;
        }
    }
}
