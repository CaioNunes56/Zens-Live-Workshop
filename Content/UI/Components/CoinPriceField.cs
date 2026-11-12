using System;
using Microsoft.Xna.Framework;
using Terraria.GameContent.UI.Elements;
using Terraria.UI;
using ZensLiveWorkshop.Content.UI.Components.Layout;
using ZensLiveWorkshop.Content.Workshop;

namespace ZensLiveWorkshop.Content.UI.Components
{
    /// <summary>
    /// A price typed as coins: the label on one line, then four small <see cref="NumberField"/>s (platinum, gold, silver,
    /// copper, 0-99 each, their letters in the coin colours). The value is the whole price in copper
    /// (<see cref="CoinPrice"/>); <see cref="ValueChanged"/> is raised when a commit in any box changed it. The standard
    /// control of an IntParameter declared with <c>Control = IntControl.Coins</c> (ParameterControls).
    /// </summary>
    internal class CoinPriceField : UIElement
    {
        private const float LabelLineHeight = 22f;
        private const float TextScale = 0.9f;
        /// <summary>Room for a coin's letter left of its box. The box itself is sized to show two digits (NumberField, boxWidth null):
        /// a fixed 32 px box was too narrow, and UISearchBar cut all but the narrowest digits from what it showed.</summary>
        private const float CoinLetterWidth = 14f;
        private const float CoinGap = 4f;

        /// <summary>Total height: the label line and the row of boxes.</summary>
        public const float TotalHeight = LabelLineHeight + NumberField.DefaultHeight;

        // The coins' own colours, as Terraria writes coin amounts.
        private static readonly Color PlatinumColor = new Color(220, 220, 198);
        private static readonly Color GoldColor = new Color(224, 201, 92);
        private static readonly Color SilverColor = new Color(181, 192, 193);
        private static readonly Color CopperColor = new Color(246, 138, 96);

        private readonly NumberField _platinum;
        private readonly NumberField _gold;
        private readonly NumberField _silver;
        private readonly NumberField _copper;

        /// <summary>The price in copper.</summary>
        public int Value { get; private set; }

        public event Action<int> ValueChanged;

        public CoinPriceField(string label, int totalCopper)
        {
            CoinPrice price = CoinPrice.FromCopper(totalCopper);
            Value = price.TotalCopper;

            this.WithSize(Dim.Fill(), Dim.Px(TotalHeight));

            UIText labelText = new UIText(label, TextScale);

            _platinum = CreateCoinField("p", price.Platinum, PlatinumColor);
            _gold = CreateCoinField("g", price.Gold, GoldColor);
            _silver = CreateCoinField("s", price.Silver, SilverColor);
            _copper = CreateCoinField("c", price.Copper, CopperColor);

            Row coins = new Row(CoinGap).WithTop(Dim.Px(LabelLineHeight));
            coins.InsertChild(_platinum);
            coins.InsertChild(_gold);
            coins.InsertChild(_silver);
            coins.InsertChild(_copper);

            Append(labelText);
            Append(coins);
        }

        private NumberField CreateCoinField(string letter, int count, Color color)
        {
            NumberField field = new NumberField(letter, count, 0, CoinPrice.MaxCoinsPerKind, boxWidth: null);
            field.WithWidth(Dim.Px(CoinLetterWidth + field.BoxWidth));
            field.LabelColor = color;
            field.ValueChanged += _ => Recombine();
            return field;
        }

        private void Recombine()
        {
            int total = new CoinPrice(_platinum.Value, _gold.Value, _silver.Value, _copper.Value).TotalCopper;
            if (total == Value)
                return;

            Value = total;
            ValueChanged?.Invoke(Value);
        }
    }
}
