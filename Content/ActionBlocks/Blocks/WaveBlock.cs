using Microsoft.Xna.Framework;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using Terraria.GameContent.UI.Elements;
using Terraria.UI;
using ZensLiveWorkshop.Content.Behavior;
using ZensLiveWorkshop.Content.Behavior.Children;
using ZensLiveWorkshop.Content.Behavior.Motion;
using ZensLiveWorkshop.Content.CodeGeneration;
using ZensLiveWorkshop.Content.Parameters;
using ZensLiveWorkshop.Content.UI;
using ZensLiveWorkshop.Content.UI.Components;
using ZensLiveWorkshop.Content.UI.Components.Layout;
using ZensLiveWorkshop.Content.UI.SpritePicker;
using ZensLiveWorkshop.Content.Workshop;
using ZensLiveWorkshop.Content.Workshop.Definitions;

namespace ZensLiveWorkshop.Content.ActionBlocks.Blocks
{
    /// <summary>
    /// Sends out a wave (Plans/EffectBlocks.md), shape Ring: a child projectile that stays where it was spawned, grows from
    /// its start to its end radius over its duration and fades, and hits each enemy once when its edge reaches it (a real
    /// projectile: "Deals damage" off = a visual only). The first child spawner (<see cref="IChildSpawner"/>): the runner
    /// spawns it through <c>World.SpawnChild</c> on the owner's machine, the menu previewer and the in-world interpreter
    /// run it as a <see cref="RingWave"/>, the export writes one ModProjectile class per Wave block
    /// (CodeGeneration.ChildCodeGenerator) and the spawn statement here.
    /// <para>Per spawn (automatable, read at the projectile's age when the wave leaves): start radius, end radius,
    /// duration (the child's ai[0..2]), damage and knockback percents. Fixed (not automatable: the export has no more ai
    /// slots): edge width, fade start; options: growth, colour; the sprite.</para>
    /// </summary>
    internal class WaveBlock : InstantActionBlock, IChildSpawner
    {
        private const float DefaultStartTime = 0.5f;
        /// <summary>Damage and knockback are a percent of the projectile's (int arithmetic for the damage, as Lifesteal).</summary>
        private const int Percent = 100;
        private const float MaxRadius = 600f;
        private const float ColourDropdownWidth = 110f;
        private const float ButtonWidth = 160f;
        private const float ButtonHeight = 32f;
        private const float ButtonTextScale = 0.85f;
        private const float ButtonGap = 10f;
        private const string ChooseSpriteText = "Choose sprite...";
        private const string BuiltInRingText = "Use built-in ring";
        private const string PickerTitle = "Sprite of the wave";
        private const string BuiltInRingNote = "Sprite: the built-in ring (its line is the edge width)";
        private const string UnreadableNoteFormat = "Sprite: {0} can't be read, the built-in ring is used";
        private const string SpriteNoteFormat = "Sprite: {0} ({1} frame(s)), as wide as the ring";
        private const string NoHostNote = "Open this block from the workshop to choose a sprite";

        private static readonly FloatParameter StartRadiusParameter =
            new("StartRadius", "Start radius (px)", defaultValue: 16f, min: 0f, max: MaxRadius)
            {
                StoredDecimals = 0,
                DisplayDecimals = 0,
                Hint = "How big the ring is when it appears.\nAn enemy wholly inside it is never hit by this wave.",
            };

        private static readonly FloatParameter EndRadiusParameter =
            new("EndRadius", "End radius (px)", defaultValue: 160f, min: 0f, max: MaxRadius)
            {
                StoredDecimals = 0,
                DisplayDecimals = 0,
                Hint = "How big it is at the end.\nSmaller than the start radius: a ring closing in.",
            };

        private static readonly FloatParameter DurationParameter =
            new("Duration", "Duration (s)", defaultValue: 0.5f, min: 0.05f, max: 5f)
            {
                StoredDecimals = 2,
                DisplayDecimals = 2,
                Hint = "How long the wave lives, growing from the start to the end radius.",
            };

        private static readonly OptionParameter<WaveGrowth> GrowthParameter =
            new("Growth", "Growth", WaveGrowth.Steady, "Steady", "Fast then slow");

        private static readonly IntParameter FadeStartParameter =
            new("FadeStart", "Fades from (%)", defaultValue: 50, min: 0, max: Percent)
            {
                Automatable = false,
                Hint = "When it starts fading, as a part of its life (100 = it doesn't fade).\nRead when the wave is spawned: not automatable.",
            };

