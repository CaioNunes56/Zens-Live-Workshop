using System;
using System.Collections.Generic;
using System.Text;
using Terraria.GameContent.UI.Elements;
using Terraria.UI;
using ZensLiveWorkshop.Content.Parameters;
using ZensLiveWorkshop.Content.UI.Components.Layout;

namespace ZensLiveWorkshop.Content.UI.Components
{
    /// <summary>
    /// Fills a StackPanel with one control per visible parameter of a <see cref="ParameterSet"/>, in declaration order
    /// (<see cref="ParameterControls"/>), with the selected option's description under each option toggle. When a change
    /// shows or hides parameters (<see cref="Parameter.VisibleWhen"/>) or changes a description, the panel is rebuilt
    /// after the UI update (DeferredUIActions), so a control is never removed while its own event runs.
    /// The editor owns the whole panel: put other controls in a separate one.
    /// </summary>
    internal sealed class ParameterEditor
    {
        /// <summary>Extra space between two stacked value controls (sliders, checkboxes).</summary>
        public const float ControlGap = 6f;
        public const float NoteTextScale = 0.85f;

        private const float NoOptionsTextScale = 0.8f;
        private const string NoOptionsText = "No options";

        private enum ControlKind
        {
            Value,
            Option,
            Dial,
        }

        private readonly StackPanel _panel;
        private readonly ParameterSet _values;
        private readonly float _optionGap;
        /// <summary>The parameters this editor shows, in order: all of the set's, or the subset it was given.</summary>
        private readonly IReadOnlyList<Parameter> _shown;
        private readonly IPopupHost _popupHost;
        private readonly bool _fillWidth;
        private string _layout;
        private bool _rebuildPending;

        /// <summary>Raised after the user changed a value through one of the controls (not for changes made from code).</summary>
        public event Action<Parameter> UserChanged;

        /// <param name="optionGap">Space below an option toggle (and its description) before the next control.</param>
        /// <param name="only">Show only these parameters of the set, in this order (e.g. one group of the Stats panel); null = all.</param>
        /// <param name="popupHost">Lets dropdown options open their list (ParameterControls); null = they show as buttons.</param>
        /// <param name="fillWidth">Sliders fill the panel's width instead of their default width.</param>
        public ParameterEditor(StackPanel panel, ParameterSet values, float optionGap = 0f, IReadOnlyList<Parameter> only = null,
            IPopupHost popupHost = null, bool fillWidth = false)
        {
            _panel = panel;
            _values = values;
            _optionGap = optionGap;
            _shown = only ?? values.Parameters;
            _popupHost = popupHost;
            _fillWidth = fillWidth;
            Build();
        }

        private void Build()
        {
            _layout = CurrentLayout();
            ControlKind? previous = null;

            foreach (Parameter parameter in _shown)
            {
                if (!_values.IsVisible(parameter))
                    continue;

                UIElement control = ParameterControls.Create(parameter, _values, OnUserChanged, _popupHost);
                if (control == null)
                    continue;
                if (_fillWidth && control is LinearSlider)
                    control.WithWidth(Dim.Fill());

                ControlKind kind = KindOf(parameter);
                float gap = kind == ControlKind.Dial ? ParameterControls.DialLabelSpace
                    : previous == null ? 0f
                    : previous == ControlKind.Option ? _optionGap
                    : ControlGap;
                if (gap > 0f)
                    _panel.InsertSpace(gap);

                _panel.InsertChild(control);
                if (parameter is IOptionParameter option && option.DescriptionIn(_values) is string description)
                    _panel.InsertChild(UIFactory.WrappedText(description, NoteTextScale));

                previous = kind;
            }

            if (previous == null)
                _panel.InsertChild(new UIText(NoOptionsText, NoOptionsTextScale));
        }

        private void OnUserChanged(Parameter parameter)
        {
            UserChanged?.Invoke(parameter);

            if (_rebuildPending || CurrentLayout() == _layout)
                return;

            _rebuildPending = true;
            DeferredUIActions.Enqueue(Rebuild);
        }

        private void Rebuild()
        {
            _rebuildPending = false;
            _panel.Clear();
            Build();
            _panel.Activate();
            _panel.Recalculate();
        }

        /// <summary>What decides the panel's controls: which parameters are visible and the description lines shown.</summary>
        private string CurrentLayout()
        {
            StringBuilder layout = new StringBuilder();
            foreach (Parameter parameter in _shown)
            {
                if (!_values.IsVisible(parameter))
                    continue;

                layout.Append(parameter.Key).Append('|');
                if (parameter is IOptionParameter option)
                    layout.Append(option.DescriptionIn(_values)).Append('|');
            }
            return layout.ToString();
        }

        private static ControlKind KindOf(Parameter parameter) => parameter switch
        {
            IOptionParameter => ControlKind.Option,
            DirectionParameter => ControlKind.Dial,
            _ => ControlKind.Value,
        };
    }
}
