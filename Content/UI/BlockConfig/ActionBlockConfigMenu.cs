using Microsoft.Xna.Framework;
using System;
using System.Collections.Generic;
using Terraria.GameContent.UI.Elements;
using Terraria.UI;
using ZensLiveWorkshop.Content.ActionBlocks;
using ZensLiveWorkshop.Content.UI.Components;
using ZensLiveWorkshop.Content.UI.Components.Layout;
using ZensLiveWorkshop.Content.Workshop;
using ZensLiveWorkshop.Content.Behavior;

namespace ZensLiveWorkshop.Content.UI.BlockConfig
{
    /// <summary>
    /// Configuration menu for one action block, shown as a modal popup. It edits the block it is given (a draft copy):
    /// name, description, timing (built here for every block), the block's own options
    /// (<see cref="ActionBlock.BuildConfigSection"/>) and its preview colour. Raises <see cref="Confirmed"/> or <see cref="Cancelled"/>.
    /// </summary>
    internal class ActionBlockConfigMenu : UIElement
    {
        private const float MenuWidth = 440f;
        private const float MenuHeight = 620f;

        private const float TitleTextScale = 0.6f;
        private const float DescriptionTextScale = 0.9f;
        private const float HeaderTextScale = 0.9f;
        private const float SectionGap = 12f;
        /// <summary>Extra space between two stacked LinearSliders (added to the list padding).</summary>
        private const float SliderGap = 6f;

        /// <summary>Shortest duration a timed block can be given here, in seconds, so the end always stays after the start.</summary>
        private const float MinTimedDuration = 0.1f;

        private const string ImpactTimingText = "Runs every time the projectile hits a tile";
        private const string MaxTriggersLabel = "Max triggers (0 = unlimited)";
        private const string DespawnLabel = "Despawn after max";
        /// <summary>Gap between the max-triggers slider and the despawn checkbox.</summary>
        private const float TriggerRowGap = 12f;

        private const float SwatchSize = 24f;
        private const float SwatchGap = 8f;
        private const float ButtonWidth = 140f;
        private const float ButtonHeight = 36f;
        private const float ButtonTextScale = 0.9f;
        private const float ButtonRowGap = 10f;

        /// <summary>Preset preview colours. The first one is <see cref="ActionBlock.DefaultDisplayColor"/>.</summary>
        public static readonly Color[] Palette =
        {
            Color.Red,
            Color.Orange,
            Color.Yellow,
            Color.LimeGreen,
            Color.Cyan,
            Color.DodgerBlue,
            Color.Magenta,
            Color.White,
        };

        private readonly ActionBlock _draft;
        private readonly TimedActionBlock _timedDraft;
        private readonly TriggerLimit _limitDraft;
        private readonly List<ColorSwatch> _swatches = new List<ColorSwatch>();
        private LinearSlider _startSlider;
        private LinearSlider _endSlider;

        public event Action Confirmed;

        public event Action Cancelled;

        /// <param name="limitDraft">Trigger limit of the link that runs the block (edited in place); null = none.</param>
        /// <param name="popupHost">Lets the block's options open popups larger than this menu (e.g. the sprite picker).</param>
        public ActionBlockConfigMenu(ActionBlock draft, TriggerLimit limitDraft, IPopupHost popupHost)
        {
            _limitDraft = limitDraft;
            _draft = draft;
            _timedDraft = draft as TimedActionBlock;

            this.WithSize(Dim.Px(MenuWidth), Dim.Px(MenuHeight));

            UIPanel background = UIFactory.Create<UIPanel>(Dim.Fill(), Dim.Fill());

            StackPanel layout = new StackPanel().WithSize(Dim.Fill(), Dim.Fill());

            layout.InsertChild(new UIText(draft.BlockName, TitleTextScale, large: true));
            layout.InsertChild(new UIText(draft.InfoTag, DescriptionTextScale));

            layout.InsertSpace(SectionGap, true);
            BuildTimingSection(layout);

            layout.InsertSpace(SectionGap, true);
            layout.InsertChild(new UIText("Options", HeaderTextScale));
            StackPanel blockSection = new StackPanel().WithWidth(Dim.Fill());
            layout.InsertFillingChild(blockSection);
            draft.BuildConfigSection(blockSection, popupHost);

            layout.InsertSpace(SectionGap, true);
            BuildColorSection(layout);

            layout.InsertSpace(SectionGap);
            layout.InsertChild(BuildButtonRow());

            background.Append(layout);
            Append(background);
        }

