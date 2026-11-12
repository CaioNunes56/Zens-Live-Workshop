using System;
using System.Collections.Generic;
using System.Globalization;
using Terraria.ModLoader;
using ZensLiveWorkshop.Content.CodeGeneration;
using ZensLiveWorkshop.Content.Parameters;
using ZensLiveWorkshop.Content.State;

namespace ZensLiveWorkshop.Content.Behavior.Conditions
{
    /// <summary>
    /// Something a flow node checks (today: what a <see cref="BranchNode"/> asks). One class per condition, registered
    /// like action blocks: tModLoader creates one template per class while the mod loads (ModType autoloading) and
    /// <see cref="Register"/> adds it to <see cref="BehaviorConditionLoader"/>, so a new condition is one new class and
    /// no switch anywhere. Each condition owns its texts, its settings (<see cref="DeclaredParameters"/>), its
    /// per-projectile state (<see cref="StateSlots"/>), the previewer check (<see cref="Evaluate"/>) and the generated
    /// C# expression (<see cref="GenerateExpression"/>), which must agree. A host node keeps one instance per condition
    /// type (<see cref="CreateInstance"/>), so each condition keeps its own values. See the conditions pattern (DRAFT).
    /// </summary>
    public abstract class BehaviorCondition : ModType, IConfigurable, IStateOwner
    {
        private ParameterSet _settings;

        /// <summary>
        /// Stable identifier: the stored value of the host's condition choice (save files, AI answers) and the base of the
        /// future localization key. The class name (ModType.Name), so never rename a class that shipped.
        /// </summary>
        public string Key => Name;

        /// <summary>English name of the option in the condition choice, e.g. "First N times".</summary>
        public abstract string DisplayName { get; }

        /// <summary>Position in the condition choice (lower first, then by <see cref="Key"/>); tModLoader loads classes in name order.</summary>
        public virtual int MenuOrder => 0;

        /// <summary>Short question for the graph node's subtitle with the current values, e.g. "first 3 time(s)?".</summary>
        public abstract string Summary { get; }

        /// <summary>Sentence saying when the answer is yes and when no, with the current values (the host adds its own name).</summary>
        public abstract string Explanation { get; }

        /// <summary>The condition's settings, declared once as <c>static readonly</c> parameters, in menu order (none by default).</summary>
        protected virtual IReadOnlyList<Parameter> DeclaredParameters => Array.Empty<Parameter>();

        /// <summary>This instance's values of <see cref="DeclaredParameters"/> (created with the defaults on first use).</summary>
        public ParameterSet Settings => _settings ??= new ParameterSet(DeclaredParameters);

        /// <summary>
        /// Per-projectile state the check needs (none by default), owned by this instance: the previewer keys it by
        /// (this, slot), and the host's generated fields are named after the host (e.g. <c>branch0Count</c>).
        /// </summary>
        public virtual IReadOnlyList<StateSlot> StateSlots => Array.Empty<StateSlot>();

        /// <summary>
        /// The previewer's check, against <paramref name="projectile"/> in Terraria's conventions (Y down, px/tick, ticks).
        /// Must give what <see cref="GenerateExpression"/> computes in-game, state writes included.
        /// </summary>
        public abstract bool Evaluate(IBehaviorProjectile projectile);

        /// <summary>
        /// The generated C# boolean expression (placed in <c>if (...)</c>, so it may read and write this condition's state
        /// fields, e.g. <c>branch0Count++ &lt; 3</c>). Valid in every hook the host can run from: AI, OnTileCollide,
        /// OnHitNPC and OnKill (so no AI-only locals such as elapsedTicks; use <see cref="ElapsedTicksExpression"/> for
        /// the age, which is right in every hook). Numbers culture-safe (GeneratedCodeFormat).
        /// </summary>
        public abstract string GenerateExpression();

        /// <summary>The state fields of the file being generated; set by BehaviorCodeGenerator before it asks for <see cref="GenerateExpression"/>.</summary>
        internal GeneratedStateFields GeneratedState { get; set; }

        /// <summary>
        /// The age expression of the hook the condition is being generated into; set by BehaviorCodeGenerator right before it
        /// asks for <see cref="GenerateExpression"/> (null = <see cref="GeneratedCodeConstants.ElapsedTicksInAnyHook"/>).
        /// </summary>
        internal string GeneratedElapsedTicks { get; set; }

        /// <summary>
        /// For <see cref="GenerateExpression"/>: the projectile's age in ticks, right for the hook being generated
        /// (<see cref="GeneratedCodeConstants.ElapsedTicksInOnKill"/> in OnKill, where Projectile.timeLeft is already 0).
        /// </summary>
        protected string ElapsedTicksExpression => GeneratedElapsedTicks ?? GeneratedCodeConstants.ElapsedTicksInAnyHook;

        /// <summary>For <see cref="GenerateExpression"/>: the field holding this projectile's value of <paramref name="slot"/>.</summary>
        protected string StateField(StateSlot slot) =>
            (GeneratedState ?? throw new InvalidOperationException($"{Key}: state fields are only known while BehaviorCodeGenerator generates the condition."))
                .Name(this, slot);

        /// <summary>A new instance of this condition type with its own settings (a copy of these values) and no generated-code context.</summary>
        public BehaviorCondition CreateInstance()
        {
            BehaviorCondition copy = (BehaviorCondition)MemberwiseClone();
            copy._settings = _settings?.Clone();
            copy.GeneratedState = null;
            copy.GeneratedElapsedTicks = null;
            return copy;
        }

        /// <summary>Called once per condition class by tModLoader while the mod loads (ILoadable.Load: Load() then Register()).</summary>
        protected sealed override void Register()
        {
            BehaviorConditionLoader.Register(this);
        }

        /// <summary>Called by tModLoader after every mod's content is registered; only runs SetStaticDefaults, as ModType asks.</summary>
        public sealed override void SetupContent()
        {
            SetStaticDefaults();
        }

        /// <summary>A number for user-facing texts: invariant culture, up to 2 decimals (like the graph view's other texts).</summary>
        protected static string Number(float value) => value.ToString("0.##", CultureInfo.InvariantCulture);
    }
}
