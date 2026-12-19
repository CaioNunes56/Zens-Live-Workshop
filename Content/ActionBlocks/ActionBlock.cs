using Microsoft.Xna.Framework;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using Terraria;
using Terraria.ModLoader;
using ZensLiveWorkshop.Content.Behavior;
using ZensLiveWorkshop.Content.Behavior.Motion;
using ZensLiveWorkshop.Content.CodeGeneration;
using ZensLiveWorkshop.Content.Parameters;
using ZensLiveWorkshop.Content.State;
using ZensLiveWorkshop.Content.UI.Components;
using ZensLiveWorkshop.Content.UI.Components.Layout;

namespace ZensLiveWorkshop.Content.ActionBlocks
{
    public enum BlockUseType
    {
        Instant,
        Timed,
        /// <summary>Not time-based: runs every time the projectile hits a tile (ModProjectile.OnTileCollide).</summary>
        Impact
    }

    

    /// <summary>
    /// Base class for the action blocks. If a dev wants to add a new action block he needs to create a class that inherits for this and override the ExecuteBehavior method to define the effects of the block
    /// </summary>
    public abstract class ActionBlock : ModTexturedType, IConfigurable, IStateOwner
    {


        /// <summary>Default <see cref="DisplayColor"/>: the colour lane markers had before blocks had a colour.</summary>
        public static readonly Color DefaultDisplayColor = Color.Red;

        private ParameterSet _settings;

        /// <summary>
        /// The config menu's popup host while <see cref="BuildConfigSection(StackPanel, IPopupHost)"/> runs, so the standard
        /// controls (<see cref="BuildParameterControls"/>) can open dropdown lists even from a block that only overrides
        /// <see cref="BuildConfigSection(StackPanel)"/> (SoundBlock). Null outside that call.
        /// </summary>
        private IPopupHost _configPopupHost;

        public abstract BlockUseType UseType { get; }

        /// <summary>
        /// The events this action can run on (BehaviorGraph). Set by the block category: an action can never be linked
        /// to an event it doesn't support (e.g. Bounce needs the pre-collision velocity, so impact only).
        /// </summary>
        public abstract IReadOnlyList<GraphEventType> SupportedEvents { get; }

        /// <summary>The event a newly picked block is linked to: its first supported event.</summary>
        public GraphEventType DefaultEvent => SupportedEvents[0];

        public bool Supports(GraphEventType eventType) => SupportedEvents.Contains(eventType);

        /// <summary>
        /// Colour used to draw this block's markers in the timeline, so blocks in the same lane can be told apart.
        /// Preview only: never written into generated code.
        /// </summary>
        public Color DisplayColor { get; set; } = DefaultDisplayColor;

        /// <summary>Index in ActionBlockLoader: depends on load order, so never saved (save/load uses <see cref="Key"/>).</summary>
        public int Type { get; private set; }

        /// <summary>
        /// The block's stable key: its class name (<c>ModType.Name</c>), how a saved project names it
        /// (ActionBlockLoader.TryCreate). Never rename a block class that shipped without a migration step
        /// (Saving.ProjectMigrations). When other mods add blocks, save FullName instead.
        /// </summary>
        public string Key => Name;

        public abstract string InfoTag { get; }

        public abstract string BlockName { get; }

        /// <summary>
        /// What the block does, for the block picker: it is listed under this group's header (<see cref="BlockGroup"/>,
        /// UI/BlockPicker/BlockGroupPicker). Abstract on purpose, so a new block can't land in a silent "other" bucket.
        /// View data only: neither the previewer nor the generated code reads it.
        /// </summary>
        public abstract BlockGroup Group { get; }

        public float StartTime { get; set; }

        // --- Timeline ticks. One place for the tick rules the generated AI() writes and the previewer applies to its
        // ElapsedTicks (the generated elapsedTicks), so both run a timeline action on exactly the same ticks. ---

        /// <summary>First tick the action runs on: <c>(int)(StartTime * 60)</c>, as in the generated time guards.</summary>
        public int StartTick => TickRule.TimelineTick(StartTime);

