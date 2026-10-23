using Microsoft.Xna.Framework;
using Terraria;
using Terraria.GameContent.UI.Elements;
using Terraria.ModLoader;
using ZensLiveWorkshop.Content.Previewer;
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
        /// The config menu calls this one. Override it when the options need to open a popup larger than the menu
        /// (<paramref name="popupHost"/>, e.g. TransformBlock's sprite picker); by default it builds
        /// <see cref="BuildConfigSection(StackPanel)"/>.
        /// </summary>
        public virtual void BuildConfigSection(StackPanel section, IPopupHost popupHost)
        {
            BuildConfigSection(section);
        }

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

    /// <summary>
    /// A block that runs every time the projectile hits a tile, instead of at a time. In the generated mod its
    /// <see cref="ActionBlock.ToString"/> output goes into <c>public override bool OnTileCollide(Vector2 oldVelocity)</c>
    /// (see <see cref="CodeGeneration.WeaponCompiler"/>); in the previewer <see cref="SimulatorProjectile"/> runs
    /// <see cref="ActionBlock.ExecuteBehavior"/> when it hits an edge of the previewer box, with
    /// <see cref="SimulatorProjectile.ImpactOldVelocity"/> holding the velocity from before the collision.
    /// <see cref="ActionBlock.StartTime"/> is not used.
    /// </summary>
    public abstract class ImpactActionBlock : ActionBlock
    {
        public sealed override BlockUseType UseType => BlockUseType.Impact;

        /// <summary>
        /// The block's vote for OnTileCollide's return value: true = the projectile dies on impact (vanilla default),
        /// false = it survives. When several impact blocks are placed, the projectile dies if any of them returns true.
        /// </summary>
        public abstract bool KillsProjectile { get; }

        /// <summary><see cref="MaxTriggers"/> value meaning "no limit" (the behaviour before limits existed, and the default).</summary>
        public const int UnlimitedTriggers = 0;
        /// <summary>Highest limit the config slider offers.</summary>
        public const int MaxTriggerLimit = 20;

        /// <summary>
        /// How many impacts this block reacts to, per projectile (<see cref="UnlimitedTriggers"/> = every impact).
        /// Once a projectile used them up, the block does nothing on its later impacts.
        /// Edited in the config menu (ActionBlockConfigMenu), copied by <see cref="ActionBlock.Clone"/>.
        /// </summary>
        public int MaxTriggers { get; set; } = UnlimitedTriggers;

        /// <summary>When true (and limited), the impact that uses up the last trigger runs the effect and then kills the projectile.</summary>
        public bool DespawnAfterMaxTriggers { get; set; }

        public bool HasTriggerLimit => MaxTriggers != UnlimitedTriggers;

        /// <summary>
        /// Handles one impact for a projectile that already triggered this block <paramref name="triggerCount"/> times
        /// (updated in place). Shared rule of the previewer (SimulatorProjectile.HandleImpact) and the generated
        /// OnTileCollide (WeaponCompiler.GenerateOnTileCollide):
        /// limit used up = nothing happens and false is returned; otherwise the effect runs, the count goes up and
        /// true is returned, with <paramref name="votesKill"/> = <see cref="KillsProjectile"/>, or true if this was
        /// the last trigger and <see cref="DespawnAfterMaxTriggers"/> is on.
        /// </summary>
        public bool TryTrigger(SimulatorProjectile projectile, ref int triggerCount, out bool votesKill)
        {
            votesKill = false;
            if (HasTriggerLimit && triggerCount >= MaxTriggers)
                return false;

            ExecuteBehavior(projectile);
            triggerCount++;

            votesKill = KillsProjectile || (HasTriggerLimit && DespawnAfterMaxTriggers && triggerCount >= MaxTriggers);
            return true;
        }
    }
}