        private static readonly FloatParameter EdgeWidthParameter =
            new("EdgeWidth", "Edge width (px)", defaultValue: 24f, min: 2f, max: 200f)
            {
                StoredDecimals = 0,
                DisplayDecimals = 0,
                Automatable = false,
                Hint = "How thick the ring's edge is: the band that hits enemies,\nand the built-in ring's line. Not automatable.",
            };

        /// <summary>The user's sprite; null = the built-in ring. Chosen with the buttons, so no standard control.</summary>
        private static readonly CustomParameter<ProjectileSprite> SpriteParameter = new("Sprite", "Sprite", defaultValue: null);

        private static readonly OptionParameter<WaveColor> ColourParameter =
            new("Colour", "Colour", WaveColor.White, "White", "Gold", "Orange", "Red", "Pink", "Purple", "Blue", "Cyan", "Green")
            {
                Presentation = OptionPresentation.Dropdown,
                OptionWidth = ColourDropdownWidth,
                Hint = "The built-in ring's colour; tints your own sprite (White = as drawn).",
            };

        private static readonly BoolParameter DealsDamageParameter = new("DealsDamage", "Deals damage", defaultValue: true)
        {
            Hint = "Off: a visual only.",
        };

        private static readonly IntParameter DamagePercentParameter =
            new("DamagePercent", "Damage (%)", defaultValue: 50, min: 1, max: 300)
            {
                VisibleWhen = values => values.Get(DealsDamageParameter),
                Hint = "Of the projectile's damage when the wave leaves. Each enemy is hit once per wave.",
            };

        private static readonly IntParameter KnockbackPercentParameter =
            new("KnockbackPercent", "Knockback (%)", defaultValue: 100, min: 0, max: 300)
            {
                VisibleWhen = values => values.Get(DealsDamageParameter),
                Hint = "Of the projectile's knockback. Enemies are pushed away from the wave's centre.",
            };

        private static readonly Parameter[] Declared =
        {
            StartRadiusParameter, EndRadiusParameter, DurationParameter, GrowthParameter, FadeStartParameter, EdgeWidthParameter,
            SpriteParameter, ColourParameter, DealsDamageParameter, DamagePercentParameter, KnockbackPercentParameter,
        };

        private static readonly GraphEventType[] Events =
        {
            GraphEventType.Spawn,
            GraphEventType.TileImpact,
            GraphEventType.HitNPC,
            GraphEventType.Death,
        };

        public override string InfoTag => "Sends out a ring that grows and fades, hitting each enemy once as its edge reaches it.";

        public override string BlockName => "Wave Block";

        public override BlockGroup Group => BlockGroup.Effects;

        public override IReadOnlyList<GraphEventType> SupportedEvents => Events;

        protected override IReadOnlyList<Parameter> DeclaredParameters => Declared;

        public float StartRadius
        {
            get => Settings.Get(StartRadiusParameter);
            set => Settings.Set(StartRadiusParameter, value);
        }

        public float EndRadius
        {
            get => Settings.Get(EndRadiusParameter);
            set => Settings.Set(EndRadiusParameter, value);
        }

        public float Duration
        {
            get => Settings.Get(DurationParameter);
            set => Settings.Set(DurationParameter, value);
        }

        /// <summary>The wave's life in ticks (TickRule.WaitTicks: rounded, at least 1): its ai[2].</summary>
        public int DurationTicks => TickRule.WaitTicks(Duration);

        public WaveGrowth Growth
        {
            get => Settings.Get(GrowthParameter);
            set => Settings.Set(GrowthParameter, value);
        }

        public int FadeStartPercent
        {
            get => Settings.Get(FadeStartParameter);
            set => Settings.Set(FadeStartParameter, value);
        }

        public float EdgeWidth
        {
            get => Settings.Get(EdgeWidthParameter);
            set => Settings.Set(EdgeWidthParameter, value);
        }

        public ProjectileSprite Sprite
        {
            get => Settings.Get(SpriteParameter);
            set => Settings.Set(SpriteParameter, value);
        }

        /// <summary>The sprite the wave draws: the chosen one when its file exists, else null (the built-in ring).</summary>
        public ProjectileSprite ReadableSprite => Sprite != null && Sprite.FileExists ? Sprite : null;

        public WaveColor Colour
        {
            get => Settings.Get(ColourParameter);
            set => Settings.Set(ColourParameter, value);
        }

        public bool DealsDamage
        {
            get => Settings.Get(DealsDamageParameter);
            set => Settings.Set(DealsDamageParameter, value);
        }

        public int DamagePercent
        {
            get => Settings.Get(DamagePercentParameter);
            set => Settings.Set(DamagePercentParameter, value);
        }

        public int KnockbackPercent
        {
            get => Settings.Get(KnockbackPercentParameter);
            set => Settings.Set(KnockbackPercentParameter, value);
        }