        /// <summary>Whether a timeline action runs on tick <paramref name="elapsedTicks"/> (the generated time guard). False for blocks that can't sit on the timeline.</summary>
        public virtual bool RunsOnTimelineTick(int elapsedTicks) => false;

        /// <summary>
        /// Whether the block may repeat on the timeline (Plans/TimelineRepeat.md): true for every block; a block overrides it
        /// only where repeating makes no sense. The config menu then hides "Repeats" and its repeat is ignored.
        /// </summary>
        public virtual bool CanRepeatOnTimeline => true;

        /// <summary>
        /// The repeat of the link that puts this block on the timeline (GraphLink.Repeat from the Spawn event), mirrored here
        /// by BehaviorGraph so the block's tick rules follow it; null off the timeline. Placement, not an option: never in
        /// <see cref="Settings"/>.
        /// </summary>
        internal TimelineRepeat TimelineRepeat { get; set; }

        /// <summary>The repeat that applies: <see cref="TimelineRepeat"/> when the block may repeat, else none.</summary>
        protected TimelineRepeat ActiveTimelineRepeat => CanRepeatOnTimeline ? TimelineRepeat : null;

        /// <summary>When the block runs on the timeline: its start, window and repeat (TimelineRepeat.Schedule, stateless).</summary>
        public virtual TimelineRepeat.Schedule TimelineSchedule => TimelineRepeat.ScheduleFor(ActiveTimelineRepeat, StartTick, 0);

        // --- Motion pipeline (Behavior.Motion.MotionPipeline): where the block's effect on the velocity goes. ---

        /// <summary>
        /// The block's stage in the per-tick motion pipeline (default forces, steering, overrides, rotation; see
        /// <see cref="Behavior.Motion.MotionStage"/> and the motion-pipeline pattern). <see cref="MotionStage.None"/> by
        /// default: the block doesn't change the velocity. A timed Steering / Override block runs in that stage every
        /// tick of its window; instant blocks run where the graph reaches them.
        /// </summary>
        public virtual MotionStage MotionStage => MotionStage.None;

        /// <summary>
        /// Whether the default forces (gravity, drag) stop while the block runs: on every tick a timed block runs, and on
        /// the tick an instant block runs in AI() (which then also skips the steering: <see cref="MotionPipeline.ClaimsVelocity"/>).
        /// By default the Override blocks. A steering block that flies the projectile on its own (Recall) overrides it to true.
        /// </summary>
        public virtual bool ReplacesDefaultForces => MotionStage == MotionStage.Override;

        /// <summary>
        /// An override that must have the last word on the velocity (FreezeBlock: holds the projectile still): in the
        /// override stage it runs after the other overrides that run on the same tick, whatever their timeline order
        /// (<see cref="MotionPipeline.StageActions"/>, the one order the runner and the generated AI() share). Without it a
        /// later Orbit / Follow Cursor would move a frozen projectile again.
        /// </summary>
        public virtual bool HasFinalWord => false;

        /// <summary>
        /// Whether the block can start the motion pipeline's hold (<see cref="MotionPipeline.Hold"/>: StickBlock). The
        /// generator only writes the hold's fields and checks when a connected block says so (MotionPipeline.UsesHold),
        /// so other projectiles generate the same code as before.
        /// </summary>
        public virtual bool StartsMotionHold => false;

        /// <summary>
        /// Whether the block can stick the projectile in an enemy (<see cref="MotionPipeline.EnemyHold"/>:
        /// StickToEnemyBlock); the generator only writes the enemy hold when a connected block says so.
        /// </summary>
        public virtual bool StartsEnemyHold => false;

        public bool IsConsumed { get; set; }

        public virtual string TexturePath => Texture;

        /// <summary>
        /// The block's own settings, declared once as <c>static readonly</c> parameters, in menu order (none by default).
        /// The config menu builds its controls from them, <see cref="Clone"/> copies their values, and generic code
        /// reads and writes them by key through <see cref="Settings"/>. See the parameters pattern (DRAFT).
        /// </summary>
        protected virtual IReadOnlyList<Parameter> DeclaredParameters => System.Array.Empty<Parameter>();

