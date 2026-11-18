using Microsoft.Xna.Framework;
using System;
using System.Collections.Generic;
using Terraria.GameContent.UI.Elements;
using Terraria.UI;
using ZensLiveWorkshop.Content.ActionBlocks;
using ZensLiveWorkshop.Content.UI.Components;
using ZensLiveWorkshop.Content.UI.Components.Layout;
using ZensLiveWorkshop.Content.UI.CustomStyles;
using ZensLiveWorkshop.Content.Workshop;
using ZensLiveWorkshop.Content.Behavior;
using ZensLiveWorkshop.Content.CodeGeneration;
using ZensLiveWorkshop.Content.Parameters;
using System.Globalization;

namespace ZensLiveWorkshop.Content.UI.BlockConfig
{
    /// <summary>
    /// Configuration menu for one action block, shown as a modal popup. It edits the block it is given (a draft copy):
    /// name, description, timing (built here for every block), the block's own options
    /// (<see cref="ActionBlock.BuildConfigSection"/>) and its preview colour. Raises <see cref="Confirmed"/> or <see cref="Cancelled"/>.
    /// </summary>
    internal class ActionBlockConfigMenu : UIElement, ICancellable
    {
        /// <summary>
        /// The menu's size (2026-11-14, the user: too cramped): 480 wide, and as tall as the window allows between
        /// <see cref="MinMenuHeight"/> and <see cref="MaxMenuHeight"/> (<see cref="FitToHost"/>), 10 px from its edges.
        /// The two main sections, When (the timing area) and Options, both scroll and share the room between the fixed
        /// parts, each at least its minimum (<see cref="FitSections"/>).
        /// </summary>
        private const float MenuWidth = 480f;
        private const float MaxMenuHeight = 760f;
        /// <summary>Fixed parts (about 380 px: title, label, description, headers, colours, buttons) + both section minimums.</summary>
        private const float MinMenuHeight = 540f;
        private const float HostMargin = 10f;
        /// <summary>The When section never gets less (a slider and a half), the Options section neither.</summary>
        private const float MinTimingSectionHeight = 70f;
        private const float MinOptionsSectionHeight = 90f;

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
        /// <summary>Gap between the controls side by side in the repeat rows.</summary>
        private const float RepeatRowGap = 12f;
        /// <summary>Height and text scale of the repeat section's one-line notes (plain lines, cut to the width: ui-text-fit).</summary>
        private const float RepeatNoteHeight = 20f;
        private const float RepeatNoteScale = 0.8f;
        private static readonly Color RepeatNoteColor = new Color(200, 200, 220);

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
        /// <summary>The menu's own column (the timing area is sized from its content, then the column lays out again).</summary>
        private StackPanel _layout;
        private UIText _repeatNote;
        private UIText _repeatClampNote;
        private readonly List<ColorSwatch> _swatches = new List<ColorSwatch>();
        private LinearSlider _startSlider;
        /// <summary>Shows the bundle dropdown's list (the menu's popup host); null = no dropdown.</summary>
        private readonly IPopupHost _popupHost;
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
            _popupHost = popupHost;
            _draft = draft;
            _timedDraft = draft as TimedActionBlock;

            this.WithSize(Dim.Px(MenuWidth), Dim.Px(MaxMenuHeight));

            UIPanel background = UIFactory.Create<ArtBorderPanel>(Dim.Fill(), Dim.Fill());

            StackPanel layout = new StackPanel().WithSize(Dim.Fill(), Dim.Fill());
            _layout = layout;

            layout.InsertChild(new UIText(draft.BlockName, TitleTextScale, large: true));
            // The block's own name (empty = its block name): what the automation picker, its lanes and the hovers show.
            layout.InsertChild(ParameterControls.Create(ActionBlock.LabelParameter, draft.Settings));
            layout.InsertChild(WrappedText(draft.InfoTag));

            layout.InsertSpace(SectionGap, true);
            BuildTimingSection(layout);

