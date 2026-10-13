using Terraria.ModLoader;
using ZensLiveWorkshop.Content.DataControl;
using ZensLiveWorkshop.Content.Widgets.PlayerPreview;

namespace ZensLiveWorkshop.Content.LogicElements.ActionBlock
{
    public enum BlockUseType
    {
        Instant,
        Timed
    }

    /// <summary>
    /// Base class for the action blocks. If a dev wants to add a new action block he needs to create a class that inherits for this and override the ExecuteBehavior method to define the effects of the block
    /// </summary>
    public abstract class ActionBlock : ModTexturedType
    {
        public abstract BlockUseType UseType { get; }

        public int Type { get; private set; }

        public abstract string InfoTag { get; }

        public abstract string BlockName { get; }

        public float StartTime { get; set; }

        public bool IsConsumed { get; set; }

        public virtual string TexturePath => Texture;

        protected sealed override void Register()
        {
            Type = ActionBlockLoader.Register(this);
        }

        public sealed override void SetupContent()
        {
            // tModLoader triggers this once per class automatically!
            Type = ActionBlockLoader.Register(this);

            SetStaticDefaults();
        }

        public abstract void ExecuteBehavior(SimulatorProjectile projectile);

        public ActionBlock Clone()
        {
            var clone = (ActionBlock)System.Activator.CreateInstance(GetType());
            clone.Type = this.Type;
            clone.StartTime = this.StartTime;
            if (this is TimedActionBlock sourceTimed && clone is TimedActionBlock cloneTimed)
            {
                cloneTimed.Duration = sourceTimed.Duration;
            }
            return clone;
        }

        public override string ToString()
        {
            return $"ActionBlock: {BlockName}, Type: {Type}, StartTime: {StartTime}";
        }

        // --- Commented-out / temporary code ---

        //public float Duration { get; set; }
    }

    public abstract class InstantActionBlock : ActionBlock
    {
        public sealed override BlockUseType UseType => BlockUseType.Instant;
    }

    public abstract class TimedActionBlock : ActionBlock
    {
        public sealed override BlockUseType UseType => BlockUseType.Timed;

        public float Duration { get; internal set; }
    }
}