        /// <summary>This block's values of <see cref="DeclaredParameters"/> (created with the defaults on first use).</summary>
        public ParameterSet Settings => _settings ??= new ParameterSet(WithLabel(DeclaredParameters));

        // --- The block's own name (2026-11-14): a Label in every block's settings, so Clone / CopyFrom / undo / save
        // by key carry it. Empty = the block's name (BehaviorGraph.DisplayNameOf: "Speed Block", "Speed Block #2"). ---

        /// <summary>Longest label: fits the automation picker's owner list and the lanes' name boxes (cut with "..." there).</summary>
        public const int MaxLabelLength = 24;

        /// <summary>The user's name for this placed block (empty = its block name). Shown in the automation picker and lanes, and the timeline / strip hovers.</summary>
        public static readonly TextParameter LabelParameter = new("Label", "Label", string.Empty)
        {
            MaxLength = MaxLabelLength,
            AllowedCharacter = IsLabelCharacter,
            Hint = "Your name for this block (empty = its block name).\nShown in the automation picker, on its lanes and in the timeline's hover texts.",
        };

        /// <summary>Letters, digits, spaces and a few marks: nothing that breaks the generated comments it appears in.</summary>
        public static bool IsLabelCharacter(char c) => char.IsLetterOrDigit(c) || LabelMarks.IndexOf(c) >= 0;

        private const string LabelMarks = " -_'#.,()!?:+";

        /// <summary>The label as typed, or empty.</summary>
        public string Label
        {
            get => Settings.Get(LabelParameter);
            set => Settings.Set(LabelParameter, value);
        }

        /// <summary>One combined list per declaration, so every instance (and clone) of a block type shares it (ParameterSet.CopyFrom compares the lists).</summary>
        private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<IReadOnlyList<Parameter>, Parameter[]> LabelledDeclarations = new();

        private static IReadOnlyList<Parameter> WithLabel(IReadOnlyList<Parameter> declared) =>
            LabelledDeclarations.GetValue(declared, list => new[] { (Parameter)LabelParameter }.Concat(list).ToArray());

        /// <summary>
        /// The per-projectile state the block needs, as <c>static readonly</c> <see cref="StateSlot"/>s (none by default).
        /// The block itself is shared by every projectile, so it never keeps such state in a field: the previewer reads
        /// and writes it with <see cref="IBehaviorProjectile.GetState{T}"/> / <see cref="IBehaviorProjectile.SetState{T}"/>
        /// (owner = <c>this</c>), and the generated code uses one field per slot (<see cref="StateField"/>,
        /// <see cref="StateAssignment"/>). See the state-slots pattern (DRAFT).
        /// </summary>
        public virtual IReadOnlyList<StateSlot> StateSlots => System.Array.Empty<StateSlot>();

        /// <summary>The state fields of the file being generated; set by BehaviorCodeGenerator before it asks for this block's code.</summary>
        internal GeneratedStateFields GeneratedState { get; set; }

        /// <summary>
        /// For the generated code (ActionStatements / ToString): the field holding this projectile's value of <paramref name="slot"/>.
        /// Internal too, so a shared generator helper (Behavior.Targets.TargetSelector.Statements) can write a block's slots.
        /// </summary>
        protected internal string StateField(StateSlot slot) => RequireGeneratedState().Name(this, slot);

        /// <summary>
        /// For the generated code: the statement <c>field = valueExpression;</c> (3-tab indent, newline), followed by
        /// Projectile.netUpdate = true when the slot is <see cref="StateSync.Synced"/>. Use it for every write of a slot.
        /// </summary>
        protected internal string StateAssignment(StateSlot slot, string valueExpression) => RequireGeneratedState().Assignment(this, slot, valueExpression);

