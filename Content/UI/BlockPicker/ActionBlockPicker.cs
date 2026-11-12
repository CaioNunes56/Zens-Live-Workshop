using System;
using Terraria.GameContent.UI.Elements;
using Terraria.UI;
using ZensLiveWorkshop.Content.ActionBlocks;
using ZensLiveWorkshop.Content.UI.Components;
using ZensLiveWorkshop.Content.UI.ControlPanels;

namespace ZensLiveWorkshop.Content.UI.BlockPicker
{
    /// <summary>
    /// The blocks of ONE group (<see cref="BlockGroup"/>) as buttons, in a vertical, scrollable, multi-column grid that
    /// fills this element: the open section of the <see cref="BlockGroupPicker"/>. The caller sizes this element; the
    /// grid only scrolls when the group has more blocks than fit.
    /// </summary>
    internal class ActionBlockPicker : UIElement
    {
        private readonly ScrollRefreshingGrid _grid;

        /// <summary>A block button was clicked: a fresh instance of its block, not added to anything yet.</summary>
        public event Action<ActionBlock> BlockPicked;

        /// <summary>Smallest picker width that fits <paramref name="columns"/> button columns plus the scrollbar.</summary>
        public static float WidthForColumns(int columns)
        {
            return (columns * ActionBlockButton.ButtonSize)
                + ((columns - 1) * BehaviourPanelLayout.PickerButtonGap)
                + BehaviourPanelLayout.ScrollbarGap + BehaviourPanelLayout.ScrollbarWidth
                + BehaviourPanelLayout.ColumnFitSlack;
        }

        public ActionBlockPicker(BlockGroup group)
        {
            _grid = UIFactory.Create<ScrollRefreshingGrid>(
                Dim.Fill(-(BehaviourPanelLayout.ScrollbarWidth + BehaviourPanelLayout.ScrollbarGap)), Dim.Fill());
            _grid.ListPadding = BehaviourPanelLayout.PickerButtonGap;
            Append(_grid);

            UIScrollbar scrollbar = UIFactory.Create<UIScrollbar>(Dim.Px(BehaviourPanelLayout.ScrollbarWidth), Dim.Fill()).WithHAlign(1f);
            Append(scrollbar);
            _grid.SetScrollbar(scrollbar);

            foreach (ActionBlock template in ActionBlockLoader.GetTemplates(group))
            {
                ActionBlockButton button = new ActionBlockButton(template.Type);
                button.BlockSelected += freshBlock => BlockPicked?.Invoke(freshBlock);
                _grid.Add(button);
            }
        }
    }
}
