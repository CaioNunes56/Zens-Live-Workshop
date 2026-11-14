using Microsoft.Xna.Framework;
using System;
using System.Collections.Generic;
using System.Linq;
using ZensLiveWorkshop.Content.ActionBlocks;
using ZensLiveWorkshop.Content.Behavior.Conditions;
using ZensLiveWorkshop.Content.Parameters;
using ZensLiveWorkshop.Content.State;

namespace ZensLiveWorkshop.Content.Behavior
{
    /// <summary>A node of the <see cref="BehaviorGraph"/>. Nodes only connect through <see cref="GraphLink"/>s.</summary>
    public abstract class GraphNode
    {
        /// <summary>Output pin of nodes with a single output ("then").</summary>
        public const int ThenPin = 0;

        /// <summary>
        /// The node's stable id in its graph (given by BehaviorGraph when the node is added, never reused; 0 = in no graph
        /// yet, e.g. a config draft). Saved with the project (Plans/ProjectSaveLoad.md) and, later, what edit operations name.
        /// </summary>
        public int Id { get; internal set; }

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

    /// <summary>A node that only steers the flow (no effect of its own): <see cref="DelayNode"/>, <see cref="BranchNode"/>, <see cref="RepeatNode"/>.</summary>
    public abstract class FlowNode : GraphNode, IConfigurable, IStateOwner
    {
        private ParameterSet _settings;

        public abstract string DisplayName { get; }

        /// <summary>The per-projectile state the node needs (none by default). See <see cref="IStateOwner"/>.</summary>
        public virtual IReadOnlyList<StateSlot> StateSlots => Array.Empty<StateSlot>();

        /// <summary>
        /// The condition the node checks right now (Branch), or null. It owns its settings and state slots: the code
        /// generator allocates its fields under the node's name, and the config menu shows its settings under the node's.
        /// </summary>
        public virtual BehaviorCondition ActiveCondition => null;

        /// <summary>
        /// True when what follows the node runs (also) later, from AI(): Delay, Repeat. Such a node may only follow events
        /// after which AI keeps running (GraphEventInfo.AllowsDelay), and impact blocks can't follow it (BehaviorGraph.CanConnect).
        /// </summary>
        public virtual bool RunsFollowingNodesLater => false;

        /// <summary>The node's settings, declared once as <c>static readonly</c> parameters (like an action block's), in menu order.</summary>
        protected abstract IReadOnlyList<Parameter> DeclaredParameters { get; }

        /// <summary>This node's values of <see cref="DeclaredParameters"/> (created with the defaults on first use).</summary>
        public ParameterSet Settings => _settings ??= new ParameterSet(DeclaredParameters);

        /// <summary>A copy (same type and settings, in no graph) for the config popup to edit; Confirm copies the values back with <see cref="CopyFrom"/>.</summary>
        public FlowNode CloneSettings()
        {
            FlowNode copy = (FlowNode)MemberwiseClone();
            copy._settings = Settings.Clone();
            copy.OnSettingsCloned();
            return copy;
        }

        /// <summary>Takes the settings of <paramref name="settings"/> (a copy from <see cref="CloneSettings"/>); ignored for another node type.</summary>
        public void CopyFrom(FlowNode settings)
        {
            if (settings.GetType() != GetType())
                return;

            Settings.CopyFrom(settings.Settings);
            CopyOwnedSettingsFrom(settings);
        }

        /// <summary>Called on the new copy in <see cref="CloneSettings"/>: replace shared settings objects (conditions) with copies.</summary>
        protected virtual void OnSettingsCloned()
        {
        }

        /// <summary>Called by <see cref="CopyFrom"/> with a node of the same type: copy the values of owned settings objects into this node's own.</summary>
        protected virtual void CopyOwnedSettingsFrom(FlowNode source)
        {
        }
    }

    /// <summary>Runs what follows it <see cref="DelaySeconds"/> later (per projectile; reaching it again restarts the wait).</summary>
    public sealed class DelayNode : FlowNode
    {
        private static readonly FloatParameter DelaySecondsParameter = new("DelaySeconds", "Delay (s)", defaultValue: 0.5f, min: 0.05f, max: 10f) { Automatable = false };

        private static readonly Parameter[] Declared = { DelaySecondsParameter };

        /// <summary>
        /// Per projectile: the tick what follows runs on (<see cref="TickRule.FireTick"/>: the tick the delay was reached
        /// + <see cref="DelayTicks"/>; <see cref="TickRule.NotScheduled"/> = not waiting), checked once per AI tick.
        /// Local: a delay can only follow events that run on every machine (GraphEventInfo.AllowsDelay: timeline, tile
        /// impact) and is checked in AI, which also runs everywhere. It is a tick of this machine's elapsedTicks (other
        /// machines count from when they received the projectile), so it must never be synced as is.
        /// </summary>
        public static readonly StateSlot<int> FireTickSlot = new("FireTick", TickRule.NotScheduled);