        /// <summary>
        /// <see cref="StateField(StateSlot)"/> for a slot of another, shared owner, such as the motion pipeline's
        /// <see cref="MotionPipeline.GravityOnSlot"/> (owner <see cref="MotionPipeline.DefaultForces"/>). The generator only
        /// allocates such a field when a connected block needs it (for the gravity slot: a block in the DefaultForces stage).
        /// </summary>
        protected string StateField(IStateOwner owner, StateSlot slot) => RequireGeneratedState().Name(owner, slot);

        /// <summary><see cref="StateAssignment(StateSlot, string)"/> for a slot of another, shared owner (see <see cref="StateField(IStateOwner, StateSlot)"/>).</summary>
        protected string StateAssignment(IStateOwner owner, StateSlot slot, string valueExpression) => RequireGeneratedState().Assignment(owner, slot, valueExpression);

        // --- Parameter values in generated code (Plans/AutomationTracks.md): every value goes through
        // CodeGeneration.GeneratedParameterValue, so an automated parameter becomes its lane's call and a block without
        // automation writes exactly the literal it wrote before. ---

        /// <summary>A float setting in generated code: its literal, or the automation lane's call at the hook's age.</summary>
        protected string Code(FloatParameter parameter) => GeneratedParameterValue.Float(Settings, parameter);

        /// <summary>An int setting in generated code: its literal, or the automation lane's call.</summary>
        protected string Code(IntParameter parameter) => GeneratedParameterValue.Int(Settings, parameter);

        /// <summary>
        /// A value derived from a setting (radians from degrees, ticks from seconds...): <paramref name="literal"/> (the text
        /// written before automation) when not automated; otherwise <paramref name="derived"/> applied to the lane's call,
        /// which must compute what the block's property computes, with the same float operations.
        /// </summary>
        protected string Code(Parameter parameter, string literal, System.Func<string, string> derived) =>
            GeneratedParameterValue.Value(Settings, parameter, literal, derived);

        /// <summary>Whether the setting is written as an automation call in the file being generated (code whose shape depends on the value uses its general form then).</summary>
        protected bool IsAutomatedInCode(Parameter parameter) => GeneratedParameterValue.IsAutomated(Settings, parameter);

        /// <summary>For generated comments: <paramref name="literal"/>, or "automated".</summary>
        protected string CommentValue(Parameter parameter, string literal) => GeneratedParameterValue.Comment(Settings, parameter, literal);

        private GeneratedStateFields RequireGeneratedState() =>
            GeneratedState ?? throw new System.InvalidOperationException($"{BlockName}: state fields are only known while BehaviorCodeGenerator generates this block's code.");

        /// <summary>
        /// Called once per block class by tModLoader while the mod loads (ModType's ILoadable.Load: Load() then
        /// Register()): the only place a block is added to <see cref="ActionBlockLoader"/>.
        /// </summary>
        protected sealed override void Register()
        {
            Type = ActionBlockLoader.Register(this);
        }

        /// <summary>
        /// Called once per block by tModLoader after every mod's content is registered (Mod.SetupContent). Already
        /// registered in <see cref="Register"/>: only sets the template's static defaults here, as ModType asks.
        /// </summary>
        public sealed override void SetupContent()
        {
            SetStaticDefaults();
        }

        /// <summary>
        /// The previewer's version of this action: what its generated code does, written against
        /// <paramref name="projectile"/> in Terraria's conventions (Y down, px/tick), so it reads like the generated
        /// code. Never cast it to the previewer's projectile: a real Terraria projectile may implement it later.
        /// </summary>
        public abstract void ExecuteBehavior(IBehaviorProjectile projectile);

        /// <summary>
        /// Adds this block's own controls to the configuration menu (the menu already shows name, description,
        /// timing and colour). By default one control per declared parameter (<see cref="BuildParameterControls"/>;
        /// "No options" without any). Override only for controls a parameter can't describe. Controls write straight
        /// into this instance: the menu edits a draft copy, so Cancel simply discards it.
        /// </summary>
        public virtual void BuildConfigSection(StackPanel section)
        {
            BuildParameterControls(section);
        }