            layout.InsertSpace(SectionGap, true);
            layout.InsertChild(new UIText("Options", HeaderTextScale));
            // The options take the room left in the fixed-height menu and scroll when a block has more of them (or a
            // setting shows more): never cut off at the bottom (pattern ui-text-fit.md).
            StackPanel blockSection = new StackPanel().WithWidth(Dim.Fill());
            blockSection.EnableScrolling();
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
            // Scrolls when the repeat, bundle and timed controls are taller than its share (FitSections).
            _timingArea.EnableScrolling();
            layout.InsertChild(_timingArea);
            BuildTimingArea(_timingArea);
            FitTimingArea();
        }

        private void RebuildTimingArea()
        {
            _timingArea.Clear();
            BuildTimingArea(_timingArea);
            FitTimingArea();
            _timingArea.Activate();
            // The whole menu: FitSections shares the room between When and Options again.
            Recalculate();
        }

        /// <summary>
        /// The timing area is as tall as its content, at least <see cref="TimingAreaHeight"/> (so switching events with short
        /// content doesn't move the rest): the repeat controls make it taller, and the options section below (the filling,
        /// scrolling child) gets the rest of the menu. Every child of a timeline area has a pixel height (sliders, rows,
        /// one-line notes), so <see cref="StackPanel.ContentHeight"/> is exact there.
        /// </summary>
        private void FitTimingArea()
        {
            // The menu shares the room on its next layout (FitSections, in Recalculate).
            _timingArea.Height.Set(Math.Max(TimingAreaHeight, _timingArea.ContentHeight), 0f);
        }

        /// <summary>Runtime layout: the menu as tall as its host (the popup over the window) allows, within its limits.</summary>
        private void FitToHost()
        {
            if (Parent == null)
                return;
            float room = Parent.GetInnerDimensions().Height - (2f * HostMargin);
            if (room <= 0f)
                return;
            float height = Math.Clamp(room, MinMenuHeight, MaxMenuHeight);
            if (Math.Abs(Height.Pixels - height) > 0.5f)
                Height.Set(height, 0f);
        }

        /// <summary>
        /// Runtime layout, after a layout pass: the When section gets its content's height (at least the old
        /// <see cref="TimingAreaHeight"/>, so switching events doesn't move the rest) but no more than leaves the Options
        /// section (the filling child, which gets the rest) its minimum, and never less than its own minimum; both scroll
        /// what doesn't fit. True when it changed the height (the caller lays out again).
        /// </summary>
        private bool FitSections()
        {
            if (_timingArea == null || _layout == null)
                return false;

            float inner = _layout.GetInnerDimensions().Height;
            if (inner <= 0f)
                return false;
            float others = _layout.ContentHeight - _timingArea.Height.Pixels;
            float free = inner - others;
            float wanted = Math.Max(TimingAreaHeight, _timingArea.ContentHeight);
            float allowed = Math.Max(MinTimingSectionHeight, free - MinOptionsSectionHeight);
            float height = Math.Min(wanted, allowed);
            if (Math.Abs(_timingArea.Height.Pixels - height) <= 0.5f)
                return false;
            _timingArea.Height.Set(height, 0f);
            return true;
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

        /// <summary>A description line that wraps inside the menu's width (UIFactory.WrappedText).</summary>
        private static UIText WrappedText(string text) => UIFactory.WrappedText(text, DescriptionTextScale);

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

            // The bundle (Plans/Bundles.md): joining one sets the start and repeat to the bundle's; while in it, both edit
            // the bundle (every member follows, applied on confirm by the owner).
            if (_popupHost != null)
            {
                layout.InsertChild(BuildBundleDropdown());
                layout.InsertSpace(SliderGap);
            }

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

            if (_draft.CanRepeatOnTimeline)
            {
                layout.InsertSpace(SliderGap);
                BuildRepeatSection(layout);
            }
        }

        private const string BundleLabel = "Bundle";
        private const string NoBundleText = "No bundle";
        private const string NewBundleFormat = "+ New bundle ({0})";
        private const string BundleOptionFormat = "{0} ({1} s)";
        private const float BundleDropdownMinWidth = 150f;

