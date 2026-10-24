using Microsoft.Xna.Framework;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using Terraria;
using Terraria.ModLoader;
using ZensLiveWorkshop.Content.Behavior;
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

        public int Type { get; private set; }

        public abstract string InfoTag { get; }

        public abstract string BlockName { get; }

        public float StartTime { get; set; }

        // --- Timeline ticks. One place for the tick rules the generated AI() writes and the previewer applies to its
        // ElapsedTicks (the generated elapsedTicks), so both run a timeline action on exactly the same ticks. ---

        /// <summary>First tick the action runs on: <c>(int)(StartTime * 60)</c>, as in the generated time guards.</summary>
        public int StartTick => (int)(StartTime * WeaponCompiler.TicksPerSecond);

        /// <summary>How long the action lasts on the timeline, in seconds (0 for instant actions).</summary>
        protected virtual float TimelineDuration => 0f;

        /// <summary>
        /// Start of the window in which the action owns the motion (the generated <c>blockIsActiveThisFrame</c>: no
        /// default drag and gravity), in ticks, not rounded: the generated code compares elapsedTicks with this number.
        /// </summary>
        public float ActiveFromTicks => StartTime * WeaponCompiler.TicksPerSecond;

        /// <summary>End of that window (inclusive), not rounded. For an instant action it equals <see cref="ActiveFromTicks"/>.</summary>
        public float ActiveToTicks => (StartTime + TimelineDuration) * WeaponCompiler.TicksPerSecond;

        /// <summary>Whether the action owns the motion on tick <paramref name="elapsedTicks"/> (generated: blockIsActiveThisFrame).</summary>
        public bool OwnsMotionOnTick(int elapsedTicks) => elapsedTicks >= ActiveFromTicks && elapsedTicks <= ActiveToTicks;

        /// <summary>Whether a timeline action runs on tick <paramref name="elapsedTicks"/> (the generated time guard). False for blocks that can't sit on the timeline.</summary>
        public virtual bool RunsOnTimelineTick(int elapsedTicks) => false;

        public bool IsConsumed { get; set; }

        public virtual string TexturePath => Texture;

        /// <summary>
        /// The block's own settings, declared once as <c>static readonly</c> parameters, in menu order (none by default).
        /// The config menu builds its controls from them, <see cref="Clone"/> copies their values, and generic code
        /// reads and writes them by key through <see cref="Settings"/>. See the parameters pattern (DRAFT).
        /// </summary>
        protected virtual IReadOnlyList<Parameter> DeclaredParameters => System.Array.Empty<Parameter>();

        /// <summary>This block's values of <see cref="DeclaredParameters"/> (created with the defaults on first use).</summary>
        public ParameterSet Settings => _settings ??= new ParameterSet(DeclaredParameters);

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

        /// <summary>For the generated code (ActionStatements / ToString): the field holding this projectile's value of <paramref name="slot"/>.</summary>
        protected string StateField(StateSlot slot) => RequireGeneratedState().Name(this, slot);

        /// <summary>
        /// For the generated code: the statement <c>field = valueExpression;</c> (3-tab indent, newline), followed by
        /// Projectile.netUpdate = true when the slot is <see cref="StateSync.Synced"/>. Use it for every write of a slot.
        /// </summary>
        protected string StateAssignment(StateSlot slot, string valueExpression) => RequireGeneratedState().Assignment(this, slot, valueExpression);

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
        /// <see cref="BuildConfigSection(StackPanel)"/>.
        /// </summary>
        public virtual void BuildConfigSection(StackPanel section, IPopupHost popupHost)
        {
            BuildConfigSection(section);
        }

        /// <summary>The standard controls of <see cref="Settings"/>; subscribe to the editor's UserChanged to react to edits (SoundBlock).</summary>
        private protected ParameterEditor BuildParameterControls(StackPanel section) => new ParameterEditor(section, Settings);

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
        public virtual IEnumerable<string> RequiredUsings => System.Array.Empty<string>();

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

        /// <summary>The timeline's time guard line: the action runs on the tick elapsedTicks == <see cref="ActionBlock.StartTick"/>.</summary>
        public string TimelineGuard =>
            $"\t\t\tif ({WeaponCompiler.ElapsedTimeVariable} == {StartTick.ToString(CultureInfo.InvariantCulture)})\n";

        /// <summary>On the timeline: once, on the tick <see cref="TimelineGuard"/> checks.</summary>
        public sealed override bool RunsOnTimelineTick(int elapsedTicks) => elapsedTicks == StartTick;

        /// <summary>Timeline code: the action at its tick, inside <see cref="TimelineGuard"/>.</summary>
        public sealed override string ToString()
        {
            StringBuilder builder = new StringBuilder();
            builder.Append(TimelineGuard);
            builder.Append($"\t\t\t{{\n");
            builder.Append(GeneratedCodeFormat.Indent(ActionStatements()));
            builder.Append($"\t\t\t}}\n");
            return builder.ToString();
        }

        /// <summary>The statements alone: other events, chains and delays run the action every time they reach it.</summary>
        public sealed override string GenerateStatements(GraphEventType eventType) => ActionStatements();
    }

    public abstract class TimedActionBlock : ActionBlock
    {
        private static readonly GraphEventType[] Events = { GraphEventType.Spawn };

        public sealed override BlockUseType UseType => BlockUseType.Timed;

        public override IReadOnlyList<GraphEventType> SupportedEvents => Events;

        public float Duration { get; internal set; }

        protected override float TimelineDuration => Duration;

        /// <summary>Last tick of the action's generated window (<c>elapsedTicks &lt;= EndTick</c>, truncated like <see cref="ActionBlock.StartTick"/>).</summary>
        public int EndTick => (int)((StartTime + Duration) * WeaponCompiler.TicksPerSecond);

        /// <summary>The generated time window line: <c>if (elapsedTicks &gt;= StartTick &amp;&amp; elapsedTicks &lt;= EndTick)</c> (3-tab indent, newline).</summary>
        protected string TimelineWindowGuard =>
            $"\t\t\tif ({WeaponCompiler.ElapsedTimeVariable} >= {StartTick.ToString(CultureInfo.InvariantCulture)} && {WeaponCompiler.ElapsedTimeVariable} <= {EndTick.ToString(CultureInfo.InvariantCulture)})\n";

        /// <summary>On the timeline: every tick of <see cref="TimelineWindowGuard"/>'s window.</summary>
        public sealed override bool RunsOnTimelineTick(int elapsedTicks) => elapsedTicks >= StartTick && elapsedTicks <= EndTick;
    }

    /// <summary>
    /// A block that runs every time the projectile hits a tile, instead of at a time. In the generated mod its
    /// <see cref="ActionBlock.ToString"/> output goes into <c>public override bool OnTileCollide(Vector2 oldVelocity)</c>
    /// (see <see cref="CodeGeneration.WeaponCompiler"/>); in the previewer SimulatorProjectile runs
    /// <see cref="ActionBlock.ExecuteBehavior"/> when it hits an edge of the previewer box, with
    /// <see cref="IBehaviorProjectile.ImpactOldVelocity"/> holding the velocity from before the collision.
    /// <see cref="ActionBlock.StartTime"/> is not used.
    /// </summary>
    public abstract class ImpactActionBlock : ActionBlock
    {
        private static readonly GraphEventType[] Events = { GraphEventType.TileImpact };

        public sealed override BlockUseType UseType => BlockUseType.Impact;

        public override IReadOnlyList<GraphEventType> SupportedEvents => Events;

        /// <summary>
        /// The block's vote for OnTileCollide's return value: true = the projectile dies on impact (vanilla default),
        /// false = it survives. When several impact blocks are placed, the projectile dies if any of them returns true.
        /// </summary>
        public abstract bool KillsProjectile { get; }
    }
}
