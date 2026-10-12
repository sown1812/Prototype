namespace Game.Logic
{
    /// <summary>Hằng số luật chơi của prototype.</summary>
    public static class GameRules
    {
        public const int BoardSize = 5;
        /// <summary>Số ô pet tối đa của shop (mở dần theo vòng, xem PetSlotsForRound).</summary>
        public const int ShopSize = 5;
        /// <summary>Số ô đồ ăn tối đa (xem FoodSlotsForRound).</summary>
        public const int FoodShopSize = 2;
        public const int FoodCost = 3;
        public const int UnitCost = 3;
        public const int SellValue = 1;
        public const int RerollCost = 1;
        public const int GoldPerRound = 10;
        public const int StartHp = 10;
        public const int WinsToVictory = 10;
        public const int MaxBattleTurns = 200;
        public const int MaxTier = 3;
        public const int MaxLevel = 3;
        public const int ExpForLevel2 = 2;
        public const int ExpForLevel3 = 5;

        /// <summary>Máu bị trừ khi thua, như SAP: vòng 1-2 → 1, vòng 3-4 → 2, vòng 5+ → 3.</summary>
        public static int LossDamageForRound(int round)
        {
            if (round <= 2) return 1;
            if (round <= 4) return 2;
            return 3;
        }

        /// <summary>Ô pet trong shop: 3 ô, vòng 5 → 4 ô, vòng 9 → 5 ô.</summary>
        public static int PetSlotsForRound(int round) => round >= 9 ? 5 : round >= 5 ? 4 : 3;

        /// <summary>Ô đồ ăn: 1 ô, từ vòng 3 → 2 ô.</summary>
        public static int FoodSlotsForRound(int round) => round >= 3 ? 2 : 1;

        /// <summary>Tier cao nhất xuất hiện trong shop ở vòng này: vòng 1-2 → 1, vòng 3-4 → 2, vòng 5+ → 3.</summary>
        public static int MaxTierForRound(int round)
        {
            if (round < 1) round = 1;
            int tier = 1 + (round - 1) / 2;
            return tier > MaxTier ? MaxTier : tier;
        }
    }
}