        /// <summary>"No bundle" / each bundle as "Name (1.50 s)" / "+ New bundle (Bundle 3)": index 0, 1..n, n + 1.</summary>
        private Dropdown BuildBundleDropdown()
        {
            BehaviorGraph graph = WorkshopValues.Behavior;
            IReadOnlyList<TimelineBundle> bundles = graph.Bundles;
            List<string> options = new List<string> { NoBundleText };
            foreach (TimelineBundle bundle in bundles)
            {
                options.Add(string.Format(BundleOptionFormat, bundle.Name, bundle.StartTime.ToString("0.00", CultureInfo.InvariantCulture)));
            }
            options.Add(string.Format(NewBundleFormat, graph.NextBundleName()));

            int selected = _request.NewBundleDraft ? options.Count - 1
                : _request.BundleDraft != null ? 1 + IndexOfBundle(bundles, _request.BundleDraft)
                : 0;
            Dropdown dropdown = new Dropdown(BundleLabel, options, selected, BundleDropdownMinWidth, _popupHost);
            dropdown.SelectionChanged += index => DeferredUIActions.Enqueue(() => PickBundle(bundles, index));
            return dropdown;
        }

        private static int IndexOfBundle(IReadOnlyList<TimelineBundle> bundles, TimelineBundle bundle)
        {
            for (int i = 0; i < bundles.Count; i++)
            {
                if (bundles[i] == bundle)
                    return i;
            }
            return -1;
        }

        /// <summary>A bundle picked: its start (a timed block keeps its length) and repeat go into the drafts, and the timing area is built again.</summary>
        private void PickBundle(IReadOnlyList<TimelineBundle> bundles, int index)
        {
            _request.NewBundleDraft = index == bundles.Count + 1;
            _request.BundleDraft = index >= 1 && index <= bundles.Count ? bundles[index - 1] : null;
            if (_request.BundleDraft != null)
            {
                _draft.StartTime = _request.BundleDraft.StartTime;
                _request.RepeatDraft.Settings.CopyFrom(_request.BundleDraft.Repeat.Settings);
            }
            RebuildTimingArea();
        }

        /// <summary>
        /// The link's timeline repeat (Plans/TimelineRepeat.md), under the start / end sliders: a "Repeats" checkbox and, when
        /// on, "Until" (it dies / N times) beside it, then "Every (seconds)" and the count side by side, and a one-line note
        /// (how many runs fit in the lifetime; for a timed block, the shortest "every" its window allows). Rebuilt when
        /// Repeats or Until change (what is shown changes); the notes follow every edit.
        /// </summary>
        private void BuildRepeatSection(StackPanel layout)
        {
            TimelineRepeat repeat = _request.RepeatDraft;
            ParameterSet values = repeat.Settings;
            _repeatNote = null;
            _repeatClampNote = null;

            Row firstRow = new Row(RepeatRowGap).WithWidth(Dim.Fill());
            UIElement repeats = ParameterControls.Create(TimelineRepeat.RepeatsParameter, values, OnRepeatChanged);
            if (repeat.Repeats)
            {
                UIElement until = ParameterControls.Create(TimelineRepeat.UntilParameter, values, OnRepeatChanged);
                // Centred on the toggle's height (Row only sets Left / Width). A Checkbox fills its parent's width by
                // default, which pushed the toggle past the row's right edge (clipped): give it exactly its label's
                // width and let the toggle take the rest of the row (it wraps its options if they don't fit).
                repeats.WithTop(Dim.Px((ParameterControls.OptionToggleHeight - Checkbox.DefaultHeight) / 2f));
                if (repeats is Checkbox box)
                    repeats.WithWidth(Dim.Px(box.FullWidth));
                firstRow.InsertChild(repeats);
                firstRow.InsertFillingChild(until);
            }
            else
            {
                firstRow.InsertChild(repeats);
            }
            layout.InsertChild(firstRow);

            if (!repeat.Repeats)
                return;

            Row secondRow = new Row(RepeatRowGap).WithWidth(Dim.Fill());
            float halfGap = RepeatRowGap / 2f;
            secondRow.InsertChild(ParameterControls.Create(TimelineRepeat.EverySecondsParameter, values, OnRepeatChanged).WithWidth(Dim.Of(-halfGap, 0.5f)));
            if (repeat.Until == RepeatUntil.Times)
                secondRow.InsertChild(ParameterControls.Create(TimelineRepeat.TimesParameter, values, OnRepeatChanged).WithWidth(Dim.Of(-halfGap, 0.5f)));
            layout.InsertChild(secondRow);

            _repeatNote = RepeatNoteLine();
            layout.InsertChild(_repeatNote);
            if (_timedDraft != null)
            {
                _repeatClampNote = RepeatNoteLine();
                layout.InsertChild(_repeatClampNote);
            }
            UpdateRepeatNotes();
        }

