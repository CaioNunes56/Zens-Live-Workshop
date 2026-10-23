using System.Globalization;
using ZensLiveWorkshop.Content.Behavior;

namespace ZensLiveWorkshop.Content.UI.GraphView
{
    /// <summary>User-facing texts for flow nodes, shared by the graph view and the flow-node settings popup.</summary>
    internal static class FlowNodeText
    {
        /// <summary>Labels of the branch conditions, in <see cref="BranchCondition"/> order.</summary>
        public static readonly string[] ConditionLabels = { "First N times", "After N seconds", "Speed at least N" };

        /// <summary>Short summary of a branch's condition, e.g. "first 3 times".</summary>
        public static string Describe(BranchNode branch) => branch.Condition switch
        {
            BranchCondition.FirstTimes => $"first {Whole(branch.Threshold)} time(s)?",
            BranchCondition.ElapsedAtLeast => $"after {Number(branch.Threshold)}s?",
            BranchCondition.SpeedAtLeast => $"speed >= {Number(branch.Threshold)}?",
            _ => string.Empty,
        };

        /// <summary>One or two sentences explaining what the node does.</summary>
        public static string Explain(FlowNode node) => node switch
        {
            DelayNode delay => $"Delay: what is wired after it runs {Number(delay.DelaySeconds)}s later (reaching it again restarts the wait).",
            BranchNode branch => branch.Condition switch
            {
                BranchCondition.FirstTimes => $"Branch: \"yes\" the first {Whole(branch.Threshold)} time(s) it is reached by a projectile, \"no\" after that.",
                BranchCondition.ElapsedAtLeast => $"Branch: \"yes\" once the projectile has lived {Number(branch.Threshold)}s, \"no\" before.",
                BranchCondition.SpeedAtLeast => $"Branch: \"yes\" while the projectile moves at least {Number(branch.Threshold)} px/tick, \"no\" when slower.",
                _ => string.Empty,
            },
            _ => string.Empty,
        };

        private static string Whole(float value) => ((int)System.MathF.Round(value)).ToString(CultureInfo.InvariantCulture);

        private static string Number(float value) => value.ToString("0.##", CultureInfo.InvariantCulture);
    }
}
