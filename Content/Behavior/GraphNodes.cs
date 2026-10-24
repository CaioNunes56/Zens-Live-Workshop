using Microsoft.Xna.Framework;
using System;
using System.Collections.Generic;
using ZensLiveWorkshop.Content.ActionBlocks;
using ZensLiveWorkshop.Content.Parameters;
using ZensLiveWorkshop.Content.State;
using ZensLiveWorkshop.Content.Workshop;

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
    public abstract class FlowNode : GraphNode, IConfigurable, IStateOwner
    {
        private ParameterSet _settings;

        public abstract string DisplayName { get; }

        /// <summary>The per-projectile state the node needs (none by default). See <see cref="IStateOwner"/>.</summary>
        public virtual IReadOnlyList<StateSlot> StateSlots => Array.Empty<StateSlot>();

        /// <summary>The node's settings, declared once as <c>static readonly</c> parameters (like an action block's), in menu order.</summary>
        protected abstract IReadOnlyList<Parameter> DeclaredParameters { get; }

        /// <summary>This node's values of <see cref="DeclaredParameters"/> (created with the defaults on first use).</summary>
        public ParameterSet Settings => _settings ??= new ParameterSet(DeclaredParameters);

        /// <summary>A copy (same type and settings, in no graph) for the config popup to edit; Confirm copies the values back with <see cref="CopyFrom"/>.</summary>
        public FlowNode CloneSettings()
        {
            FlowNode copy = (FlowNode)MemberwiseClone();
            copy._settings = Settings.Clone();
            return copy;
        }

        /// <summary>Takes the settings of <paramref name="settings"/> (a copy from <see cref="CloneSettings"/>); ignored for another node type.</summary>
        public void CopyFrom(FlowNode settings)
        {
            if (settings.GetType() == GetType())
                Settings.CopyFrom(settings.Settings);
        }
    }

    /// <summary>Runs what follows it <see cref="DelaySeconds"/> later (per projectile; reaching it again restarts the wait).</summary>
    public sealed class DelayNode : FlowNode
    {
        private static readonly FloatParameter DelaySecondsParameter = new("DelaySeconds", "Delay (s)", defaultValue: 0.5f, min: 0.05f, max: 10f);

        private static readonly Parameter[] Declared = { DelaySecondsParameter };

        /// <summary>
        /// Per projectile: ticks left before what follows runs (0 = not waiting). Local: a delay can only follow events
        /// that run on every machine (GraphEventInfo.AllowsDelay: timeline, tile impact), and it is counted down in AI,
        /// which also runs everywhere. Written inside generated expressions, so not simply switchable to Synced.
        /// </summary>
        public static readonly StateSlot<int> TimerSlot = new("Timer");

        private static readonly StateSlot[] Slots = { TimerSlot };

        public override IReadOnlyList<StateSlot> StateSlots => Slots;

        public float DelaySeconds
        {
            get => Settings.Get(DelaySecondsParameter);
            set => Settings.Set(DelaySecondsParameter, value);
        }

        /// <summary>The wait in ticks (at least 1): the previewer counts these down, the generated code writes the same number.</summary>
        public int DelayTicks => System.Math.Max(1, (int)System.MathF.Round(DelaySeconds * CodeGeneration.WeaponCompiler.TicksPerSecond));

        public override int OutputPinCount => 1;

        public override string DisplayName => "Delay";

        protected override IReadOnlyList<Parameter> DeclaredParameters => Declared;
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

    /// <summary>
    /// Checks a condition when reached and continues on its "true" or "false" output. Each condition has its own
    /// number (parameter), so switching conditions keeps every number; <see cref="Threshold"/> is the active one.
    /// </summary>
    public sealed class BranchNode : FlowNode
    {
        public const int TruePin = 0;
        public const int FalsePin = 1;

        // Condition comes first: the visibility rules below refer to it (static fields are initialized in order).
        private static readonly OptionParameter<BranchCondition> ConditionParameter =
            new("Condition", "Condition", BranchCondition.FirstTimes, "First N times", "After N seconds", "Speed at least N") { OptionWidth = 130f };

        private static readonly IntParameter TimesParameter = new("Times", "Times", defaultValue: 1, min: 1, max: 20)
        {
            VisibleWhen = ConditionParameter.IsAnyOf(BranchCondition.FirstTimes),
        };

        /// <summary>Up to the projectile's lifetime (at least 1 s).</summary>
        private static readonly FloatParameter SecondsParameter = new("Seconds", "Seconds", defaultValue: 1f, min: 0f, max: 1f)
        {
            DynamicMax = () => WorkshopValues.Lifetime,
            VisibleWhen = ConditionParameter.IsAnyOf(BranchCondition.ElapsedAtLeast),
        };

        private static readonly FloatParameter SpeedParameter = new("Speed", "Speed (px/tick)", defaultValue: 1f, min: 0f, max: 30f)
        {
            VisibleWhen = ConditionParameter.IsAnyOf(BranchCondition.SpeedAtLeast),
        };

        private static readonly Parameter[] Declared = { ConditionParameter, TimesParameter, SecondsParameter, SpeedParameter };

        /// <summary>
        /// Per projectile, "first N times" only: how many times the branch was reached. Local: a node is reached from one
        /// event only, so the counter is written and read in the same hook (on every machine, or on the owner alone for
        /// OnHitNPC). Written inside the generated condition, so not simply switchable to Synced.
        /// </summary>
        public static readonly StateSlot<int> TimesReachedSlot = new("Count");

        private static readonly StateSlot[] FirstTimesSlots = { TimesReachedSlot };

        /// <summary>The counter in "first N times" mode; nothing for the other conditions (they read the projectile).</summary>
        public override IReadOnlyList<StateSlot> StateSlots =>
            Condition == BranchCondition.FirstTimes ? FirstTimesSlots : Array.Empty<StateSlot>();

        public BranchCondition Condition
        {
            get => Settings.Get(ConditionParameter);
            set => Settings.Set(ConditionParameter, value);
        }

        /// <summary>The active condition's number: times, seconds or pixels per tick (see <see cref="BranchCondition"/>).</summary>
        public float Threshold
        {
            get => Condition switch
            {
                BranchCondition.FirstTimes => Settings.Get(TimesParameter),
                BranchCondition.ElapsedAtLeast => Settings.Get(SecondsParameter),
                _ => Settings.Get(SpeedParameter),
            };
            set
            {
                switch (Condition)
                {
                    case BranchCondition.FirstTimes:
                        Settings.Set(TimesParameter, (int)MathF.Round(value));
                        break;
                    case BranchCondition.ElapsedAtLeast:
                        Settings.Set(SecondsParameter, value);
                        break;
                    default:
                        Settings.Set(SpeedParameter, value);
                        break;
                }
            }
        }

        /// <summary>
        /// "After N seconds" in ticks, rounded: true once the projectile's elapsed ticks reach it (the previewer's
        /// ElapsedTicks, the generated <c>LifeTime - Projectile.timeLeft</c>). Only meaningful for that condition.
        /// </summary>
        public int ElapsedThresholdTicks => (int)MathF.Round(Threshold * CodeGeneration.WeaponCompiler.TicksPerSecond);

        public override int OutputPinCount => 2;

        public override string DisplayName => "Branch";

        protected override IReadOnlyList<Parameter> DeclaredParameters => Declared;
    }
}
