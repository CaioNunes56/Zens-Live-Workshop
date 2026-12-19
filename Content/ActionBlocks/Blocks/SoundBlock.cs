using System.Collections.Generic;
using System.IO;
using Terraria.Audio;
using Terraria.GameContent.UI.Elements;
using Terraria.ID;
using Terraria.UI;
using ZensLiveWorkshop.Content.Behavior;
using ZensLiveWorkshop.Content.CodeGeneration;
using ZensLiveWorkshop.Content.Parameters;
using ZensLiveWorkshop.Content.UI;
using ZensLiveWorkshop.Content.UI.Components;
using ZensLiveWorkshop.Content.UI.Components.Layout;
using ZensLiveWorkshop.Content.Utilities;
using ZensLiveWorkshop.Content.Workshop;

namespace ZensLiveWorkshop.Content.ActionBlocks.Blocks
{
    /// <summary>
    /// Plays a sound: a vanilla one, or a sound file (.wav/.ogg/.mp3) from the user's input folder. Makes sense on
    /// every event (a sound at a time, on impact, on hit, on death), so it supports all of them.
    /// Vanilla: previewer SoundEngine.PlaySound(style); generated code the same sound at the projectile's position. Only
    /// SoundID members used the same way in ExampleMod are offered.
    /// File: previewer AudioFileLoader.Play; the code generator exports the file next to the projectile as
    /// "&lt;class&gt;_Sound&lt;i&gt;.&lt;ext&gt;" (<see cref="ExportSoundSuffix"/>, ProjectileExportPlan) and the generated code plays
    /// <c>new SoundStyle(Texture + suffix)</c>, the mod-asset path of that file. See the audio-files pattern (DRAFT).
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

        public enum SoundSource
        {
            Vanilla,
            File,
        }

        private const float DefaultStartTime = 1f;
        private const float SourceOptionWidth = 120f;
        private const float ArrowButtonSize = 28f;
        private const float FileNameWidth = 260f;
        private const float StepperGap = 4f;
        private const float StepperTextScale = 0.85f;
        /// <summary>Longer file names are cut with "..." so they fit between the arrows.</summary>
        private const int MaxShownNameLength = 30;
        private const string Ellipsis = "...";
        private const string NoFileText = "No file chosen";
        private const string NoFilesFoundText = "No sound files found";

        // Source first: the VisibleWhen rules below call SourceParameter.IsAnyOf while the static fields initialize.
        private static readonly OptionParameter<SoundSource> SourceParameter =
            new("Source", "Source", SoundSource.Vanilla, "Terraria", "Your file") { OptionWidth = SourceOptionWidth };

        private static readonly OptionParameter<SoundChoice> SoundParameter =
            new("Sound", "Sound", SoundChoice.Item10, "Bounce", "Explosion", "Magic", "Dig", "Swing")
            {
                OptionWidth = 76f,
                VisibleWhen = SourceParameter.IsAnyOf(SoundSource.Vanilla),
            };

        /// <summary>Full path of the chosen sound file; null until one is chosen. Chosen with the file stepper, so no standard control.</summary>
        private static readonly CustomParameter<string> FileParameter =
            new("File", "Sound file", defaultValue: null) { VisibleWhen = SourceParameter.IsAnyOf(SoundSource.File), HoldsFilePath = true };

        private static readonly Parameter[] Declared = { SourceParameter, SoundParameter, FileParameter };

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

        public override string CodeSummary => "plays a sound";

        public override BlockGroup Group => BlockGroup.Audio;

        public override IReadOnlyList<GraphEventType> SupportedEvents => Events;

        public override IEnumerable<string> RequiredUsings => Usings;

        public SoundSource Source
        {
            get => Settings.Get(SourceParameter);
            set => Settings.Set(SourceParameter, value);
        }

        public SoundChoice Sound
        {
            get => Settings.Get(SoundParameter);
            set => Settings.Set(SoundParameter, value);
        }

        public string File
        {
            get => Settings.Get(FileParameter);
            set => Settings.Set(FileParameter, value);
        }

        /// <summary>The sound file the export should copy: <see cref="File"/> when the block plays a file, else null.</summary>
        public string FileToExport => Source == SoundSource.File ? File : null;

        /// <summary>
        /// Added to the projectile's Texture path for the exported sound file (e.g. "_Sound0"), set by the code generator
        /// (ProjectileExportPlan) before <see cref="ToString"/>; null when nothing is exported.
        /// </summary>
        public string ExportSoundSuffix { get; set; }

        protected override IReadOnlyList<Parameter> DeclaredParameters => Declared;

        public override void SetStaticDefaults()
        {
            base.SetStaticDefaults();
            StartTime = DefaultStartTime;
        }

