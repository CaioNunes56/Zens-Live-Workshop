using System.Collections.Generic;
using System.Globalization;
using System.Text;
using ZensLiveWorkshop.Content.Behavior;
using ZensLiveWorkshop.Content.CodeGeneration;
using ZensLiveWorkshop.Content.Parameters;
using ZensLiveWorkshop.Content.State;

namespace ZensLiveWorkshop.Content.ActionBlocks.Blocks
{
    /// <summary>
    /// The black hole (Plans/BlackHole.md step 2): a splash (SplashBurstBlock's) on the first tick of its window, then every
    /// <see cref="EverySeconds"/> while the window runs; spanning the lifetime, it hurts everything around the projectile
    /// every second. Timeline only (the user works on the timeline: no Repeat needed). The next pulse's tick is a Local
    /// state slot (AI runs on every machine; only the owner strikes). Stage None.
    /// </summary>
    internal class DamagePulseBlock : TimedActionBlock
    {
        private const float DefaultStartTime = 0f;
        private const float DefaultDuration = 3f;

        /// <summary>Seconds between two pulses; ticks through TickRule.WaitTicks (rounded, at least 1).</summary>
        private static readonly FloatParameter EverySecondsParameter =
            new("EverySeconds", "Every (seconds)", defaultValue: 1f, min: 0.1f, max: 10f) { StoredDecimals = 1, DisplayDecimals = 1 };

        private static readonly Parameter[] Declared = { EverySecondsParameter };

        /// <summary>The tick of the next pulse (TickRule.NotScheduled before the first, which is the window's first tick).</summary>
        public static readonly StateSlot<int> NextPulseTickSlot = new("NextPulseTick", TickRule.NotScheduled);

        private static readonly StateSlot[] Slots = { NextPulseTickSlot };

        public override string InfoTag => "Damages every enemy in the splash area at the start, then every few seconds while it runs. Uses the Splash radius and Splash damage from Stats > Projectile.";

        public override string BlockName => "Damage Pulse Block";

        public override BlockGroup Group => BlockGroup.Combat;

        protected override IReadOnlyList<Parameter> DeclaredParameters => Declared;

        public override IReadOnlyList<StateSlot> StateSlots => Slots;

        public override IEnumerable<GeneratedHelper> RequiredHelpers => SplashBurstBlock.SplashHelpers();

        public float EverySeconds
        {
            get => Settings.Get(EverySecondsParameter);
            set => Settings.Set(EverySecondsParameter, value);
        }

        /// <summary>Ticks between pulses (TickRule.WaitTicks: rounded, at least 1).</summary>
        public int IntervalTicks => TickRule.WaitTicks(EverySeconds);

        public override void SetStaticDefaults()
        {
            base.SetStaticDefaults();
            StartTime = DefaultStartTime;
            Duration = DefaultDuration;
        }

        public override void ExecuteBehavior(IBehaviorProjectile projectile)
        {
            int nextPulse = projectile.GetState(this, NextPulseTickSlot);
            if (nextPulse != TickRule.NotScheduled && !TickRule.IsDue(nextPulse, projectile.ElapsedTicks))
                return;

            projectile.SetState(this, NextPulseTickSlot, TickRule.FireTick(projectile.ElapsedTicks, IntervalTicks));
            SplashBurstBlock.Burst(projectile);
        }

        public override string ToString()
        {
            string next = StateField(NextPulseTickSlot);
            string notScheduled = TickRule.NotScheduled.ToString(CultureInfo.InvariantCulture);
            StringBuilder builder = new StringBuilder();
            builder.Append(TimelineWindowGuard);
            builder.Append("\t\t\t{\n");
            builder.Append($"\t\t\t\t// {BlockName}: a splash now, then every {EverySeconds.ToString("0.##", CultureInfo.InvariantCulture)}s while it runs\n");
            builder.Append($"\t\t\t\tif ({next} == {notScheduled} || {next} == {WeaponCompiler.ElapsedTimeVariable})\n");
            builder.Append("\t\t\t\t{\n");
            builder.Append(GeneratedCodeFormat.Indent(GeneratedCodeFormat.Indent(StateAssignment(NextPulseTickSlot, $"{WeaponCompiler.ElapsedTimeVariable} + {IntervalTicks.ToString(CultureInfo.InvariantCulture)}"))));
            builder.Append(GeneratedCodeFormat.Indent(GeneratedCodeFormat.Indent(SplashBurstBlock.BurstStatement(GraphEventType.Spawn))));
            builder.Append("\t\t\t\t}\n");
            builder.Append("\t\t\t}\n");
            return builder.ToString();
        }
    }
}
