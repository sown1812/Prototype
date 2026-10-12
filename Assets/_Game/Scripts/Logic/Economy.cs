namespace Game.Logic
{
    /// <summary>
    /// Số liệu kinh tế một ván. Mặc định = GameRules; công cụ cân bằng (Tools/Balance) thay số để thử nghiệm.
    /// </summary>
    public sealed class Economy
    {
        public int UnitCost { get; set; } = GameRules.UnitCost;
        public int SellValue { get; set; } = GameRules.SellValue;
        public int RerollCost { get; set; } = GameRules.RerollCost;
        public int FoodCost { get; set; } = GameRules.FoodCost;
        public int GoldPerRound { get; set; } = GameRules.GoldPerRound;
        /// <summary>Máu mất khi thua ở vòng 1-2, 3-4, 5+.</summary>
        public int[] LossDamage { get; set; } = { 1, 2, 3 };

        public int LossDamageForRound(int round)
        {
            if (LossDamage == null || LossDamage.Length == 0) return GameRules.LossDamageForRound(round);
            int i = round <= 2 ? 0 : round <= 4 ? 1 : 2;
            return LossDamage[i < LossDamage.Length ? i : LossDamage.Length - 1];
        }
    }
}
