using System;
using Terraria.GameContent.UI.Elements;
using Terraria.UI;
using ZensLiveWorkshop.Content.Behavior;
using ZensLiveWorkshop.Content.UI.Components;
using ZensLiveWorkshop.Content.UI.Components.Layout;

namespace ZensLiveWorkshop.Content.UI.GraphView
{
    /// <summary>
    /// Settings of one flow node (Delay: how long; Branch: which condition and its number), shown as a popup. It edits a
    /// copy (FlowNode.CloneSettings) with the controls built from the node's parameters (ParameterEditor); Confirm copies
    /// the values back into the node, Cancel drops them.
    /// </summary>
    internal class FlowNodeConfigMenu : UIElement
    {
        private const float MenuWidth = 440f;
        private const float MenuHeight = 300f;
        private const float TitleTextScale = 0.6f;
        private const float TextScale = 0.85f;
        private const float SectionGap = 10f;
        private const float ButtonWidth = 140f;
        private const float ButtonHeight = 36f;
        private const float ButtonTextScale = 0.9f;
        private const float ButtonRowGap = 10f;

        private readonly FlowNode _node;
        private readonly FlowNode _draft;
        private readonly UIText _explanation;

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

            // Fills the space down to the buttons, so a condition change never moves them.
            StackPanel settings = new StackPanel().WithWidth(Dim.Fill());
            layout.InsertFillingChild(settings);
            ParameterEditor editor = new ParameterEditor(settings, _draft.Settings, optionGap: SectionGap);
            editor.UserChanged += parameter => _explanation.SetText(FlowNodeText.Explain(_draft));

            layout.InsertChild(BuildButtonRow());

            background.Append(layout);
            Append(background);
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