        /// <summary>
        /// The generated child class this block spawns ("MySwordWave1"), set by ProjectileExportPlan before the code is
        /// written; null outside an export (the statement is then only a comment).
        /// </summary>
        public string ExportClassName { get; set; }

        public override void SetStaticDefaults()
        {
            base.SetStaticDefaults();
            StartTime = DefaultStartTime;
        }

        // ---------------------------------------------------------------- runner (previewer + interpreter)

        /// <summary>
        /// Spawns the ring where the projectile is, on the owner's machine only (AI, OnTileCollide and OnKill run on every
        /// machine; the new projectile reaches the others). Settings are read now, at the projectile's age (automation).
        /// </summary>
        public override void ExecuteBehavior(IBehaviorProjectile projectile)
        {
            if (!projectile.World.IsOwnerMachine)
                return;

            int damage = DealsDamage ? Math.Max(1, MotionPipeline.StrikeDamage(projectile) * DamagePercent / Percent) : 0;
            float knockback = DealsDamage ? projectile.Knockback * KnockbackPercent / Percent : 0f;
            projectile.World.SpawnChild(new ChildSpawn(this, projectile.Center, Vector2.Zero, damage, knockback,
                StartRadius, EndRadius, DurationTicks));
        }

        /// <summary>The ring's fixed settings, as they are now (a later edit of the block doesn't change waves already out).</summary>
        public ChildBehavior CreateChild() => new RingWave(new RingWaveSettings
        {
            EdgeWidth = EdgeWidth,
            FadeStartPercent = FadeStartPercent,
            Growth = Growth,
            Color = Colour,
            Sprite = ReadableSprite,
            FrameTicks = WorkshopProject.Current.Projectile.FrameTicks,
            DealsDamage = DealsDamage,
        });

        // ---------------------------------------------------------------- generated code

        public override string CodeSummary => "sends out a ring that grows and fades, hitting each enemy once";

        protected override string ActionStatements() => ActionStatements(GraphEventType.Spawn);

        /// <summary>
        /// The spawn statement (the same in every hook): on the owner's machine, <c>Projectile.NewProjectile</c> of the
        /// generated child class with the per-spawn values in ai0..ai2, through <see cref="ActionBlock.Code(FloatParameter)"/>
        /// so automated ones are their lanes' calls.
        /// </summary>
        protected override string ActionStatements(GraphEventType eventType)
        {
            const string Indent3 = "\t\t\t";
            const string Indent4 = "\t\t\t\t";
            if (ExportClassName == null)
                return $"{Indent3}// {BlockName}: no child class was generated for it, nothing happens.\n";

            string start = Code(StartRadiusParameter);
            string end = Code(EndRadiusParameter);
            string duration = Code(DurationParameter, DurationTicks.ToString(CultureInfo.InvariantCulture), GeneratedParameterValue.WaitTicks);
            string damage = DealsDamage
                ? $"Math.Max(1, {StrikeDamageCode()} * {Code(DamagePercentParameter)} / {Percent.ToString(CultureInfo.InvariantCulture)})"
                : "0";
            string knockback = DealsDamage
                ? $"{GeneratedCodeConstants.ProjectileKnockBack} * {Code(KnockbackPercentParameter)} / {GeneratedCodeFormat.Float(Percent)}"
                : "0f";

            StringBuilder builder = new StringBuilder();
            builder.Append($"{Indent3}// {BlockName}: a ring from {CommentValue(StartRadiusParameter, CommentNumber(StartRadius))} to " +
                           $"{CommentValue(EndRadiusParameter, CommentNumber(EndRadius))} px over " +
                           $"{CommentValue(DurationParameter, DurationTicks.ToString(CultureInfo.InvariantCulture))} ticks " +
                           (DealsDamage ? $"({CommentValue(DamagePercentParameter, DamagePercent.ToString(CultureInfo.InvariantCulture))} % of the damage)" : "(no damage)") +
                           $", see {ExportClassName}.cs\n");
            builder.Append($"{Indent3}if ({GeneratedCodeConstants.ProjectileOwnedByThisMachine})\n");
            builder.Append($"{Indent3}{{\n");
            builder.Append($"{Indent4}{GeneratedCodeConstants.ProjectileNewProjectile}({GeneratedCodeConstants.ProjectileSourceFromThis}, {GeneratedCodeConstants.ProjectileCenter}, Vector2.Zero,\n");
            builder.Append($"{Indent4}\tModContent.ProjectileType<{ExportClassName}>(), {damage}, {knockback},\n");
            builder.Append($"{Indent4}\tProjectile.owner, {start}, {end}, {duration});\n");
            builder.Append($"{Indent3}}}\n");
            return builder.ToString();
        }