        /// <summary>
        /// The config menu calls this one. Override it when the options need to open a popup larger than the menu
        /// (<paramref name="popupHost"/>, e.g. TransformBlock's sprite picker); by default it builds
        /// <see cref="BuildConfigSection(StackPanel)"/>, with <paramref name="popupHost"/> handed to the standard controls
        /// so dropdown parameters (<see cref="OptionPresentation.Dropdown"/>) open their list instead of falling back to a
        /// row of buttons.
        /// </summary>
        public virtual void BuildConfigSection(StackPanel section, IPopupHost popupHost)
        {
            _configPopupHost = popupHost;
            try
            {
                BuildConfigSection(section);
            }
            finally
            {
                _configPopupHost = null;
            }
        }

        /// <summary>
        /// The standard controls of <see cref="Settings"/>; subscribe to the editor's UserChanged to react to edits (SoundBlock).
        /// Inside <see cref="BuildConfigSection(StackPanel, IPopupHost)"/> the editor gets the menu's popup host (dropdowns).
        /// </summary>
        private protected ParameterEditor BuildParameterControls(StackPanel section) =>
            new ParameterEditor(section, Settings, only: DeclaredParameters, popupHost: _configPopupHost);

        /// <summary>
        /// Copies every field (MemberwiseClone) and gives the copy its own <see cref="Settings"/> values (without the
        /// original's Changed subscribers). Blocks holding other mutable reference-type fields override
        /// <see cref="OnCloned"/> to deep-copy them.
        /// </summary>
        public ActionBlock Clone()
        {
            ActionBlock clone = (ActionBlock)MemberwiseClone();
            clone._settings = _settings?.Clone();
            // A clone is a fresh block for the simulation, as with the previous Activator-based clone.
            clone.IsConsumed = false;
            clone.OnCloned();
            return clone;
        }

        /// <summary>Called on the new copy right after <see cref="Clone"/>. Replace shared reference-type fields with copies here.</summary>
        protected virtual void OnCloned()
        {
        }

        public override string ToString()
        {
            return $"ActionBlock: {BlockName}, Type: {Type}, StartTime: {StartTime}";
        }

        /// <summary>
        /// Generated statements for this action when it is reached on <paramref name="eventType"/>: indented with 3 tabs,
        /// each ending in a newline, without any time guard (the code generator adds the timeline guard for actions
        /// sitting straight on the timeline). By default the block's ToString() (timed blocks write their own time
        /// window there, impact blocks their OnTileCollide statements); instant blocks return ActionStatements().
        /// </summary>
        public virtual string GenerateStatements(GraphEventType eventType) => ToString();

        /// <summary>Namespaces the generated code needs for this action (added to the generated file's usings).</summary>
        /// <summary>
        /// What the block does, in a few plain words, for the generated code's comments (Plans/Bundles.md: a shared timeline
        /// guard names each block inside it and what it does). The block's description by default; blocks whose
        /// description is a joke or depends on a mode say it here.
        /// </summary>
        public virtual string CodeSummary => InfoTag;

        public virtual IEnumerable<string> RequiredUsings => System.Array.Empty<string>();

        /// <summary>
        /// Methods the action's generated code calls (e.g. TargetSelector.FindNearestEnemyHelper), written once per file
        /// however many blocks need them (BehaviorCodeGenerator.AppendHelperMethods, de-duplicated by key). May depend on
        /// the settings (only the Nearest enemy target needs FindNearestEnemy). None by default.
        /// </summary>
        public virtual IEnumerable<GeneratedHelper> RequiredHelpers => System.Array.Empty<GeneratedHelper>();

        // --- Commented-out / temporary code ---

        //public float Duration { get; set; }
    }

    /// <summary>
    /// A block that does one thing once: at its time on the timeline, or each time another event runs it.
    /// Subclasses write the action itself in <see cref="ActionStatements"/>; the time guard is added here.
    /// </summary>
    public abstract class InstantActionBlock : ActionBlock
    {
        private static readonly GraphEventType[] Events = { GraphEventType.Spawn, GraphEventType.HitNPC };

