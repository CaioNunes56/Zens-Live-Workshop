using System.Collections.Generic;
using ZensLiveWorkshop.Content.Behavior.Conditions;
using ZensLiveWorkshop.Content.Behavior.Motion;
using ZensLiveWorkshop.Content.State;

namespace ZensLiveWorkshop.Content.Behavior
{
    /// <summary>
    /// Every per-projectile state owner of a graph, in the ONE order both sides use: the links in run order
    /// (BehaviorGraph.LinksInRunOrder), each link then the node it leads to (an action, or a flow node then its active
    /// condition), then the motion pipeline's shared owners (default forces, hold, enemy hold) when a connected block needs
    /// them. The generated fields are allocated in this order (BehaviorCodeGenerator, GeneratedStateFields), and that is
    /// also the multiplayer order: the generated SendExtraAI / ReceiveExtraAI and the in-world interpreter's
    /// (Projectiles.InterpreterProjectile) write and read the Synced slots in it. See the state-slots pattern.
    /// </summary>
    public static class BehaviorStateOwners
    {
        /// <summary>The owners with the name their generated fields are based on (an owner may appear twice: the first counts).</summary>
        public static IEnumerable<(IStateOwner Owner, string BaseName)> InRunOrder(BehaviorGraph graph)
        {
            foreach (GraphLink link in graph.LinksInRunOrder())
            {
                yield return (link, (link.From is EventNode eventNode ? eventNode.EventType.ToString() : string.Empty) + "Link");
                switch (link.To)
                {
                    case ActionNode actionNode:
                        yield return (actionNode.Action, actionNode.Action.BlockName);
                        break;
                    case FlowNode flowNode:
                        yield return (flowNode, flowNode.DisplayName);
                        // A condition's fields are named after its node (branch0Count).
                        if (flowNode.ActiveCondition is BehaviorCondition condition)
                            yield return (condition, flowNode.DisplayName);
                        break;
                }
            }

            // The motion pipeline's own state, after the graph's (so the graph's field order never changes), only when a
            // connected block needs it: a Gravity Block, a Stick Block, a Stick to enemy Block.
            if (MotionPipeline.ChangesDefaultForces(graph))
                yield return (MotionPipeline.DefaultForces, "DefaultForces");
            if (MotionPipeline.UsesHold(graph))
                yield return (MotionPipeline.Hold, "MotionHold");
            if (MotionPipeline.UsesEnemyHold(graph))
                yield return (MotionPipeline.EnemyHold, "MotionEnemyHold");
        }

        /// <summary>
        /// The Synced (owner, slot) pairs in sync order: <see cref="InRunOrder"/>, each owner once, its slots in declaration
        /// order (exactly the generated SendExtraAI's order).
        /// </summary>
        public static List<(IStateOwner Owner, StateSlot Slot)> SyncedSlots(BehaviorGraph graph)
        {
            List<(IStateOwner, StateSlot)> synced = new List<(IStateOwner, StateSlot)>();
            HashSet<IStateOwner> seen = new HashSet<IStateOwner>();
            foreach ((IStateOwner owner, string _) in InRunOrder(graph))
            {
                if (owner == null || !seen.Add(owner))
                    continue;
                foreach (StateSlot slot in owner.StateSlots)
                {
                    if (slot.IsSynced)
                        synced.Add((owner, slot));
                }
            }
            return synced;
        }
    }
}