        private static UIText RepeatNoteLine()
        {
            UIText note = new UIText(string.Empty, RepeatNoteScale).WithSize(Dim.Fill(), Dim.Px(RepeatNoteHeight));
            note.TextColor = RepeatNoteColor;
            return note;
        }

        /// <summary>The notes are cut to the area's width, known only once laid out.</summary>
        public override void Recalculate()
        {
            FitToHost();
            base.Recalculate();
            if (FitSections())
                base.Recalculate();
            UpdateRepeatNotes();
        }

        /// <summary>Repeats / Until change what is shown: rebuild after the click (DeferredUIActions); other edits only update the notes.</summary>
        private void OnRepeatChanged(Parameter parameter)
        {
            if (parameter == TimelineRepeat.RepeatsParameter || parameter == TimelineRepeat.UntilParameter)
            {
                DeferredUIActions.Enqueue(RebuildTimingArea);
                return;
            }
            UpdateRepeatNotes();
        }

        /// <summary>
        /// "6 runs in this 3 s lifetime" (TimelineRepeat.Schedule.CycleStarts, the same rule the projectile uses), and for a
        /// timed block "Repeats its whole window: every at least 0.53 s" when the chosen "every" is shorter than that.
        /// Cut to the menu's width (TextShortener) so a line never runs past the edge.
        /// </summary>
        private void UpdateRepeatNotes()
        {
            if (_repeatNote == null || !_request.RepeatDraft.Repeats)
                return;

            int lifetimeTicks = WeaponCompiler.LifetimeTicks(WorkshopValues.Lifetime);
            int startTick = TickRule.TimelineTick(_draft.StartTime);
            int windowTicks = _timedDraft != null ? TickRule.TimelineTick(_timedDraft.StartTime + _timedDraft.Duration) - startTick : 0;
            TimelineRepeat.Schedule schedule = TimelineRepeat.ScheduleFor(_request.RepeatDraft, startTick, windowTicks);
            int runs = 0;
            foreach (int _ in schedule.CycleStarts(lifetimeTicks))
                runs++;

            float width = _timingArea.GetInnerDimensions().Width;
            string lifetime = WorkshopValues.Lifetime.ToString("0.##", CultureInfo.InvariantCulture);
            SetNote(_repeatNote, $"{runs} run{(runs == 1 ? "" : "s")} in this {lifetime} s lifetime (every {Seconds(schedule.Every)} s)", width);

            if (_repeatClampNote != null)
            {
                bool clamped = TickRule.WaitTicks(_request.RepeatDraft.EverySeconds) < TimelineRepeat.MinEveryTicks(windowTicks);
                SetNote(_repeatClampNote, clamped ? $"Repeats its whole window: every at least {Seconds(TimelineRepeat.MinEveryTicks(windowTicks))} s" : string.Empty, width);
                _repeatClampNote.TextColor = clamped ? HintColor : RepeatNoteColor;
            }
        }

        private static string Seconds(int ticks) => (ticks / (float)TickRule.TicksPerSecond).ToString("0.##", CultureInfo.InvariantCulture);

        private static void SetNote(UIText note, string text, float width) =>
            note.SetText(width > 0f ? TextShortener.Shorten(text, width, RepeatNoteScale) : text);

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
                UpdateRepeatNotes();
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
            UpdateRepeatNotes();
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
            UpdateRepeatNotes();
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