        public sealed override BlockUseType UseType => BlockUseType.Instant;

        /// <summary>Timeline and on hit NPC by default; a block may add more events it makes sense on.</summary>
        public override IReadOnlyList<GraphEventType> SupportedEvents => Events;

        /// <summary>The action's generated statements, indented with 3 tabs, each ending in a newline. No time guard.</summary>
        protected abstract string ActionStatements();

        /// <summary>
        /// The statements for the hook the action is reached in (<paramref name="eventType"/>: Spawn = AI(), TileImpact =
        /// OnTileCollide, HitNPC = OnHitNPC, Death = OnKill), for blocks whose code depends on what that hook has in scope
        /// (OnHitNPC's <c>target</c> and <c>damageDone</c>: Behavior.Targets.EnemyScope). By default
        /// <see cref="ActionStatements()"/> for every hook; the timeline code passes Spawn.
        /// </summary>
        protected virtual string ActionStatements(GraphEventType eventType) => ActionStatements();

        /// <summary>
        /// The timeline's time guard line: the action runs on the tick elapsedTicks == <see cref="ActionBlock.StartTick"/>, or,
        /// repeating, on every cycle's first tick (<see cref="ActionBlock.TimelineSchedule"/>).
        /// </summary>
        public string TimelineGuard =>
            $"\t\t\tif ({TimelineSchedule.Condition(WeaponCompiler.ElapsedTimeVariable)})\n";

        /// <summary>On the timeline: on the ticks <see cref="TimelineGuard"/> checks.</summary>
        public sealed override bool RunsOnTimelineTick(int elapsedTicks) => TimelineSchedule.RunsOn(elapsedTicks);

        /// <summary>Timeline code: the action at its tick, inside <see cref="TimelineGuard"/>.</summary>
        public sealed override string ToString()
        {
            StringBuilder builder = new StringBuilder();
            builder.Append(TimelineGuard);
            builder.Append($"\t\t\t{{\n");
            builder.Append(GeneratedCodeFormat.Indent(ActionStatements(GraphEventType.Spawn)));
            builder.Append($"\t\t\t}}\n");
            return builder.ToString();
        }

        /// <summary>The statements alone: other events, chains and delays run the action every time they reach it.</summary>
        public sealed override string GenerateStatements(GraphEventType eventType) => ActionStatements(eventType);
    }

    public abstract class TimedActionBlock : ActionBlock
    {
        private static readonly GraphEventType[] Events = { GraphEventType.Spawn };

        public sealed override BlockUseType UseType => BlockUseType.Timed;

        public override IReadOnlyList<GraphEventType> SupportedEvents => Events;

        public float Duration { get; internal set; }

        /// <summary>Last tick of the action's generated window (<c>elapsedTicks &lt;= EndTick</c>, truncated like <see cref="ActionBlock.StartTick"/>).</summary>
        public int EndTick => TickRule.TimelineTick(StartTime + Duration);

        /// <summary>
        /// The generated window test <c>elapsedTicks &gt;= StartTick &amp;&amp; elapsedTicks &lt;= EndTick</c>: the ticks the action
        /// runs on, which are also the ticks its motion stage applies on (the pipeline's default-forces check uses it too).
        /// </summary>
        public string TimelineWindowCondition => TimelineSchedule.Condition(WeaponCompiler.ElapsedTimeVariable);

        /// <summary>The window lasts from StartTick to EndTick; repeating, every cycle has the same window (TimelineRepeat.Schedule).</summary>
        public override TimelineRepeat.Schedule TimelineSchedule => TimelineRepeat.ScheduleFor(ActiveTimelineRepeat, StartTick, EndTick - StartTick);

        /// <summary>The generated time window line: <c>if (</c><see cref="TimelineWindowCondition"/><c>)</c> (3-tab indent, newline).</summary>
        protected string TimelineWindowGuard => TimelineWindowGuardText;

        /// <summary>The window guard line every timed block's ToString() starts with (the code generator takes the body out of it to share a guard).</summary>
        public string TimelineWindowGuardText => $"\t\t\tif ({TimelineWindowCondition})\n";

