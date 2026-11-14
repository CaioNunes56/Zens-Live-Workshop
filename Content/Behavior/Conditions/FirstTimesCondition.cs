using System.Collections.Generic;
using System.Globalization;
using ZensLiveWorkshop.Content.Parameters;
using ZensLiveWorkshop.Content.State;

namespace ZensLiveWorkshop.Content.Behavior.Conditions
{
    /// <summary>True the first <see cref="Times"/> times it is checked, per projectile (then false).</summary>
    public sealed class FirstTimesCondition : BehaviorCondition
    {
        private static readonly IntParameter TimesParameter = new("Times", "Times", defaultValue: 1, min: 1, max: 20) { Automatable = false };

        private static readonly Parameter[] Declared = { TimesParameter };

        /// <summary>
        /// Per projectile: how many times the condition was checked. Local: a host node is reached from one event only, so
        /// the counter is written and read in the same hook (on every machine, or on the owner alone for OnHitNPC).
        /// Written inside the generated condition (<c>branch0Count++ &lt; N</c>), so not simply switchable to Synced.
        /// </summary>
        public static readonly StateSlot<int> TimesReachedSlot = new("Count");

        private static readonly StateSlot[] Slots = { TimesReachedSlot };

        public int Times
        {
            get => Settings.Get(TimesParameter);
            set => Settings.Set(TimesParameter, value);
        }

        public override string DisplayName => "First N times";

        public override int MenuOrder => 0;

        public override string Summary => $"first {TimesText} time(s)?";

        public override string Explanation => $"\"yes\" the first {TimesText} time(s) it is reached by a projectile, \"no\" after that.";

        protected override IReadOnlyList<Parameter> DeclaredParameters => Declared;

        public override IReadOnlyList<StateSlot> StateSlots => Slots;

        public override bool Evaluate(IBehaviorProjectile projectile)
        {
            int count = projectile.GetState(this, TimesReachedSlot);
            projectile.SetState(this, TimesReachedSlot, count + 1);
            return count < Times;
        }

        public override string GenerateExpression() => $"{StateField(TimesReachedSlot)}++ < {TimesText}";

        private string TimesText => Times.ToString(CultureInfo.InvariantCulture);
    }
}
