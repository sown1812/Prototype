using System.Collections.Generic;

namespace Game.Logic
{
    /// <summary>Sinh đội hình máy, mạnh dần theo vòng: thêm quân, tier cao hơn, cộng chỉ số.</summary>
    public sealed class OpponentGenerator
    {
        private readonly IReadOnlyList<UnitDef> _pool;

        public OpponentGenerator(IReadOnlyList<UnitDef> pool)
        {
            _pool = pool ?? new List<UnitDef>();
        }

        /// <summary>Vòng 1 → 2 quân, +1 quân mỗi 2 vòng, tối đa BoardSize.</summary>
        public static int UnitCountForRound(int round)
        {
            if (round < 1) round = 1;
            int n = 2 + round / 2;
            return n > GameRules.BoardSize ? GameRules.BoardSize : n;
        }

        /// <summary>Tổng điểm chỉ số cộng thêm (mỗi điểm = +1 công hoặc +1 máu cho 1 quân).</summary>
        public static int BonusPointsForRound(int round) => round <= 1 ? 0 : (round - 1) * 2;

        /// <summary>Exp tối đa của mỗi quân máy: 0 tới vòng 3, rồi tăng 1 mỗi 2 vòng (tối đa đủ cấp 3).</summary>
        public static int MaxExpForRound(int round)
        {
            int exp = round <= 3 ? 0 : (round - 2) / 2;
            return exp > GameRules.ExpForLevel3 ? GameRules.ExpForLevel3 : exp;
        }

        public UnitInstance[] Generate(int round, IRandom random)
        {
            var board = new UnitInstance[GameRules.BoardSize];
            var candidates = ShopLogic.Candidates(_pool, GameRules.MaxTierForRound(round));
            if (candidates.Count == 0) return board;

            int count = UnitCountForRound(round);
            int maxExp = MaxExpForRound(round);
            for (int i = 0; i < count; i++)
            {
                var def = candidates[random.Next(candidates.Count)];
                int exp = maxExp > 0 ? random.Next(maxExp + 1) : 0;
                board[i] = new UnitInstance(def, def.Attack, def.Health, exp);
            }

            int bonus = BonusPointsForRound(round);
            for (int p = 0; p < bonus; p++)
            {
                var u = board[random.Next(count)];
                if (random.Next(2) == 0) u.AddBuff(1, 0);
                else u.AddBuff(0, 1);
            }
            return board;
        }
    }
}
