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
    internal class ActionBlockConfigMenu : UIElement, ICancellable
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

        private const string WhenHeader = "When";
        private const string GraphWiringText = "Runs when the node wired into it in the graph view runs";
        /// <summary>Width of one option of the "runs on" event choice (up to 4 events side by side).</summary>
        private const float EventOptionWidth = 96f;
        private const float EventToggleHeight = 30f;
        /// <summary>Fixed height of the timing area, so switching events doesn't move the rest of the menu: room for two sliders.</summary>
        private const float TimingAreaHeight = (2f * (LinearSlider.TotalHeight + SliderGap)) + SliderGap;
        private static readonly Color HintColor = Color.Orange;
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

        private readonly BlockConfigRequest _request;
        private readonly ActionBlock _draft;
        private readonly TimedActionBlock _timedDraft;
        private StackPanel _timingArea;
        private readonly List<ColorSwatch> _swatches = new List<ColorSwatch>();
        private LinearSlider _startSlider;
        private LinearSlider _endSlider;

        public event Action Confirmed;

        public event Action Cancelled;

        /// <summary>Same as the Cancel button (Escape in the arena, <see cref="ICancellable"/>).</summary>
        public void Cancel() => Cancelled?.Invoke();

        /// <param name="request">The drafts to edit: the block, and the event and trigger limit of the link that runs it.</param>
        /// <param name="popupHost">Lets the block's options open popups larger than this menu (e.g. the sprite picker).</param>
        public ActionBlockConfigMenu(BlockConfigRequest request, IPopupHost popupHost)
        {
            _request = request;
            ActionBlock draft = request.Draft;
            _draft = draft;
            _timedDraft = draft as TimedActionBlock;

            this.WithSize(Dim.Px(MenuWidth), Dim.Px(MenuHeight));

            UIPanel background = UIFactory.Create<UIPanel>(Dim.Fill(), Dim.Fill());

            StackPanel layout = new StackPanel().WithSize(Dim.Fill(), Dim.Fill());

            layout.InsertChild(new UIText(draft.BlockName, TitleTextScale, large: true));
            layout.InsertChild(WrappedText(draft.InfoTag));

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

        /// <summary>
        /// "When": the event the action runs on (only offered when the block supports more than one), and below it
        /// the timing for that event, rebuilt when the event changes: start/end sliders on the timeline, otherwise the
        /// event's explanation and, for repeating events, the trigger limit.
        /// </summary>
        private void BuildTimingSection(StackPanel layout)
        {
            layout.InsertChild(new UIText(WhenHeader, HeaderTextScale));

            if (_request.RunsFromGraphWiring)
            {
                layout.InsertChild(WrappedText(GraphWiringText));
                return;
            }

            IReadOnlyList<GraphEventType> events = _draft.SupportedEvents;
            if (events.Count > 1)
            {
                List<string> labels = new List<string>();
                foreach (GraphEventType eventType in events)
                {
                    labels.Add(GraphEventInfo.DisplayName(eventType));
                }

                OptionToggle eventToggle = new OptionToggle(labels, IndexOf(events, _request.EventDraft), EventOptionWidth, EventToggleHeight);
                eventToggle.SelectionChanged += index =>
                {
                    _request.EventDraft = events[index];
                    RebuildTimingArea();
                };
                layout.InsertChild(eventToggle);
                layout.InsertSpace(SliderGap);
            }

            _timingArea = new StackPanel().WithSize(Dim.Fill(), Dim.Px(TimingAreaHeight));
            layout.InsertChild(_timingArea);
            BuildTimingArea(_timingArea);
        }

        private void RebuildTimingArea()
        {
            _timingArea.Clear();
            BuildTimingArea(_timingArea);
            _timingArea.Activate();
            _timingArea.Recalculate();
        }

        private void BuildTimingArea(StackPanel area)
        {
            GraphEventType eventType = _request.EventDraft;
            if (eventType != GraphEventType.Spawn)
            {
                area.InsertChild(WrappedText(GraphEventInfo.Description(eventType)));
                if (!GraphEventInfo.IsSimulatedInPreviewer(eventType))
                {
                    UIText hint = WrappedText(GraphEventInfo.NotSimulatedHint);
                    hint.TextColor = HintColor;
                    area.InsertChild(hint);
                }
                if (GraphEventInfo.CanRepeat(eventType))
                {
                    area.InsertSpace(SliderGap);
                    area.InsertChild(BuildTriggerLimitRow(_request.LimitDraft));
                }
                return;
            }

            BuildTimelineSliders(area);
        }

        /// <summary>
        /// A description line that wraps inside the menu's width instead of running past its edge (a plain UIText never
        /// wraps: the On hit NPC description was cut off). Full width, so the wrap width is the menu's inner width; the
        /// StackPanel stacks it by its wrapped height, as FlowNodeConfigMenu's explanation.
        /// </summary>
        private static UIText WrappedText(string text)
        {
            UIText wrapped = new UIText(text, DescriptionTextScale).WithWidth(Dim.Fill());
            wrapped.IsWrapped = true;
            return wrapped;
        }

        private static int IndexOf(IReadOnlyList<GraphEventType> events, GraphEventType eventType)
        {
            for (int i = 0; i < events.Count; i++)
            {
                if (events[i] == eventType)
                    return i;
            }
            return 0;
        }

        private void BuildTimelineSliders(StackPanel layout)
        {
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
        /// (0 = unlimited) and, next to it, whether the projectile despawns on the last one. The standard controls of
        /// its two parameters, side by side; both write straight into the limit draft, like the block's own options.
        /// </summary>
        private static Row BuildTriggerLimitRow(TriggerLimit limitDraft)
        {
            Row row = new Row(TriggerRowGap);

            row.InsertChild(ParameterControls.Create(TriggerLimit.MaxTriggersParameter, limitDraft.Settings));

            // Centered on the slider's bar (the slider's label line sits above the bar). Row only sets Left/Width.
            float barCenter = LinearSlider.LabelLineHeight + LinearSlider.KnobOverhang + (LinearSlider.BarHeight / 2f);
            UIElement despawnCheckbox = ParameterControls.Create(TriggerLimit.DespawnParameter, limitDraft.Settings)
                .WithTop(Dim.Px(barCenter - (Checkbox.DefaultHeight / 2f)));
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