        private static readonly StateSlot[] Slots = { FireTickSlot };

        public override IReadOnlyList<StateSlot> StateSlots => Slots;

        public float DelaySeconds
        {
            get => Settings.Get(DelaySecondsParameter);
            set => Settings.Set(DelaySecondsParameter, value);
        }

        /// <summary>The wait in ticks (<see cref="TickRule.WaitTicks"/>, at least 1): reached on tick T, what follows runs on tick T + DelayTicks, in the previewer and the generated code.</summary>
        public int DelayTicks => TickRule.WaitTicks(DelaySeconds);

        public override bool RunsFollowingNodesLater => true;

        public override int OutputPinCount => 1;

        public override string DisplayName => "Delay";

        protected override IReadOnlyList<Parameter> DeclaredParameters => Declared;
    }

    /// <summary>
    /// Runs what follows it right away, then again every <see cref="IntervalSeconds"/>: <see cref="Times"/> runs in all,
    /// or until the projectile dies (<see cref="UntilDeath"/>). The graph stays free of cycles: the node restarts its own
    /// timer instead of looping back. Like a Delay, the later runs come from AI() (checked with the delays, in
    /// BehaviorGraph.LinksInRunOrder order), so it may only follow events AI keeps running after
    /// (GraphEventInfo.AllowsDelay) and impact blocks can't follow it; reaching it again restarts it (runs now, the count
    /// and the interval start over).
    /// </summary>
    public sealed class RepeatNode : FlowNode
    {
        private static readonly FloatParameter IntervalSecondsParameter = new("IntervalSeconds", "Every (s)", defaultValue: 0.5f, min: 0.05f, max: 10f) { Automatable = false };

        private static readonly BoolParameter UntilDeathParameter = new("UntilDeath", "Until the projectile dies", defaultValue: false);

        private static readonly IntParameter TimesParameter = new("Times", "Times in all", defaultValue: 3, min: 1, max: 100)
        {
            VisibleWhen = values => !values.Get(UntilDeathParameter),
            // Flow nodes aren't offered by the automation picker (only blocks and the stats are).
            Automatable = false,
        };

        private static readonly Parameter[] Declared = { IntervalSecondsParameter, UntilDeathParameter, TimesParameter };

        /// <summary>
        /// Per projectile: the tick of the next run (<see cref="TickRule.FireTick"/>; <see cref="TickRule.NotScheduled"/>
        /// = not running), checked once per AI tick. Local, like the Delay's fire tick: a repeat can only follow events
        /// that run on every machine (timeline, tile impact) and is checked in AI, which also runs everywhere; and it is a
        /// tick of this machine's elapsedTicks. The runs left are written inside a generated expression
        /// (<c>--repeat0RunsLeft &gt; 0</c>), so neither is simply switchable to Synced.
        /// </summary>
        public static readonly StateSlot<int> NextRunTickSlot = new("NextRunTick", TickRule.NotScheduled);

        /// <summary>Per projectile, with a count only: runs still to come. Local, for the same reason as <see cref="NextRunTickSlot"/>.</summary>
        public static readonly StateSlot<int> RunsLeftSlot = new("RunsLeft");

        private static readonly StateSlot[] UntilDeathSlots = { NextRunTickSlot };
        private static readonly StateSlot[] CountedSlots = { NextRunTickSlot, RunsLeftSlot };

        /// <summary>Until death: the next run's tick only. Counted: that and the runs left. A single run needs no state (it is a pass-through).</summary>
        public override IReadOnlyList<StateSlot> StateSlots =>
            UntilDeath ? UntilDeathSlots : Times > 1 ? CountedSlots : Array.Empty<StateSlot>();

        public float IntervalSeconds
        {
            get => Settings.Get(IntervalSecondsParameter);
            set => Settings.Set(IntervalSecondsParameter, value);
        }

        /// <summary>Keeps repeating until the projectile dies (no count).</summary>
        public bool UntilDeath
        {
            get => Settings.Get(UntilDeathParameter);
            set => Settings.Set(UntilDeathParameter, value);
        }

        /// <summary>How many runs in all, the first one included (ignored with <see cref="UntilDeath"/>).</summary>
        public int Times
        {
            get => Settings.Get(TimesParameter);
            set => Settings.Set(TimesParameter, value);
        }

