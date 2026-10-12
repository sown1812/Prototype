namespace Game.Logic
{
    /// <summary>Hằng số luật chơi của prototype.</summary>
    public static class GameRules
    {
        public const int BoardSize = 5;
        public const int ShopSize = 3;
        public const int UnitCost = 3;
        public const int SellValue = 1;
        public const int RerollCost = 1;
        public const int GoldPerRound = 10;
        public const int StartHp = 5;
        public const int LossDamage = 1;
        public const int WinsToVictory = 10;
        public const int MaxBattleTurns = 200;
        public const int MaxTier = 3;
        public const int MaxLevel = 3;
        public const int ExpForLevel2 = 2;
        public const int ExpForLevel3 = 5;

        /// <summary>Tier cao nhất xuất hiện trong shop ở vòng này: vòng 1-2 → 1, vòng 3-4 → 2, vòng 5+ → 3.</summary>
        public static int MaxTierForRound(int round)
        {
            if (round < 1) round = 1;
            int tier = 1 + (round - 1) / 2;
            return tier > MaxTier ? MaxTier : tier;
        }
    }
}