        public override void ExecuteBehavior(IBehaviorProjectile projectile)
        {
            if (Source == SoundSource.File)
            {
                AudioFileLoader.Play(File);
                return;
            }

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

        /// <summary>
        /// The source toggle, then either the vanilla sounds or the file stepper. Rebuilt (deferred, see
        /// DeferredUIActions) when the source changes, since the toggle's own click is still being handled. Every change
        /// plays the chosen sound, so the user hears it right away.
        /// </summary>
        public override void BuildConfigSection(StackPanel section)
        {
            section.Clear();
            section.InsertChild(ParameterControls.Create(SourceParameter, Settings, parameter => DeferredUIActions.Enqueue(() =>
            {
                BuildConfigSection(section);
                section.Activate();
                section.Recalculate();
                ExecuteBehavior(null);
            })));

            if (Source == SoundSource.Vanilla)
            {
                section.InsertChild(ParameterControls.Create(SoundParameter, Settings, parameter => ExecuteBehavior(null)));
                return;
            }

            section.InsertSpace(ParameterEditor.ControlGap);
            section.InsertChild(BuildFileStepper());
            section.InsertSpace(ParameterEditor.ControlGap);
            section.InsertChild(new UIText(FolderHint, ParameterEditor.NoteTextScale));
        }

        protected override string ActionStatements()
        {
            if (Source == SoundSource.Vanilla)
                return $"\t\t\tSoundEngine.PlaySound(SoundID.{Sound}, {GeneratedCodeConstants.ProjectilePosition});\n";

            if (ExportSoundSuffix == null)
                return $"\t\t\t// {BlockName}: no sound file chosen, nothing happens.\n";

            return $"\t\t\tSoundEngine.PlaySound(new SoundStyle({GeneratedCodeConstants.ModProjectileTexture} + \"{ExportSoundSuffix}\"), " +
                   $"{GeneratedCodeConstants.ProjectilePosition}); // {Path.GetFileName(File)}\n";
        }

        private static string FolderHint =>
            $"Put .wav, .ogg or .mp3 files in InputFolder/{WorkshopValues.SelectedWeaponClass}";

        /// <summary>"&lt; file name &gt;": the arrows step through the sound files in the input folder (read again on every click, so new files show up) and play the new choice.</summary>
        private UIElement BuildFileStepper()
        {
            UIElement stepper = new UIElement()
                .WithSize(Dim.Px(FileNameWidth + (2f * ArrowButtonSize) + (2f * StepperGap)), Dim.Px(ArrowButtonSize));

            Row row = new Row(StepperGap).WithHeight(Dim.Fill());
            row.AutoHeight = false;

            UIElement nameBox = new UIElement().WithSize(Dim.Px(FileNameWidth), Dim.Fill());
            UIText nameText = new UIText(ShownFileName(File), StepperTextScale).WithAlign(0.5f, 0.5f);
            nameBox.Append(nameText);

            LabeledButton previous = new LabeledButton("<", ArrowButtonSize, ArrowButtonSize, StepperTextScale);
            previous.OnLeftClick += (evt, element) => StepFile(-1, nameText);

            LabeledButton next = new LabeledButton(">", ArrowButtonSize, ArrowButtonSize, StepperTextScale);
            next.OnLeftClick += (evt, element) => StepFile(1, nameText);

            row.InsertChild(previous);
            row.InsertChild(nameBox);
            row.InsertChild(next);
            stepper.Append(row);
            return stepper;
        }

        private void StepFile(int step, UIText nameText)
        {
            IReadOnlyList<string> files = AudioFileLoader.FindAudioFiles(WeaponCompiler.InputFolder(WorkshopValues.SelectedWeaponClass));
            if (files.Count == 0)
            {
                nameText.SetText(NoFilesFoundText);
                return;
            }

            int current = -1;
            for (int i = 0; i < files.Count; i++)
            {
                if (string.Equals(files[i], File, System.StringComparison.OrdinalIgnoreCase))
                    current = i;
            }

            // From "nothing chosen", > picks the first file and < the last.
            int index = current < 0
                ? (step > 0 ? 0 : files.Count - 1)
                : ((current + step) % files.Count + files.Count) % files.Count;

            File = files[index];
            nameText.SetText(ShownFileName(File));
            ExecuteBehavior(null);
        }

        private static string ShownFileName(string path)
        {
            if (string.IsNullOrEmpty(path))
                return NoFileText;

            string name = Path.GetFileName(path);
            return name.Length <= MaxShownNameLength ? name : name.Substring(0, MaxShownNameLength - Ellipsis.Length) + Ellipsis;
        }
    }
}
