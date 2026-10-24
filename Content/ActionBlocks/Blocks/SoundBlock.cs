using System.Collections.Generic;
using Terraria.Audio;
using Terraria.ID;
using ZensLiveWorkshop.Content.Behavior;
using ZensLiveWorkshop.Content.Parameters;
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

        private static readonly OptionParameter<SoundChoice> SoundParameter =
            new("Sound", "Sound", SoundChoice.Item10, "Bounce", "Explosion", "Magic", "Dig", "Swing") { OptionWidth = 76f };

        private static readonly Parameter[] Declared = { SoundParameter };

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

        public SoundChoice Sound
        {
            get => Settings.Get(SoundParameter);
            set => Settings.Set(SoundParameter, value);
        }

        protected override IReadOnlyList<Parameter> DeclaredParameters => Declared;

        public override void SetStaticDefaults()
        {
            base.SetStaticDefaults();
            StartTime = DefaultStartTime;
        }

        public override void ExecuteBehavior(IBehaviorProjectile projectile)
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
            // Let the user hear the choice right away.
            BuildParameterControls(section).UserChanged += parameter => ExecuteBehavior(null);
        }

        protected override string ActionStatements() =>
            $"\t\t\tSoundEngine.PlaySound(SoundID.{Sound}, Projectile.position);\n";
    }
}
