using Microsoft.Xna.Framework.Graphics;
using System;
using System.Linq;
using System.Text;
using Terraria.GameContent.UI.Elements;
using Terraria.ModLoader.UI.Elements;
using Terraria.UI;
using ZensLiveWorkshop.Content.ActionBlocks;
using ZensLiveWorkshop.Content.Workshop;

namespace ZensLiveWorkshop.Content.UI.BlockPicker
{
    /// <summary>
    /// All the registered ActionBlocks as buttons, in a vertical, scrollable, multi-column grid that fills this element.
    /// This is the selector used when adding blocks to the timeline. The caller sizes this element.
    /// </summary>
    internal class ActionBlockPicker : UIElement
    {
        /// <summary>Same scrollbar width as the other scrollable lists (ClassSelectionWindow).</summary>
        private const float ScrollbarWidth = 15f;
        private const float ScrollbarGap = 5f;
        /// <summary>Extra space between two buttons' borders.</summary>
        private const float ButtonGap = 4f;

        /// <summary>Space between grid cells. Each button draws its border <see cref="ActionBlockButton.BorderInflate"/> px outside itself.</summary>
        private const float GridSpacing = (2f * ActionBlockButton.BorderInflate) + ButtonGap;

        private readonly UIGrid _grid;
        private readonly UIScrollbar _scrollbar;

        public event Action<ActionBlock> BlockPicked;

        /// <summary>Extra width so float rounding never makes the grid wrap one column early.</summary>
        private const float ColumnFitSlack = 1f;

        /// <summary>Smallest picker width that fits <paramref name="columns"/> button columns plus the scrollbar.</summary>
        public static float WidthForColumns(int columns)
        {
            return (columns * ActionBlockButton.ButtonSize)
                + ((columns - 1) * GridSpacing)
                + (2f * ActionBlockButton.BorderInflate)
                + ScrollbarGap + ScrollbarWidth
                + ColumnFitSlack;
        }

        public ActionBlockPicker()
        {
            _grid = new ScrollRefreshingGrid();
            _grid.Width.Set(-(ScrollbarWidth + ScrollbarGap), 1f);
            _grid.Height.Set(0f, 1f);
            _grid.ListPadding = GridSpacing;
            // Keeps the button borders (drawn outside each button) inside the grid's clipping area.
            _grid.SetPadding(ActionBlockButton.BorderInflate);
            base.Append(_grid);

            _scrollbar = new UIScrollbar();
            _scrollbar.HAlign = 1f;
            _scrollbar.Width.Set(ScrollbarWidth, 0f);
            _scrollbar.Height.Set(0f, 1f);
            base.Append(_scrollbar);

            _grid.SetScrollbar(_scrollbar);
        }

        public void PopulateButtons()
        {
            _grid.Clear();

            StringBuilder logBuilder = new StringBuilder();
            var templates = ActionBlockLoader.GetTemplates().ToList();

            logBuilder.AppendLine($"[Picker Log] Found {templates.Count} templates in Loader.");

            foreach (var block in templates)
            {
                ActionBlockButton actionBlockButton = new ActionBlockButton(block.Type);

                actionBlockButton.BlockSelected += (clonedBlock) =>
                {
                    BlockPicked?.Invoke(clonedBlock);
                };

                _grid.Add(actionBlockButton);

                logBuilder.AppendLine($"-> Built Button for: {block.BlockName} (Type ID: {block.Type})");
            }

            WorkshopValues.TempLog2 = logBuilder.ToString();

            Recalculate();
        }

        /// <summary>
        /// UIGrid (tModLoader) moves its inner list to the scrollbar position in DrawSelf and sets item positions at the
        /// end of RecalculateChildren, but never re-lays itself out afterwards, so both only show up on the next
        /// Recalculate. Recalculating after base.DrawSelf applies them in the same frame.
        /// UNVERIFIED: assumed to be equivalent to what vanilla UIList does in its own DrawSelf.
        /// </summary>
        private class ScrollRefreshingGrid : UIGrid
        {
            protected override void DrawSelf(SpriteBatch spriteBatch)
            {
                base.DrawSelf(spriteBatch);
                Recalculate();
            }
        }
    }
}