        private void BuildTimingSection(StackPanel layout)
        {
            layout.InsertChild(new UIText("Timing", HeaderTextScale));

            // Impact blocks have no start or end: they run whenever the projectile hits a tile.
            if (_draft is ImpactActionBlock)
            {
                layout.InsertChild(new UIText(ImpactTimingText, DescriptionTextScale));
                if (_limitDraft != null)
                {
                    layout.InsertSpace(SliderGap);
                    layout.InsertChild(BuildTriggerLimitRow(_limitDraft));
                }
                return;
            }

            float start = _draft.StartTime;
            float end = _timedDraft != null ? _timedDraft.StartTime + _timedDraft.Duration : start;
            float maxTime = Math.Max(WorkshopValues.Lifetime, Math.Max(start, end));

            _startSlider = new LinearSlider(0f, 0f, 0f, maxTime, "Start (s)");
            _startSlider.Value = start;
            _startSlider.ValueChanged += OnStartChanged;
            layout.InsertChild(_startSlider);

            if (_timedDraft != null)
            {
                layout.InsertSpace(SliderGap);
                _endSlider = new LinearSlider(0f, 0f, 0f, maxTime, "End (s)");
                _endSlider.Value = end;
                _endSlider.ValueChanged += OnEndChanged;
                layout.InsertChild(_endSlider);
            }
        }

        /// <summary>
        /// The link's trigger limit (event-run actions such as impact blocks): how many times the event runs the block
        /// (0 = unlimited) and, next to it, whether the projectile despawns on the last one. Both write straight into
        /// the limit draft, like the block's own options.
        /// </summary>
        private static Row BuildTriggerLimitRow(TriggerLimit limitDraft)
        {
            Row row = new Row(TriggerRowGap);

            LinearSlider triggersSlider = new LinearSlider(0f, 0f, TriggerLimit.Unlimited, TriggerLimit.MaxLimit, MaxTriggersLabel);
            triggersSlider.Decimals = 0;
            triggersSlider.Value = limitDraft.MaxTriggers;
            triggersSlider.ValueChanged += value => limitDraft.MaxTriggers = (int)MathF.Round(value);
            row.InsertChild(triggersSlider);

            // Centered on the slider's bar (the slider's label line sits above the bar). Row only sets Left/Width.
            float barCenter = LinearSlider.LabelLineHeight + LinearSlider.KnobOverhang + (LinearSlider.BarHeight / 2f);
            Checkbox despawnCheckbox = new Checkbox(DespawnLabel, limitDraft.DespawnAfterMaxTriggers)
                .WithTop(Dim.Px(barCenter - (Checkbox.DefaultHeight / 2f)));
            despawnCheckbox.CheckedChanged += isChecked => limitDraft.DespawnAfterMaxTriggers = isChecked;
            row.InsertFillingChild(despawnCheckbox);

            return row;
        }

        private void OnStartChanged(float start)
        {
            if (_timedDraft == null)
            {
                _draft.StartTime = start;
                return;
            }

            // Keep end > start: push the end forward, and if it hits the maximum, hold the start back.
            float end = _endSlider.Value;
            if (end < start + MinTimedDuration)
            {
                end = Math.Min(start + MinTimedDuration, _endSlider.MaxValue);
                start = Math.Max(0f, end - MinTimedDuration);
                _endSlider.Value = end;
                _startSlider.Value = start;
            }

            _timedDraft.StartTime = start;
            _timedDraft.Duration = end - start;
        }

        private void OnEndChanged(float end)
        {
            float start = _timedDraft.StartTime;

            if (end < start + MinTimedDuration)
            {
                end = Math.Min(start + MinTimedDuration, _endSlider.MaxValue);
                start = Math.Max(0f, end - MinTimedDuration);
                _endSlider.Value = end;
                _startSlider.Value = start;
                _timedDraft.StartTime = start;
            }

            _timedDraft.Duration = end - start;
        }

        private void BuildColorSection(StackPanel layout)
        {
            layout.InsertChild(new UIText("Colour", HeaderTextScale));

            Row swatchRow = new Row(SwatchGap, RowArrangement.SpreadEvenly);
            foreach (Color color in Palette)
            {
                ColorSwatch swatch = new ColorSwatch(color, SwatchSize);
                swatch.Selected = color == _draft.DisplayColor;
                swatch.OnLeftClick += (evt, element) => SelectColor(swatch);

                _swatches.Add(swatch);
                swatchRow.InsertChild(swatch);
            }

            layout.InsertChild(swatchRow);
        }

        private void SelectColor(ColorSwatch selected)
        {
            _draft.DisplayColor = selected.SwatchColor;

            foreach (ColorSwatch swatch in _swatches)
            {
                swatch.Selected = swatch == selected;
            }
        }

        private Row BuildButtonRow()
        {
            Row buttons = new Row(ButtonRowGap, RowArrangement.SpreadEvenly);

            LabeledButton cancel = new LabeledButton("Cancel", ButtonWidth, ButtonHeight, ButtonTextScale);
            cancel.OnLeftClick += (evt, element) => Cancelled?.Invoke();

            LabeledButton confirm = new LabeledButton("Confirm", ButtonWidth, ButtonHeight, ButtonTextScale);
            confirm.OnLeftClick += (evt, element) => Confirmed?.Invoke();

            buttons.InsertChild(cancel);
            buttons.InsertChild(confirm);
            return buttons;
        }
    }
}
