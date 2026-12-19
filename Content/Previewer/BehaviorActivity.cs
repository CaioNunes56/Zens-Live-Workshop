using System.Collections.Generic;
using System.Diagnostics;
using ZensLiveWorkshop.Content.Behavior;

namespace ZensLiveWorkshop.Content.Previewer
{
    /// <summary>
    /// When each behaviour-graph node last ran in the previewer, so the graph view can light up the events and actions
    /// as the previewer projectiles fire them. Previewer only: nothing here reaches the generated code.
    /// Uses a Stopwatch (wall-clock time), so it works the same in the main menu and in a world.
    /// </summary>
    public static class BehaviorActivity
    {
        /// <summary>How long a node stays lit after it ran, fading out, in seconds.</summary>
        public const double HighlightSeconds = 0.6;

        private static readonly Stopwatch Clock = Stopwatch.StartNew();
        private static readonly Dictionary<GraphNode, double> LastRun = new();

        /// <summary>
        /// What the previewer gives each projectile's BehaviorRunner: every node the runner runs is reported here
        /// (<see cref="Report"/>), so the graph view lights it.
        /// </summary>
        public static readonly IBehaviorRunListener Listener = new ReportingListener();

        /// <summary>Records that <paramref name="node"/> ran now (null is ignored).</summary>
        public static void Report(GraphNode node)
        {
            if (node != null)
            {
                LastRun[node] = Clock.Elapsed.TotalSeconds;
            }
        }

        /// <summary>1 right after the node ran, fading linearly to 0 after <see cref="HighlightSeconds"/>.</summary>
        public static float Intensity(GraphNode node)
        {
            if (node == null || !LastRun.TryGetValue(node, out double lastRun))
                return 0f;

            double age = Clock.Elapsed.TotalSeconds - lastRun;
            return age >= HighlightSeconds ? 0f : (float)(1.0 - (age / HighlightSeconds));
        }

        private sealed class ReportingListener : IBehaviorRunListener
        {
            public void NodeRan(GraphNode node) => Report(node);
        }
    }
}
