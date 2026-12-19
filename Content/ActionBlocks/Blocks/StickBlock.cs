using Microsoft.Xna.Framework;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using ZensLiveWorkshop.Content.Behavior;
using ZensLiveWorkshop.Content.Behavior.Motion;
using ZensLiveWorkshop.Content.CodeGeneration;
using ZensLiveWorkshop.Content.Parameters;

namespace ZensLiveWorkshop.Content.ActionBlocks.Blocks
{
    /// <summary>
    /// Sticks where it lands instead of breaking (an arrow in a wall, a mine on the floor): on impact the velocity becomes
    /// zero and the motion pipeline's hold starts (<see cref="MotionPipeline.Hold"/>): no gravity, drag, steering or
    /// movement, the rotation kept, until its lifetime ends or for <see cref="StickSeconds"/>, after which it falls again or
    /// disappears. The holding itself is the pipeline's, in the runner and the generated AI() alike; this block only
    /// starts it. Trigger limits work as for Bounce (max 1 + a Bounce second: sticks once, then bounces).
    /// <para>Multiplayer: OnTileCollide runs on every machine, so the hold's Local slots agree everywhere. In a world a tile
    /// mined away under a stuck projectile leaves it hanging until the hold ends (vanilla's stuck arrows fall; not handled).</para>
    /// </summary>
    internal class StickBlock : ImpactActionBlock
    {
        /// <summary>What happens when a timed stick ends. Member names are the stored values: never rename one.</summary>
        public enum StickEnd
        {
            Falls,
            Disappears,
        }

        private const float ThenOptionWidth = 130f;

        // Forever first: the other settings are only visible when it is off (static fields initialize in order).
        private static readonly BoolParameter ForeverParameter = new("Forever", "Until it runs out of time", defaultValue: true);

        /// <summary>How long it stays stuck; becomes ticks through TickRule.WaitTicks (at least 1).</summary>
        private static readonly FloatParameter StickSecondsParameter =
            new("StickSeconds", "Stays stuck (seconds)", defaultValue: 2f, min: 0.1f, max: 30f)
            {
                StoredDecimals = 1,
                DisplayDecimals = 1,
                VisibleWhen = values => !values.Get(ForeverParameter),
            };

        private static readonly OptionParameter<StickEnd> ThenParameter =
            new("Then", "Then", StickEnd.Falls, "Falls", "Disappears")
            {
                OptionWidth = ThenOptionWidth,
                VisibleWhen = values => !values.Get(ForeverParameter),
            };

        private static readonly Parameter[] Declared = { ForeverParameter, StickSecondsParameter, ThenParameter };

        public override string InfoTag => "Sticks where it lands instead of breaking: for a while, or until it runs out of time.";

        public override string BlockName => "Stick Block";

        public override BlockGroup Group => BlockGroup.Collision;

        /// <summary>It survives the impact (it sticks).</summary>
        public override bool KillsProjectile => false;

        /// <summary>Starts the motion pipeline's hold: the generator then writes the hold's fields and checks.</summary>
        public override bool StartsMotionHold => true;

        protected override IReadOnlyList<Parameter> DeclaredParameters => Declared;

        public bool Forever
        {
            get => Settings.Get(ForeverParameter);
            set => Settings.Set(ForeverParameter, value);
        }

        public float StickSeconds
        {
            get => Settings.Get(StickSecondsParameter);
            set => Settings.Set(StickSecondsParameter, value);
        }

        public StickEnd Then
        {
            get => Settings.Get(ThenParameter);
            set => Settings.Set(ThenParameter, value);
        }

        /// <summary>How many ticks the hold lasts (unused when <see cref="Forever"/>).</summary>
        public int StickTicks => TickRule.WaitTicks(StickSeconds);

        private bool KillsWhenReleased => !Forever && Then == StickEnd.Disappears;

        public override void ExecuteBehavior(IBehaviorProjectile projectile)
        {
            projectile.Velocity = Vector2.Zero;
            int untilTick = Forever ? MotionPipeline.HoldForever : TickRule.FireTick(projectile.ElapsedTicks, StickTicks);
            projectile.SetState(MotionPipeline.Hold, MotionPipeline.HoldUntilTickSlot, untilTick);
            projectile.SetState(MotionPipeline.Hold, MotionPipeline.HoldKillsSlot, KillsWhenReleased);
        }

        public override string ToString()
        {
            string untilTick = Forever
                ? $"{MotionPipeline.HoldForever.ToString(CultureInfo.InvariantCulture)} /* until it runs out of time */"
                : $"{GeneratedCodeConstants.ElapsedTicksInAnyHook} + {Code(StickSecondsParameter, StickTicks.ToString(CultureInfo.InvariantCulture), seconds => $"({GeneratedParameterValue.WaitTicks(seconds)})")}";

            StringBuilder builder = new StringBuilder();
            builder.Append($"\t\t\t// {BlockName}: stop here; the motion hold in AI() keeps it still{(Forever ? "" : KillsWhenReleased ? ", then it disappears" : ", then it falls")}\n");
            builder.Append($"\t\t\t{WeaponCompiler.ProjectileVelocityVariable} = Vector2.Zero;\n");
            builder.Append(StateAssignment(MotionPipeline.Hold, MotionPipeline.HoldUntilTickSlot, untilTick));
            builder.Append(StateAssignment(MotionPipeline.Hold, MotionPipeline.HoldKillsSlot, KillsWhenReleased ? "true" : "false"));
            return builder.ToString();
        }
    }
}