        /// <summary>On the timeline: every tick of <see cref="TimelineWindowGuard"/>'s window.</summary>
        public sealed override bool RunsOnTimelineTick(int elapsedTicks) => TimelineSchedule.RunsOn(elapsedTicks);

        /// <summary>
        /// Whether <paramref name="elapsedTicks"/> is the tick after one of the block's windows (each cycle's, when it repeats):
        /// the end moment (<see cref="OnWindowEnd"/>) and, for a repeating block, where its state starts over.
        /// </summary>
        public bool IsWindowEndTick(int elapsedTicks) => TimelineSchedule.IsEndTick(elapsedTicks);

        /// <summary>
        /// Whether something happens on the end ticks: <see cref="HasWindowEnd"/>, or a repeating block with state slots
        /// (they start over each cycle, so a "started" flag sets up every cycle like the first).
        /// </summary>
        public bool HasCycleEnd => HasWindowEnd || (TimelineSchedule.IsRepeating && StateSlots.Count > 0);

        // --- The window's end (step 10, Follow Cursor): one extra moment, the tick after the window's last one. ---

        /// <summary>
        /// Whether the block does something when its window is over (<see cref="OnWindowEnd"/> / <see cref="WindowEndStatements"/>).
        /// Only for timed blocks in a motion stage (Steering, Override): the runner calls it in the stage, in timeline order,
        /// on <see cref="WindowEndTick"/>, and the generator writes it right after the block's window code in the stage.
        /// </summary>
        public virtual bool HasWindowEnd => false;

        /// <summary>The tick after the window's last one: <see cref="EndTick"/> + 1.</summary>
        public int WindowEndTick => EndTick + 1;

        /// <summary>The previewer's / interpreter's end moment (runs once per projectile, on <see cref="WindowEndTick"/>).</summary>
        public virtual void OnWindowEnd(IBehaviorProjectile projectile)
        {
        }

        /// <summary>The generated end moment's statements (3-tab indent, no guard: the generator adds <c>if (elapsedTicks == WindowEndTick)</c>).</summary>
        public virtual string WindowEndStatements() => string.Empty;

        /// <summary>The generated guard line of the end moment (3-tab indent, newline).</summary>
        public string WindowEndGuard =>
            $"\t\t\tif ({TimelineSchedule.EndCondition(WeaponCompiler.ElapsedTimeVariable)}) // {BlockName}: its window is over\n";
    }

    /// <summary>
    /// A block that runs every time the projectile hits a tile, instead of at a time. In the generated mod its
    /// <see cref="ActionBlock.ToString"/> output goes into <c>public override bool OnTileCollide(Vector2 oldVelocity)</c>
    /// (see <see cref="CodeGeneration.WeaponCompiler"/>); in the previewer SimulatorProjectile's runner
    /// (BehaviorRunner.OnTileCollide) runs <see cref="ActionBlock.ExecuteBehavior"/> when it hits an edge of the previewer box, with
    /// <see cref="IBehaviorProjectile.ImpactOldVelocity"/> holding the velocity from before the collision.
    /// <see cref="ActionBlock.StartTime"/> is not used.
    /// </summary>
    public abstract class ImpactActionBlock : ActionBlock
    {
        private static readonly GraphEventType[] Events = { GraphEventType.TileImpact };

        public sealed override BlockUseType UseType => BlockUseType.Impact;

        public override IReadOnlyList<GraphEventType> SupportedEvents => Events;

        /// <summary>Impact blocks change the velocity in OnTileCollide, after the move's tile collision, outside the per-tick stages.</summary>
        public sealed override MotionStage MotionStage => MotionStage.Collision;

        /// <summary>
        /// The block's vote for OnTileCollide's return value: true = the projectile dies on impact (vanilla default),
        /// false = it survives. When several impact blocks are placed, the projectile dies if any of them returns true.
        /// </summary>
        public abstract bool KillsProjectile { get; }
    }
}
