using System;
using System.Collections.Generic;

namespace Game.Logic
{
    /// <summary>Bậc rank theo điểm. Id dùng làm khoá localization ("rank_" + id).</summary>
    public readonly struct RankTier
    {
        public string Id { get; }
        public int MinRating { get; }

        public RankTier(string id, int minRating)
        {
            Id = id;
            MinRating = minRating;
        }
    }

    /// <summary>
    /// MMR cho phòng nhiều người: Elo theo cặp – mỗi người được so với từng người còn lại theo hạng cuối ván
    /// (hạng cao hơn = thắng cặp, cùng hạng = hoà), K chia đều cho (n-1) cặp. Bot có điểm cố định.
    /// </summary>
    public static class Rating
    {
        public const int Start = 1000;
        public const int Bot = 1000;
        public const double K = 40;
        public const int Floor = 0;

        public static readonly IReadOnlyList<RankTier> Tiers = new[]
        {
            new RankTier("bronze", 0),
            new RankTier("silver", 900),
            new RankTier("gold", 1100),
            new RankTier("platinum", 1300),
            new RankTier("diamond", 1500),
            new RankTier("master", 1700),
        };

        /// <summary>Xác suất a xếp trên b theo Elo.</summary>
        public static double Expected(int a, int b) => 1.0 / (1.0 + Math.Pow(10, (b - a) / 400.0));

        /// <summary>Điểm mới cho từng người (cùng thứ tự đầu vào). placements: 1 = hạng nhất.</summary>
        public static int[] Update(IReadOnlyList<int> ratings, IReadOnlyList<int> placements)
        {
            if (ratings == null || placements == null || ratings.Count != placements.Count)
                throw new ArgumentException("ratings và placements phải cùng độ dài");
            int n = ratings.Count;
            var result = new int[n];
            if (n < 2)
            {
                for (int i = 0; i < n; i++) result[i] = ratings[i];
                return result;
            }
            double k = K / (n - 1);
            for (int i = 0; i < n; i++)
            {
                double delta = 0;
                for (int j = 0; j < n; j++)
                {
                    if (i == j) continue;
                    double score = placements[i] < placements[j] ? 1 : placements[i] == placements[j] ? 0.5 : 0;
                    delta += k * (score - Expected(ratings[i], ratings[j]));
                }
                int r = ratings[i] + (int)Math.Round(delta, MidpointRounding.AwayFromZero);
                result[i] = r < Floor ? Floor : r;
            }
            return result;
        }

        public static RankTier TierFor(int rating)
        {
            var tier = Tiers[0];
            foreach (var t in Tiers) if (rating >= t.MinRating) tier = t;
            return tier;
        }
    }
}
