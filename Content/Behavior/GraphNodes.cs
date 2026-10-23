using Microsoft.Xna.Framework;
using ZensLiveWorkshop.Content.ActionBlocks;

namespace ZensLiveWorkshop.Content.Behavior
{
    /// <summary>A node of the <see cref="BehaviorGraph"/>. Nodes only connect through <see cref="GraphLink"/>s.</summary>
    public abstract class GraphNode
    {
        /// <summary>Output pin of nodes with a single output ("then").</summary>
        public const int ThenPin = 0;

        /// <summary>Where the user dragged the node in the graph view (canvas pixels); null = placed automatically.</summary>
        public Vector2? CanvasPosition { get; set; }

        /// <summary>How many output pins the node has (0 = none). Links leave from one of them.</summary>
        public abstract int OutputPinCount { get; }

        /// <summary>Whether links can come into the node (event nodes are roots, so they can't).</summary>
        public virtual bool HasInputPin => true;
    }

    /// <summary>A root of the graph: the event that starts everything linked from it. One per event type.</summary>
    public sealed class EventNode : GraphNode
    {
        public GraphEventType EventType { get; }

        public override int OutputPinCount => 1;

        public override bool HasInputPin => false;

        public EventNode(GraphEventType eventType)
        {
            EventType = eventType;
        }
    }

    /// <summary>
    /// The "what": one action (an existing action block, with its own options, previewer behaviour and generated
    /// code). It only runs when an event reaches it through links. Instant and impact actions have a "then" output
    /// (what runs right after them); timed actions have none (they last a while, so "after" is ambiguous).
    /// </summary>
    public sealed class ActionNode : GraphNode
    {
        /// <summary>The block. Replaced (not edited in place) when the user confirms the config menu.</summary>
        public ActionBlock Action { get; set; }

        public override int OutputPinCount => Action is TimedActionBlock ? 0 : 1;

        public ActionNode(ActionBlock action)
        {
            Action = action;
        }
    }

    /// <summary>A node that only steers the flow (no effect of its own): <see cref="DelayNode"/>, <see cref="BranchNode"/>.</summary>
    public abstract class FlowNode : GraphNode
    {
        public abstract string DisplayName { get; }

        /// <summary>A copy for the config popup to edit; Confirm copies the values back with <see cref="CopyFrom"/>.</summary>
        public abstract FlowNode CloneSettings();

        public abstract void CopyFrom(FlowNode settings);
    }

    /// <summary>Runs what follows it <see cref="DelaySeconds"/> later (per projectile; reaching it again restarts the wait).</summary>
    public sealed class DelayNode : FlowNode
    {
        public const float DefaultDelaySeconds = 0.5f;
        public const float MinDelaySeconds = 0.05f;
        public const float MaxDelaySeconds = 10f;

        public float DelaySeconds { get; set; } = DefaultDelaySeconds;

        /// <summary>The wait in ticks (at least 1): the previewer counts these down, the generated code writes the same number.</summary>
        public int DelayTicks => System.Math.Max(1, (int)System.MathF.Round(DelaySeconds * CodeGeneration.WeaponCompiler.TicksPerSecond));

        public override int OutputPinCount => 1;

        public override string DisplayName => "Delay";

        public override FlowNode CloneSettings() => new DelayNode { DelaySeconds = DelaySeconds };

        public override void CopyFrom(FlowNode settings)
        {
            if (settings is DelayNode delay)
                DelaySeconds = delay.DelaySeconds;
        }
    }

    /// <summary>What a <see cref="BranchNode"/> checks.</summary>
    public enum BranchCondition
    {
        /// <summary>True the first N times the branch is reached (per projectile).</summary>
        FirstTimes,

        /// <summary>True once the projectile has lived at least N seconds.</summary>
        ElapsedAtLeast,

        /// <summary>True while the projectile's speed is at least N pixels per tick.</summary>
        SpeedAtLeast,
    }

    /// <summary>Checks a condition when reached and continues on its "true" or "false" output.</summary>
    public sealed class BranchNode : FlowNode
    {
        public const int TruePin = 0;
        public const int FalsePin = 1;

        public BranchCondition Condition { get; set; } = BranchCondition.FirstTimes;

        /// <summary>The condition's number: times, seconds or pixels per tick (see <see cref="BranchCondition"/>).</summary>
        public float Threshold { get; set; } = 1f;

        public override int OutputPinCount => 2;

        public override string DisplayName => "Branch";

        public override FlowNode CloneSettings() => new BranchNode { Condition = Condition, Threshold = Threshold };

        public override void CopyFrom(FlowNode settings)
        {
            if (settings is BranchNode branch)
            {
                Condition = branch.Condition;
                Threshold = branch.Threshold;
            }
        }
    }
}