        /// <summary>A number for a generated comment ("160", "0.5"), not a C# literal.</summary>
        private static string CommentNumber(float value) => value.ToString("0.##", CultureInfo.InvariantCulture);

        /// <summary>
        /// <see cref="MotionPipeline.StrikeDamage"/> in generated code (as Splash Burst): the held damage only when the enemy
        /// hold's fields exist (Stick to enemy in the file).
        /// </summary>
        private string StrikeDamageCode()
        {
            string damage = GeneratedCodeConstants.ProjectileDamage;
            return GeneratedState != null && GeneratedState.TryGetName(MotionPipeline.EnemyHold, MotionPipeline.HeldDamageSlot, out string heldDamage)
                ? $"({damage} > 0 ? {damage} : {heldDamage})"
                : damage;
        }

        // ---------------------------------------------------------------- config menu

        /// <summary>Without a popup host (no workshop around it): the controls, and the sprite as text only.</summary>
        public override void BuildConfigSection(StackPanel section) => BuildSection(section, null);

        public override void BuildConfigSection(StackPanel section, IPopupHost popupHost) => BuildSection(section, popupHost);

        /// <summary>
        /// The standard control of each visible setting (ParameterControls, so automated ones are greyed out), with the
        /// sprite's note and buttons after the edge width. "Deals damage" shows or hides the percents: the section is then
        /// rebuilt after the UI update (as SoundBlock does), never while the checkbox's own event runs.
        /// </summary>
        private void BuildSection(StackPanel section, IPopupHost popupHost)
        {
            section.Clear();
            bool first = true;
            foreach (Parameter parameter in Declared)
            {
                if (parameter == SpriteParameter)
                {
                    section.InsertSpace(ParameterEditor.ControlGap);
                    BuildSpriteRows(section, popupHost);
                    continue;
                }
                if (!Settings.IsVisible(parameter))
                    continue;

                UIElement control = ParameterControls.Create(parameter, Settings, changed =>
                {
                    if (changed == DealsDamageParameter)
                        Rebuild(section, popupHost);
                }, popupHost);
                if (control == null)
                    continue;

                if (!first)
                    section.InsertSpace(ParameterEditor.ControlGap);
                section.InsertChild(control);
                first = false;
            }
        }

        private void Rebuild(StackPanel section, IPopupHost popupHost) => DeferredUIActions.Enqueue(() =>
        {
            BuildSection(section, popupHost);
            section.Activate();
            section.Recalculate();
        });

        /// <summary>"Sprite: ..." and, in the workshop, "Choose sprite..." / "Use built-in ring" (the latter once one is chosen).</summary>
        private void BuildSpriteRows(StackPanel section, IPopupHost popupHost)
        {
            section.InsertChild(UIFactory.WrappedText(SpriteNote, ParameterEditor.NoteTextScale));
            if (popupHost == null)
            {
                section.InsertChild(UIFactory.WrappedText(NoHostNote, ParameterEditor.NoteTextScale));
                return;
            }

            Row buttons = new Row(ButtonGap);
            LabeledButton choose = new LabeledButton(ChooseSpriteText, ButtonWidthFor(ChooseSpriteText), ButtonHeight, ButtonTextScale);
            choose.OnLeftClick += (evt, element) => SpriteChoice.Open(popupHost, PickerTitle, Sprite?.TexturePath, (path, cut) =>
            {
                Sprite = new ProjectileSprite(path, cut, WorkshopValues.DefaultSpriteFacing, ProjectileSprite.FrameCenter);
                Rebuild(section, popupHost);
            });
            buttons.InsertChild(choose);

            if (Sprite != null)
            {
                LabeledButton builtIn = new LabeledButton(BuiltInRingText, ButtonWidthFor(BuiltInRingText), ButtonHeight, ButtonTextScale);
                builtIn.OnLeftClick += (evt, element) =>
                {
                    Sprite = null;
                    Rebuild(section, popupHost);
                };
                buttons.InsertChild(builtIn);
            }
            section.InsertChild(buttons);
        }

        /// <summary>A button wide enough for its text, never narrower than the design width (ui-text-fit).</summary>
        private static float ButtonWidthFor(string text) => Math.Max(ButtonWidth, LabeledButton.WidthFor(text, ButtonTextScale));

        private string SpriteNote
        {
            get
            {
                if (Sprite == null)
                    return BuiltInRingNote;
                if (ReadableSprite == null)
                    return string.Format(UnreadableNoteFormat, Sprite.FileName);
                return string.Format(SpriteNoteFormat, Sprite.FileName, Sprite.Cut?.FrameCount ?? 1);
            }
        }
    }
}
