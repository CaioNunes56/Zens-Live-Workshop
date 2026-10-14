using Microsoft.Xna.Framework;
using Terraria.GameContent.UI.Elements;
using Terraria.ModLoader;
using ZensLiveWorkshop.Content.Previewer;
using ZensLiveWorkshop.Content.UI.Components.Layout;

namespace ZensLiveWorkshop.Content.ActionBlocks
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
        /// <summary>Default <see cref="DisplayColor"/>: the colour lane markers had before blocks had a colour.</summary>
        public static readonly Color DefaultDisplayColor = Color.Red;

        private const float NoOptionsTextScale = 0.8f;
        private const string NoOptionsText = "No options";

        public abstract BlockUseType UseType { get; }

        /// <summary>
        /// Colour used to draw this block's markers in the timeline, so blocks in the same lane can be told apart.
        /// Preview only: never written into generated code.
        /// </summary>
        public Color DisplayColor { get; set; } = DefaultDisplayColor;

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

        /// <summary>
        /// Adds this block's own controls to the configuration menu (the menu already shows name, description,
        /// timing and colour). Controls should write straight into this instance: the menu edits a draft copy,
        /// so Cancel simply discards it. Blocks without options call <see cref="AddNoOptionsText"/>.
        /// </summary>
        public abstract void BuildConfigSection(StackPanel section);

        /// <summary>
        /// Copies every field (MemberwiseClone), so configuration fields added by blocks are copied too.
        /// Blocks holding mutable reference-type fields override <see cref="OnCloned"/> to deep-copy them.
        /// </summary>
        public ActionBlock Clone()
        {
            ActionBlock clone = (ActionBlock)MemberwiseClone();
            // A clone is a fresh block for the simulation, as with the previous Activator-based clone.
            clone.IsConsumed = false;
            clone.OnCloned();
            return clone;
        }

        /// <summary>Called on the new copy right after <see cref="Clone"/>. Replace shared reference-type fields with copies here.</summary>
        protected virtual void OnCloned()
        {
        }

        protected static void AddNoOptionsText(StackPanel section)
        {
            section.InsertChild(new UIText(NoOptionsText, NoOptionsTextScale));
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
