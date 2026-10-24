using System.Globalization;
using ZensLiveWorkshop.Content.Behavior;

namespace ZensLiveWorkshop.Content.UI.GraphView
{
    /// <summary>User-facing texts for flow nodes, shared by the graph view and the flow-node settings popup.</summary>
    internal static class FlowNodeText
    {
        /// <summary>Short summary of a branch's condition, e.g. "first 3 times" (written by the condition itself).</summary>
        public static string Describe(BranchNode branch) => branch.Condition.Summary;

        /// <summary>One or two sentences explaining what the node does.</summary>
        public static string Explain(FlowNode node) => node switch
        {
            DelayNode delay => $"Delay: what is wired after it runs {Number(delay.DelaySeconds)}s later (reaching it again restarts the wait).",
            BranchNode branch => $"Branch: {branch.Condition.Explanation}",
            _ => string.Empty,
        };

        private static string Number(float value) => value.ToString("0.##", CultureInfo.InvariantCulture);
    }
}
