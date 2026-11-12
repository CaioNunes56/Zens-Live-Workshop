using System;
using System.Collections.Generic;
using Terraria.GameContent.UI.Elements;
using Terraria.UI;
using ZensLiveWorkshop.Content.UI.Components;
using ZensLiveWorkshop.Content.Workshop.Categories;

namespace ZensLiveWorkshop.Content.UI.SelectionCards
{
    /// <summary>
    /// One level of the creation tree as a grid of <see cref="SelectionCard"/>s (a node's children) that fills the whole
    /// area: the column count is the one whose cells come closest to <see cref="CardAspect"/> (so a wide menu window gets
    /// one row of 4, the arena's left half 2 x 2), and the cards stretch to share the width and height evenly. Cards are
    /// never narrower than <see cref="MinCardWidth"/> or shorter than <see cref="MinCardHeight"/>; when they would be, rows
    /// keep that height and scroll (ScrollRefreshingGrid + UIScrollbar, ui-scroll-grid). Sizes are computed in
    /// <see cref="Recalculate"/>, when the size is known. A card click is forwarded as <see cref="Selected"/>.
    /// </summary>
    internal class SelectionCardGrid : UIElement
    {
        public const float MinCardWidth = 140f;
        public const float MinCardHeight = 140f;
        /// <summary>The card shape the column count aims for: height per unit of width.</summary>
        public const float CardAspect = 1.1f;
        /// <summary>Space between two cards, also between rows (the grid's ListPadding).</summary>
        private const float CardGap = 12f;
        /// <summary>Same scrollbar width as the other scrollable lists.</summary>
        private const float ScrollbarWidth = 15f;
        private const float ScrollbarGap = 5f;

        private readonly List<SelectionCard> _cards = new();
        private readonly ScrollRefreshingGrid _grid;

        /// <summary>A card was clicked (active cards only).</summary>
        public event Action<CreationCategory> Selected;

        public SelectionCardGrid(CreationCategory level)
        {
            _grid = UIFactory.Create<ScrollRefreshingGrid>(Dim.Fill(-(ScrollbarWidth + ScrollbarGap)), Dim.Fill());
            _grid.ListPadding = CardGap;
            Append(_grid);

            UIScrollbar scrollbar = UIFactory.Create<UIScrollbar>(Dim.Px(ScrollbarWidth), Dim.Fill()).WithHAlign(1f);
            Append(scrollbar);
            _grid.SetScrollbar(scrollbar);

            foreach (CreationCategory child in level.Children)
            {
                SelectionCard card = new SelectionCard(child);
                card.Selected += category => Selected?.Invoke(category);
                _cards.Add(card);
                _grid.Add(card);
            }
        }

        /// <summary>The cards' size depends on this element's width, which is only known after base.Recalculate (ui-dimension-timing).</summary>
        public override void Recalculate()
        {
            base.Recalculate();

            CalculatedStyle area = _grid.GetInnerDimensions();
            ChooseCardSize(_cards.Count, area.Width, area.Height, out float cardWidth, out float cardHeight);

            foreach (SelectionCard card in _cards)
            {
                card.WithSize(Dim.Px(cardWidth), Dim.Px(cardHeight));
            }
            _grid.Recalculate();
        }

        /// <summary>
        /// The card size filling <paramref name="width"/> x <paramref name="height"/> with <paramref name="count"/> cards:
        /// tries every column count whose cards are at least <see cref="MinCardWidth"/> wide and keeps the one whose cell
        /// shape is closest to <see cref="CardAspect"/> (compared as a ratio, so too wide and too tall weigh the same).
        /// Sizes are floored so the grid never wraps a row early.
        /// </summary>
        private static void ChooseCardSize(int count, float width, float height, out float cardWidth, out float cardHeight)
        {
            cardWidth = Math.Max(0f, width);
            cardHeight = Math.Max(MinCardHeight, height);
            if (count == 0 || width <= 0f)
                return;

            float bestScore = float.MaxValue;
            for (int columns = 1; columns <= count; columns++)
            {
                float w = MathF.Floor((width - ((columns - 1) * CardGap)) / columns);
                if (w < MinCardWidth && columns > 1)
                    break;

                int rows = (count + columns - 1) / columns;
                float h = Math.Max(MinCardHeight, MathF.Floor((height - ((rows - 1) * CardGap)) / rows));
                float score = MathF.Abs(MathF.Log(h / w / CardAspect));
                if (score < bestScore)
                {
                    bestScore = score;
                    cardWidth = w;
                    cardHeight = h;
                }
            }
        }
    }
}
