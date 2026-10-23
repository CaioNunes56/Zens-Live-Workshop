using System.Collections.Generic;
using Terraria.Audio;
using Terraria.ID;
using ZensLiveWorkshop.Content.Behavior;
using ZensLiveWorkshop.Content.Previewer;
using ZensLiveWorkshop.Content.UI.Components;
using ZensLiveWorkshop.Content.UI.Components.Layout;

namespace ZensLiveWorkshop.Content.ActionBlocks.Blocks
{
    /// <summary>
    /// Plays a vanilla sound. Makes sense on every event (a sound at a time, on impact, on hit, on death), so it
    /// supports all of them. Previewer: SoundEngine.PlaySound(style); generated code: the same sound at the
    /// projectile's position. Only SoundID members used the same way in ExampleMod are offered.
    /// </summary>
    internal class SoundBlock : InstantActionBlock
    {
        /// <summary>The offered sounds. The member names are the SoundID member names written into generated code.</summary>
        public enum SoundChoice
        {
            Item10,
            Item14,
            Item20,
            Dig,
            Item1,
        }

        private const float DefaultStartTime = 1f;
        private const float OptionWidth = 76f;
        private const float ToggleHeight = 30f;

        private static readonly string[] SoundLabels = { "Bounce", "Explosion", "Magic", "Dig", "Swing" };

        private static readonly GraphEventType[] Events =
        {
            GraphEventType.Spawn,
            GraphEventType.TileImpact,
            GraphEventType.HitNPC,
            GraphEventType.Death,
        };

        private static readonly string[] Usings = { "Terraria.Audio", "Terraria.ID" };

        public override string InfoTag => "Plays a sound";

        public override string BlockName => "Sound Block";

        public override IReadOnlyList<GraphEventType> SupportedEvents => Events;

        public override IEnumerable<string> RequiredUsings => Usings;

        public SoundChoice Sound { get; set; } = SoundChoice.Item10;

        public override void SetStaticDefaults()
        {
            base.SetStaticDefaults();
            StartTime = DefaultStartTime;
        }

        public override void ExecuteBehavior(SimulatorProjectile projectile)
        {
            switch (Sound)
            {
                case SoundChoice.Item10:
                    SoundEngine.PlaySound(SoundID.Item10);
                    break;
                case SoundChoice.Item14:
                    SoundEngine.PlaySound(SoundID.Item14);
                    break;
                case SoundChoice.Item20:
                    SoundEngine.PlaySound(SoundID.Item20);
                    break;
                case SoundChoice.Dig:
                    SoundEngine.PlaySound(SoundID.Dig);
                    break;
                case SoundChoice.Item1:
                    SoundEngine.PlaySound(SoundID.Item1);
                    break;
            }
        }

        public override void BuildConfigSection(StackPanel section)
        {
            OptionToggle soundToggle = new OptionToggle(SoundLabels, (int)Sound, OptionWidth, ToggleHeight);
            soundToggle.SelectionChanged += index =>
            {
                Sound = (SoundChoice)index;
                // Let the user hear the choice right away.
                ExecuteBehavior(null);
            };
            section.InsertChild(soundToggle);
        }

        protected override string ActionStatements() =>
            $"\t\t\tSoundEngine.PlaySound(SoundID.{Sound}, Projectile.position);\n";
    }
}
