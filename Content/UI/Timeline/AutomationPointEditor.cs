using System;
using Microsoft.Xna.Framework;
using Terraria.GameContent.UI.Elements;
using Terraria.UI;
using ZensLiveWorkshop.Content.Parameters;
using ZensLiveWorkshop.Content.Parameters.Automation;
using ZensLiveWorkshop.Content.UI.Components;
using ZensLiveWorkshop.Content.UI.Components.Layout;
using ZensLiveWorkshop.Content.UI.ControlPanels;
using ZensLiveWorkshop.Content.Workshop;

namespace ZensLiveWorkshop.Content.UI.Timeline
{
    /// <summary>
    /// A lane point's exact numbers (double-click a point, Plans/AutomationTracks.md): two typed boxes,
    /// <b>Time (s)</b> (clamped between the neighbouring points' times and inside the lifetime; greyed out on the first and
    /// last points, fixed at the start / end) and <b>Value</b> (clamped to the parameter's range and rounded like its
    /// control: the parameter's own normalization). Enter (or a click on the other box) applies a box at once, so the
    /// previewer follows; "Done" closes keeping the changes; Escape or a click outside (<see cref="Cancel"/>) puts the
    /// point back as it was when the popup opened. Shown anchored to the point by the window (IPopupHost.ShowPopupAt).
    /// </summary>
    internal class AutomationPointEditor : UIPanel, ICancellable
    {
        private const string TimeLabel = "Time (s)";
        private const string ValueLabel = "Value";
        private const string DoneText = "Done";
        private const string TitleFormat = "{0}, point {1}";
        private const int TimeDecimals = 2;
        /// <summary>Decimals a float parameter without its own (StoredDecimals / DisplayDecimals) is typed with.</summary>
        private const int DefaultValueDecimals = 3;

        private readonly AutomationTarget _target;
        private readonly int _index;
        private readonly float _lifetimeSeconds;
        private readonly float _originalTime;
        private readonly float _originalLevel;
        private readonly DecimalField _time;
        private readonly DecimalField _value;

        /// <summary>The popup should close (Done, Escape, a click outside). Changes are already applied, or put back on cancel.</summary>
        public event Action Closed;

        public AutomationPointEditor(AutomationTarget target, int index, float lifetimeSeconds)
        {
            _target = target;
            _index = index;
            _lifetimeSeconds = lifetimeSeconds;
            AutomationCurve curve = target.Curve;
            _originalTime = curve.TimeOf(index);
            _originalLevel = curve.LevelOf(index);

            float padding = BehaviourPanelLayout.PointEditorPadding;
            SetPadding(padding);
            float innerWidth = BehaviourPanelLayout.PointEditorWidth - (2f * padding);

            StackPanel layout = new StackPanel();
            layout.ChildGap = BehaviourPanelLayout.PointEditorGap;

            string title = string.Format(TitleFormat, target.Label, index + 1);
            UIText titleText = new UIText(TextShortener.Shorten(title, innerWidth, BehaviourPanelLayout.PointEditorTitleTextScale), BehaviourPanelLayout.PointEditorTitleTextScale);
            titleText.TextColor = Color.Gold;
            titleText.Height.Set(BehaviourPanelLayout.PointEditorTitleHeight, 0f);
            layout.InsertChild(titleText);

            Parameter parameter = target.Parameter;
            (float earliest, float latest) = TimeRange();
            _time = new DecimalField(TimeLabel, _originalTime * lifetimeSeconds, earliest, latest, TimeDecimals);
            _time.Enabled = index > 0 && index < AutomationCurve.PointCount - 1;
            _time.ValueChanged += seconds => Apply();
            layout.InsertChild(_time);

            _value = new DecimalField(ValueLabel, CurrentValue(), parameter.AutomationMin, parameter.AutomationMax, ValueDecimals(parameter));
            _value.ValueChanged += value => Apply();
            layout.InsertChild(_value);

            float doneWidth = LabeledButton.WidthFor(DoneText, BehaviourPanelLayout.PointEditorTextScale);
            // In a full-width row, so it can sit at the right (the list places its items at the left).
            UIElement doneRow = UIFactory.Create<UIElement>(Dim.Fill(), Dim.Px(BehaviourPanelLayout.PointEditorButtonHeight));
            LabeledButton done = new LabeledButton(DoneText, doneWidth, BehaviourPanelLayout.PointEditorButtonHeight, BehaviourPanelLayout.PointEditorTextScale).WithHAlign(1f);
            done.OnLeftClick += (evt, element) => Closed?.Invoke();
            doneRow.Append(done);
            layout.InsertChild(doneRow);

            float height = layout.ContentHeight;
            layout.WithSize(Dim.Fill(), Dim.Px(height));
            this.WithSize(Dim.Px(BehaviourPanelLayout.PointEditorWidth), Dim.Px(height + (2f * padding)));
            Append(layout);
        }

        /// <summary>Escape / a click outside: the point as it was when the popup opened.</summary>
        public void Cancel()
        {
            _target.Curve?.MovePoint(_index, _originalTime, _originalLevel);
            Closed?.Invoke();
        }

        /// <summary>Both boxes onto the point (MovePoint clamps the time between the neighbours), then shows what was kept.</summary>
        private void Apply()
        {
            AutomationCurve curve = _target.Curve;
            if (curve == null)
                return;

            Parameter parameter = _target.Parameter;
            float min = parameter.AutomationMin;
            float max = parameter.AutomationMax;
            float value = Convert.ToSingle(parameter.NormalizeAutomated(_value.Value));
            float level = max > min ? (value - min) / (max - min) : 0f;
            float time = _lifetimeSeconds > 0f ? _time.Value / _lifetimeSeconds : 0f;
            curve.MovePoint(_index, time, level);

            _time.SetValue(curve.TimeOf(_index) * _lifetimeSeconds);
            _value.SetValue(CurrentValue());
        }

        /// <summary>The point's value as the parameter stores it (what a projectile reads there).</summary>
        private float CurrentValue()
        {
            Parameter parameter = _target.Parameter;
            float raw = _target.Curve.PointValue(_index, parameter.AutomationMin, parameter.AutomationMax);
            return Convert.ToSingle(parameter.NormalizeAutomated(raw));
        }

        /// <summary>Seconds the point may move between: its neighbours' times (the first and last are fixed at 0 and the lifetime).</summary>
        private (float Earliest, float Latest) TimeRange()
        {
            AutomationCurve curve = _target.Curve;
            if (_index == 0)
                return (0f, 0f);
            if (_index == AutomationCurve.PointCount - 1)
                return (_lifetimeSeconds, _lifetimeSeconds);
            return (curve.TimeOf(_index - 1) * _lifetimeSeconds, curve.TimeOf(_index + 1) * _lifetimeSeconds);
        }

        private static int ValueDecimals(Parameter parameter) => parameter switch
        {
            FloatParameter number => number.StoredDecimals ?? number.DisplayDecimals ?? DefaultValueDecimals,
            _ => 0,
        };
    }
}