        /// <summary>The interval in ticks (<see cref="TickRule.WaitTicks"/>, at least 1): reached on tick T, the later runs are on T + IntervalTicks, T + 2 * IntervalTicks...</summary>
        public int IntervalTicks => TickRule.WaitTicks(IntervalSeconds);

        /// <summary>Whether reaching the node starts a timer: false for a single counted run.</summary>
        public bool HasLaterRuns => UntilDeath || Times > 1;

        public override bool RunsFollowingNodesLater => true;

        public override int OutputPinCount => 1;

        public override string DisplayName => "Repeat";

        protected override IReadOnlyList<Parameter> DeclaredParameters => Declared;
    }

    /// <summary>
    /// Checks a condition when reached and continues on its "yes" (true) or "no" (false) output. The condition is a
    /// registered type (<see cref="BehaviorCondition"/>, chosen by its key in the "Condition" setting); the node keeps
    /// one instance per condition type with its own settings, so switching conditions keeps every condition's values.
    /// <para>Settings by key (save/load, AI): the node's own <c>Condition</c> (the condition's
    /// <see cref="BehaviorCondition.Key"/>, e.g. "FirstTimesCondition") in <see cref="FlowNode.Settings"/>, and each
    /// condition's values in <see cref="ConditionFor"/>(key).Settings (e.g. "Times").</para>
    /// </summary>
    public sealed class BranchNode : FlowNode
    {
        public const int TruePin = 0;
        public const int FalsePin = 1;

        private static readonly ChoiceParameter ConditionParameter =
            new("Condition", "Condition", nameof(FirstTimesCondition), BehaviorConditionLoader.Choices) { OptionWidth = 130f };

        private static readonly Parameter[] Declared = { ConditionParameter };

        /// <summary>One instance per condition type used so far, by key (created from the registered template on first use).</summary>
        private Dictionary<string, BehaviorCondition> _conditions = new(StringComparer.Ordinal);

        /// <summary>The selected condition's <see cref="BehaviorCondition.Key"/>.</summary>
        public string ConditionKey
        {
            get => Settings.Get(ConditionParameter);
            set => Settings.Set(ConditionParameter, value);
        }

        /// <summary>The selected condition: this node's own instance of it, with its own settings and state.</summary>
        public BehaviorCondition Condition => ConditionFor(ConditionKey);

        public override BehaviorCondition ActiveCondition => Condition;

        /// <summary>The state lives on the condition (its <see cref="BehaviorCondition.StateSlots"/>), not on the node.</summary>
        public override IReadOnlyList<StateSlot> StateSlots => Array.Empty<StateSlot>();

        public override int OutputPinCount => 2;

        public override string DisplayName => "Branch";

        protected override IReadOnlyList<Parameter> DeclaredParameters => Declared;

        /// <summary>This node's instance of the condition with <paramref name="key"/> (selected or not); throws for an unregistered key.</summary>
        public BehaviorCondition ConditionFor(string key)
        {
            if (_conditions.TryGetValue(key, out BehaviorCondition condition))
                return condition;

            if (!BehaviorConditionLoader.TryGet(key, out BehaviorCondition template))
                throw new InvalidOperationException($"No condition with the key \"{key}\" is registered.");

            condition = template.CreateInstance();
            _conditions[key] = condition;
            return condition;
        }

        /// <summary>Selects condition type <typeparamref name="T"/> and returns this node's instance of it (for code and tests).</summary>
        public T Select<T>() where T : BehaviorCondition
        {
            ConditionKey = BehaviorConditionLoader.Get<T>().Key;
            return (T)Condition;
        }

        /// <summary>
        /// Every condition instance this node has made so far (selected or not), by key in ordinal order: what a saved
        /// project keeps, so switching conditions after a load still finds each one's values (conditions.md).
        /// </summary>
        public IEnumerable<BehaviorCondition> ConditionInstances =>
            _conditions.OrderBy(pair => pair.Key, StringComparer.Ordinal).Select(pair => pair.Value);

        protected override void OnSettingsCloned()
        {
            Dictionary<string, BehaviorCondition> copies = new(StringComparer.Ordinal);
            foreach (KeyValuePair<string, BehaviorCondition> pair in _conditions)
            {
                copies[pair.Key] = pair.Value.CreateInstance();
            }
            _conditions = copies;
        }

        /// <summary>Copies each condition's values into this node's instance (kept, so projectiles in flight keep their state).</summary>
        protected override void CopyOwnedSettingsFrom(FlowNode source)
        {
            foreach (KeyValuePair<string, BehaviorCondition> pair in ((BranchNode)source)._conditions)
            {
                ConditionFor(pair.Key).Settings.CopyFrom(pair.Value.Settings);
            }
        }
    }
}
