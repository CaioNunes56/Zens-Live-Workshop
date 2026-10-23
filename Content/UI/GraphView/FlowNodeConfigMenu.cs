using System;
using Terraria.GameContent.UI.Elements;
using Terraria.UI;
using ZensLiveWorkshop.Content.Behavior;
using ZensLiveWorkshop.Content.UI.Components;
using ZensLiveWorkshop.Content.UI.Components.Layout;
using ZensLiveWorkshop.Content.Workshop;

namespace ZensLiveWorkshop.Content.UI.GraphView
{
    /// <summary>
    /// Settings of one flow node (Delay: how long; Branch: which condition and its number), shown as a popup. It edits a
    /// copy (FlowNode.CloneSettings); Confirm copies the values back into the node, Cancel drops them.
    /// </summary>
    internal class FlowNodeConfigMenu : UIElement
    {
        private const float MenuWidth = 440f;
        private const float MenuHeight = 300f;
        private const float TitleTextScale = 0.6f;
        private const float TextScale = 0.85f;
        private const float SectionGap = 10f;
        private const float ConditionOptionWidth = 130f;
        private const float ToggleHeight = 30f;
        /// <summary>Fixed height of the number area, so switching conditions doesn't move the buttons.</summary>
        private const float ThresholdAreaHeight = LinearSlider.TotalHeight + SectionGap;
        private const float ButtonWidth = 140f;
        private const float ButtonHeight = 36f;
        private const float ButtonTextScale = 0.9f;
        private const float ButtonRowGap = 10f;

        private const int MaxBranchTimes = 20;
        private const float MaxBranchSpeed = 30f;

        private readonly FlowNode _node;
        private readonly FlowNode _draft;
        private StackPanel _thresholdArea;
        private UIText _explanation;

        public event Action Closed;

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

            if (_draft is BranchNode branch)
            {
                OptionToggle conditionToggle = new OptionToggle(FlowNodeText.ConditionLabels, (int)branch.Condition, ConditionOptionWidth, ToggleHeight);
                conditionToggle.SelectionChanged += index =>
                {
                    branch.Condition = (BranchCondition)index;
                    branch.Threshold = Math.Clamp(branch.Threshold, MinThreshold(branch.Condition), MaxThreshold(branch.Condition));
                    RebuildThresholdArea();
                };
                layout.InsertChild(conditionToggle);
                layout.InsertSpace(SectionGap);
            }

            _thresholdArea = new StackPanel().WithSize(Dim.Fill(), Dim.Px(ThresholdAreaHeight));
            layout.InsertChild(_thresholdArea);
            BuildThresholdArea(_thresholdArea);

            layout.InsertFillingChild(new UIElement());
            layout.InsertChild(BuildButtonRow());

            background.Append(layout);
            Append(background);
        }

        private void RebuildThresholdArea()
        {
            _thresholdArea.Clear();
            BuildThresholdArea(_thresholdArea);
            _thresholdArea.Activate();
            _thresholdArea.Recalculate();
            _explanation.SetText(FlowNodeText.Explain(_draft));
        }

        private void BuildThresholdArea(StackPanel area)
        {
            LinearSlider slider;
            switch (_draft)
            {
                case DelayNode delay:
                    slider = new LinearSlider(0f, 0f, DelayNode.MinDelaySeconds, DelayNode.MaxDelaySeconds, "Delay (s)");
                    slider.Value = delay.DelaySeconds;
                    slider.ValueChanged += value =>
                    {
                        delay.DelaySeconds = value;
                        _explanation.SetText(FlowNodeText.Explain(_draft));
                    };
                    area.InsertChild(slider);
                    break;

                case BranchNode branch:
                    slider = new LinearSlider(0f, 0f, MinThreshold(branch.Condition), MaxThreshold(branch.Condition), ThresholdLabel(branch.Condition));
                    if (branch.Condition == BranchCondition.FirstTimes)
                        slider.Decimals = 0;
                    slider.Value = branch.Threshold;
                    slider.ValueChanged += value =>
                    {
                        branch.Threshold = branch.Condition == BranchCondition.FirstTimes ? MathF.Round(value) : value;
                        _explanation.SetText(FlowNodeText.Explain(_draft));
                    };
                    area.InsertChild(slider);
                    break;
            }
        }

        private static float MinThreshold(BranchCondition condition) => condition == BranchCondition.FirstTimes ? 1f : 0f;

        private static float MaxThreshold(BranchCondition condition) => condition switch
        {
            BranchCondition.FirstTimes => MaxBranchTimes,
            BranchCondition.ElapsedAtLeast => Math.Max(1f, WorkshopValues.Lifetime),
            _ => MaxBranchSpeed,
        };

        private static string ThresholdLabel(BranchCondition condition) => condition switch
        {
            BranchCondition.FirstTimes => "Times",
            BranchCondition.ElapsedAtLeast => "Seconds",
            _ => "Speed (px/tick)",
        };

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
