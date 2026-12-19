using System;
using Terraria.UI;
using ZensLiveWorkshop.Content.ActionBlocks;
using ZensLiveWorkshop.Content.UI.Components;
using ZensLiveWorkshop.Content.UI.ControlPanels;

namespace ZensLiveWorkshop.Content.UI.BlockPicker
{
    /// <summary>
    /// The blocks of ONE group (<see cref="BlockGroup"/>) as buttons in a multi-column grid, under that group's header
    /// in the <see cref="BlockGroupPicker"/>. It is exactly as tall as its rows of buttons (its Height is set here, in
    /// pixels, from the group's block count), so an open group takes only the room its blocks need; it never scrolls
    /// itself: the picker's column scrolls when the open groups don't fit. The caller sets the width
    /// (<see cref="WidthForColumns"/> buttons per row).
    /// </summary>
    internal class ActionBlockPicker : UIElement
    {
        private readonly ScrollRefreshingGrid _grid;

        /// <summary>A block button was clicked: a fresh instance of its block, not added to anything yet.</summary>
        public event Action<ActionBlock> BlockPicked;

        /// <summary>Smallest grid width that fits <paramref name="columns"/> button columns.</summary>
        public static float WidthForColumns(int columns)
        {
            return (columns * ActionBlockButton.ButtonSize)
                + ((columns - 1) * BehaviourPanelLayout.PickerButtonGap)
                + BehaviourPanelLayout.ColumnFitSlack;
        }

        /// <summary>Height of <paramref name="blockCount"/> buttons wrapped into rows of <see cref="BehaviourPanelLayout.PickerColumns"/>.</summary>
        public static float HeightForBlocks(int blockCount)
        {
            int rows = Math.Max(1, (int)MathF.Ceiling(blockCount / (float)BehaviourPanelLayout.PickerColumns));
            return (rows * ActionBlockButton.ButtonSize) + ((rows - 1) * BehaviourPanelLayout.PickerButtonGap);
        }

        public ActionBlockPicker(BlockGroup group)
        {
            // No scrollbar: the grid is as tall as its rows, so it has nothing to scroll.
            _grid = UIFactory.Create<ScrollRefreshingGrid>(Dim.Fill(), Dim.Fill());
            _grid.ListPadding = BehaviourPanelLayout.PickerButtonGap;
            Append(_grid);

            int count = 0;
            foreach (ActionBlock template in ActionBlockLoader.GetTemplates(group))
            {
                ActionBlockButton button = new ActionBlockButton(template.Type);
                button.BlockSelected += freshBlock => BlockPicked?.Invoke(freshBlock);
                _grid.Add(button);
                count++;
            }

            Height.Set(HeightForBlocks(count), 0f);
        }
    }
}
