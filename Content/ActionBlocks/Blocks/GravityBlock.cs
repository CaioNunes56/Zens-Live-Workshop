using System.Collections.Generic;
using ZensLiveWorkshop.Content.Behavior;
using ZensLiveWorkshop.Content.Behavior.Motion;
using ZensLiveWorkshop.Content.Parameters;

namespace ZensLiveWorkshop.Content.ActionBlocks.Blocks
{
    /// <summary>
    /// Turns this projectile's gravity off, on, or flips it, from the tick it runs (a dart that flies straight for a
    /// moment and then drops; a projectile that floats after its first bounce). It writes the motion pipeline's shared
    /// <see cref="MotionPipeline.GravityOnSlot"/> (owner <see cref="MotionPipeline.DefaultForces"/>), which stage 1 reads
    /// on every later tick; the drag still applies. As an instant block in the
    /// <see cref="Behavior.Motion.MotionStage.DefaultForces"/> stage it runs in the graph walk, before stage 1, so it
    /// already applies on its own tick, in the previewer, the in-world interpreter and the generated AI() alike
    /// (motion-pipeline pattern). Rigid body: no gravity in its step while off (already wired in both physics twins).
    /// <para>Timeline and On impact only. Not On hit NPC: that hook runs on the owner's machine only, and the slot is
    /// Local (every other machine would keep the gravity on); making it Synced would let late packets set back a value
    /// every machine also writes (state-slots pattern). Not On death: pointless.</para>
    /// </summary>
    internal class GravityBlock : InstantActionBlock
    {
        /// <summary>What the block does to the gravity. The member names are the stored values: never rename one.</summary>
        public enum GravityMode
        {
            Off,
            On,
            Toggle,
        }

        private const float DefaultStartTime = 0.5f;
        private const float ModeOptionWidth = 90f;

        private static readonly OptionParameter<GravityMode> ModeParameter =
            new("Mode", "Gravity", GravityMode.Off, "Off", "On", "Flip")
            {
                OptionWidth = ModeOptionWidth,
                OptionDescriptions = new[]
                {
                    "From now on it flies without falling (drag still slows it).",
                    "From now on it falls again.",
                    "Off if it was on, on if it was off.",
                },
            };

        private static readonly Parameter[] Declared = { ModeParameter };

        private static readonly GraphEventType[] Events = { GraphEventType.Spawn, GraphEventType.TileImpact };

        public override string InfoTag => "Turns gravity off, on, or flips it from this moment.";

        public override string BlockName => "Gravity Block";

        public override BlockGroup Group => BlockGroup.Motion;

        /// <summary>Changes the default forces themselves: writes <see cref="MotionPipeline.GravityOnSlot"/>, read by stage 1.</summary>
        public override MotionStage MotionStage => MotionStage.DefaultForces;

        /// <summary>Timeline and On impact (and what chains, delays and repeats reach from them); see the class summary for why not the others.</summary>
        public override IReadOnlyList<GraphEventType> SupportedEvents => Events;

        protected override IReadOnlyList<Parameter> DeclaredParameters => Declared;

        public GravityMode Mode
        {
            get => Settings.Get(ModeParameter);
            set => Settings.Set(ModeParameter, value);
        }

        public override void SetStaticDefaults()
        {
            base.SetStaticDefaults();
            StartTime = DefaultStartTime;
        }

        public override void ExecuteBehavior(IBehaviorProjectile projectile)
        {
            bool gravityOn;
            switch (Mode)
            {
                case GravityMode.On:
                    gravityOn = true;
                    break;
                case GravityMode.Toggle:
                    gravityOn = !projectile.GetState(MotionPipeline.DefaultForces, MotionPipeline.GravityOnSlot);
                    break;
                case GravityMode.Off:
                default:
                    gravityOn = false;
                    break;
            }

            projectile.SetState(MotionPipeline.DefaultForces, MotionPipeline.GravityOnSlot, gravityOn);
        }

        /// <summary>The same write on the generated field (<c>defaultForces0GravityOn</c>, allocated because this block is in the DefaultForces stage).</summary>
        protected override string ActionStatements()
        {
            string value;
            switch (Mode)
            {
                case GravityMode.On:
                    value = "true";
                    break;
                case GravityMode.Toggle:
                    value = "!" + StateField(MotionPipeline.DefaultForces, MotionPipeline.GravityOnSlot);
                    break;
                case GravityMode.Off:
                default:
                    value = "false";
                    break;
            }

            return StateAssignment(MotionPipeline.DefaultForces, MotionPipeline.GravityOnSlot, value);
        }
    }
}
