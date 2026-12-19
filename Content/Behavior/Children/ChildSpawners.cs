using System.Collections.Generic;
using System.Linq;

namespace ZensLiveWorkshop.Content.Behavior.Children
{
    /// <summary>
    /// The connected child spawners of a graph in ONE order, <see cref="BehaviorGraph.LinksInRunOrder"/> (drafts left out):
    /// an index into it is how another machine finds a child's spawner (the in-world interpreter sends it with the new
    /// child, Projectiles.ChildProjectile.SendExtraAI), and the export numbers its child classes in it
    /// ("MySwordWave1", "MySwordWave2"...). Every machine must run the same graph, as for the synced state slots.
    /// </summary>
    public static class ChildSpawners
    {
        /// <summary>No spawner (sent when the owner's spawner is no longer in its graph).</summary>
        public const int NoIndex = -1;

        public static IReadOnlyList<IChildSpawner> InRunOrder(BehaviorGraph graph) =>
            graph.LinksInRunOrder()
                .Select(link => link.To)
                .OfType<ActionNode>()
                .Select(node => node.Action)
                .OfType<IChildSpawner>()
                .Distinct()
                .ToList();

        /// <summary>The index of <paramref name="spawner"/> in <see cref="InRunOrder"/>, or <see cref="NoIndex"/>.</summary>
        public static int IndexOf(BehaviorGraph graph, IChildSpawner spawner)
        {
            IReadOnlyList<IChildSpawner> spawners = InRunOrder(graph);
            for (int i = 0; i < spawners.Count; i++)
            {
                if (spawners[i] == spawner)
                    return i;
            }
            return NoIndex;
        }

        /// <summary>The spawner at <paramref name="index"/>, or null when there is none.</summary>
        public static IChildSpawner At(BehaviorGraph graph, int index)
        {
            IReadOnlyList<IChildSpawner> spawners = InRunOrder(graph);
            return index >= 0 && index < spawners.Count ? spawners[index] : null;
        }
    }
}
