using System;

namespace ZensLiveWorkshop.Content.Workshop
{
    /// <summary>
    /// A price in Terraria coins: an amount of copper split into platinum, gold, silver and copper (100 of each coin make
    /// one of the next). The Stats panel's sell price is stored as copper; the in-world weapon and the generated item both
    /// pass the four parts to <c>Item.sellPrice(platinum, gold, silver, copper)</c>, so they get the same Item.value.
    /// </summary>
    public readonly struct CoinPrice
    {
        /// <summary>Coins of one kind that make one of the next kind.</summary>
        public const int CoinsPerNextCoin = 100;
        /// <summary>Largest count of one coin kind the price fields take (two digits each).</summary>
        public const int MaxCoinsPerKind = CoinsPerNextCoin - 1;
        /// <summary>99 platinum 99 gold 99 silver 99 copper. Item.sellPrice multiplies by 5: still far below int.MaxValue.</summary>
        public const int MaxCopper = MaxCoinsPerKind * (CoinsPerNextCoin * CoinsPerNextCoin * CoinsPerNextCoin)
            + MaxCoinsPerKind * (CoinsPerNextCoin * CoinsPerNextCoin)
            + MaxCoinsPerKind * CoinsPerNextCoin
            + MaxCoinsPerKind;

        public int Platinum { get; }

        public int Gold { get; }

        public int Silver { get; }

        public int Copper { get; }

        public CoinPrice(int platinum, int gold, int silver, int copper)
        {
            Platinum = platinum;
            Gold = gold;
            Silver = silver;
            Copper = copper;
        }

        /// <summary>Splits an amount of copper (clamped to [0, <see cref="MaxCopper"/>]) into coins.</summary>
        public static CoinPrice FromCopper(int totalCopper)
        {
            int left = Math.Clamp(totalCopper, 0, MaxCopper);
            int copper = left % CoinsPerNextCoin;
            left /= CoinsPerNextCoin;
            int silver = left % CoinsPerNextCoin;
            left /= CoinsPerNextCoin;
            int gold = left % CoinsPerNextCoin;
            left /= CoinsPerNextCoin;
            return new CoinPrice(left, gold, silver, copper);
        }

        /// <summary>The whole price in copper.</summary>
        public int TotalCopper => ((((Platinum * CoinsPerNextCoin) + Gold) * CoinsPerNextCoin) + Silver) * CoinsPerNextCoin + Copper;
    }
}
