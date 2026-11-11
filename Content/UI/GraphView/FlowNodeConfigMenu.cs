using System;
using Terraria.GameContent.UI.Elements;
using Terraria.UI;
using ZensLiveWorkshop.Content.Behavior;
using ZensLiveWorkshop.Content.Behavior.Conditions;
using ZensLiveWorkshop.Content.UI.Components;
using ZensLiveWorkshop.Content.UI.Components.Layout;

namespace ZensLiveWorkshop.Content.UI.GraphView
{
    /// <summary>
    /// Settings of one flow node (Delay: how long; Branch: which condition and its number), shown as a popup. It edits a
    /// copy (FlowNode.CloneSettings) with the controls built from the node's parameters (ParameterEditor); Confirm copies
    /// the values back into the node, Cancel drops them. A node with a condition (FlowNode.ActiveCondition) gets two
    /// stacked panels: its own settings (the condition choice) on top, the selected condition's settings below, rebuilt
    /// when the choice changes.
    /// </summary>
    internal class FlowNodeConfigMenu : UIElement, ICancellable
    {
        private const float MenuWidth = 440f;
        private const float MenuHeight = 340f;
        private const float TitleTextScale = 0.6f;
        private const float TextScale = 0.85f;
        private const float SectionGap = 10f;
        private const float ButtonWidth = 140f;
        private const float ButtonHeight = 36f;
        private const float ButtonTextScale = 0.9f;
        private const float ButtonRowGap = 10f;
        /// <summary>Height of the node's own settings above a condition's: one option toggle and the gap under it.</summary>
        private const float NodeSettingsHeight = ParameterControls.OptionToggleHeight + SectionGap;

        private readonly FlowNode _node;
        private readonly FlowNode _draft;
        private readonly UIText _explanation;
        private StackPanel _conditionPanel;
        /// <summary>The condition whose settings <see cref="_conditionPanel"/> shows.</summary>
        private BehaviorCondition _shownCondition;
        private bool _conditionRebuildPending;

        public event Action Closed;

        /// <summary>Same as the Cancel button (Escape in the arena, <see cref="ICancellable"/>).</summary>
        public void Cancel() => Closed?.Invoke();

        public FlowNodeConfigMenu(FlowNode node)
        {
            _node = node;
            _draft = node.CloneSettings();

            this.WithSize(Dim.Px(MenuWidth), Dim.Px(MenuHeight));

            UIPanel background = UIFactory.Create<UIPanel>(Dim.Fill(), Dim.Fill());
            StackPanel layout = new StackPanel().WithSize(Dim.Fill(), Dim.Fill());

            layout.InsertChild(new UIText(node.DisplayName, TitleTextScale, large: true));
            _explanation = new UIText(FlowNodeText.Explain(_draft), TextScale);
            _explanation.IsWrapped = true;
            layout.InsertChild(_explanation.WithWidth(Dim.Fill()));
            layout.InsertSpace(SectionGap, true);

            // Fills the space down to the buttons, so a condition change never moves them.
            StackPanel settings = new StackPanel().WithWidth(Dim.Fill());
            layout.InsertFillingChild(settings);
            if (_draft.ActiveCondition == null)
            {
                ParameterEditor editor = new ParameterEditor(settings, _draft.Settings, optionGap: SectionGap);
                editor.UserChanged += parameter => UpdateExplanation();
            }
            else
            {
                StackPanel nodeSettings = new StackPanel().WithSize(Dim.Fill(), Dim.Px(NodeSettingsHeight));
                settings.InsertChild(nodeSettings);
                _conditionPanel = new StackPanel().WithWidth(Dim.Fill());
                settings.InsertFillingChild(_conditionPanel);

                ParameterEditor nodeEditor = new ParameterEditor(nodeSettings, _draft.Settings, optionGap: SectionGap);
                nodeEditor.UserChanged += parameter => OnNodeSettingChanged();
                BuildConditionEditor();
            }

            layout.InsertChild(BuildButtonRow());

            background.Append(layout);
            Append(background);
        }

        private void UpdateExplanation() => _explanation.SetText(FlowNodeText.Explain(_draft));

        private void BuildConditionEditor()
        {
            _shownCondition = _draft.ActiveCondition;
            ParameterEditor conditionEditor = new ParameterEditor(_conditionPanel, _shownCondition.Settings, optionGap: SectionGap);
            conditionEditor.UserChanged += parameter => UpdateExplanation();
        }

        /// <summary>
        /// After a change of the node's own settings: a different condition gets its own controls. Rebuilt after the UI
        /// update (DeferredUIActions), since the change comes from the toggle whose click is still being handled.
        /// </summary>
        private void OnNodeSettingChanged()
        {
            UpdateExplanation();
            if (_conditionRebuildPending || _draft.ActiveCondition == _shownCondition)
                return;

            _conditionRebuildPending = true;
            DeferredUIActions.Enqueue(() =>
            {
                _conditionRebuildPending = false;
                _conditionPanel.Clear();
                BuildConditionEditor();
                _conditionPanel.Activate();
                _conditionPanel.Recalculate();
            });
        }

        private Row BuildButtonRow()
        {
            Row buttons = new Row(ButtonRowGap, RowArrangement.SpreadEvenly);

            LabeledButton cancel = new LabeledButton("Cancel", ButtonWidth, ButtonHeight, ButtonTextScale);
            cancel.OnLeftClick += (evt, element) => Closed?.Invoke();

            LabeledButton confirm = new LabeledButton("Confirm", ButtonWidth, ButtonHeight, ButtonTextScale);
            confirm.OnLeftClick += (evt, element) =>
            {
                _node.CopyFrom(_draft);
                Closed?.Invoke();
            };

            buttons.InsertChild(cancel);
            buttons.InsertChild(confirm);
            return buttons;
        }
    }
}
