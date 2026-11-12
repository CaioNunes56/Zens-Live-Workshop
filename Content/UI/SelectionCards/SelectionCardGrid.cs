using System;
using System.Collections.Generic;
using Terraria.GameContent.UI.Elements;
using Terraria.UI;
using ZensLiveWorkshop.Content.UI.Components;
using ZensLiveWorkshop.Content.Workshop.Categories;

namespace ZensLiveWorkshop.Content.UI.SelectionCards
{
    /// <summary>
    /// One level of the creation tree as a scrollable grid of <see cref="SelectionCard"/>s (a node's children), two per
    /// row from the top-left, one below <see cref="MinCardWidth"/>. The card width follows this element's width between
    /// <see cref="MinCardWidth"/> and <see cref="MaxCardWidth"/> (computed in <see cref="Recalculate"/>, when the width is
    /// known); rows that don't fit scroll (ScrollRefreshingGrid + UIScrollbar, ui-scroll-grid). A card click is forwarded
    /// as <see cref="Selected"/>.
    /// </summary>
    internal class SelectionCardGrid : UIElement
    {
        public const int Columns = 2;
        public const float MinCardWidth = 140f;
        public const float MaxCardWidth = 300f;
        /// <summary>Card height per unit of card width.</summary>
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

            float gridWidth = _grid.GetInnerDimensions().Width;
            float cardWidth = MathF.Floor((gridWidth - ((Columns - 1) * CardGap)) / Columns);
            if (cardWidth < MinCardWidth)
                cardWidth = Math.Min(gridWidth, MinCardWidth);   // one column
            cardWidth = Math.Clamp(cardWidth, 0f, MaxCardWidth);
            float cardHeight = MathF.Floor(cardWidth * CardAspect);

            foreach (SelectionCard card in _cards)
            {
                card.WithSize(Dim.Px(cardWidth), Dim.Px(cardHeight));
            }
            _grid.Recalculate();
        }
    }
}
