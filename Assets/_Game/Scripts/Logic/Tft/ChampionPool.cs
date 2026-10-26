using System.Collections.Generic;

namespace Game.Logic.Tft
{
    /// <summary>
    /// Kho tướng dùng chung cả phòng. Tướng đang bày trong cửa hàng cũng bị rút khỏi kho
    /// (trả lại khi đổi tướng), nên số bản còn lại luôn đúng với những gì người chơi có thể gặp.
    /// </summary>
    public sealed class ChampionPool
    {
        private readonly TftCatalog _catalog;
        private readonly Dictionary<string, int> _left = new Dictionary<string, int>();
        // Tướng theo giá, giữ thứ tự catalog để lần rút luôn tất định.
        private readonly List<ChampionDef>[] _byCost = new List<ChampionDef>[6];

        public ChampionPool(TftCatalog catalog)
        {
            _catalog = catalog;
            for (int c = 0; c < _byCost.Length; c++) _byCost[c] = new List<ChampionDef>();
            foreach (var d in catalog.Champions)
            {
                _left[d.Id] = TftRules.PoolSize(d.Cost);
                _byCost[d.Cost].Add(d);
            }
        }

        public int Remaining(string id) => _left.TryGetValue(id, out int n) ? n : 0;

        public int RemainingOfCost(int cost)
        {
            if (cost < 1 || cost > 5) return 0;
            int n = 0;
            foreach (var d in _byCost[cost]) n += _left[d.Id];
            return n;
        }

        public bool Take(ChampionDef def)
        {
            if (def == null || Remaining(def.Id) <= 0) return false;
            _left[def.Id]--;
            return true;
        }

        public void Return(ChampionDef def, int copies = 1)
        {
            if (def == null || copies <= 0) return;
            int max = TftRules.PoolSize(def.Cost);
            _left[def.Id] = System.Math.Min(max, Remaining(def.Id) + copies);
        }

        /// <summary>
        /// Rút một tướng cho ô cửa hàng: chọn giá theo tỉ lệ của cấp, rồi chọn tướng theo số bản còn lại.
        /// Giá đã hết bản thì lùi xuống giá thấp hơn gần nhất, rồi mới lên giá cao hơn. Kho trống hẳn thì null.
        /// </summary>
        public ChampionDef Draw(int level, IRandom random)
        {
            int roll = random.Next(100), cost = 1;
            for (int c = 1, acc = 0; c <= 5; c++)
            {
                acc += TftRules.ShopOdds(level, c);
                if (roll < acc) { cost = c; break; }
            }

            int pick = -1;
            for (int c = cost; c >= 1 && pick < 0; c--) if (RemainingOfCost(c) > 0) pick = c;
            for (int c = cost + 1; c <= 5 && pick < 0; c++) if (RemainingOfCost(c) > 0) pick = c;
            if (pick < 0) return null;

            int r = random.Next(RemainingOfCost(pick));
            foreach (var d in _byCost[pick])
            {
                r -= _left[d.Id];
                if (r < 0)
                {
                    _left[d.Id]--;
                    return d;
                }
            }
            return null;
        }

        /// <summary>Số bản một tướng chiếm theo sao: 1★ = 1, 2★ = 3, 3★ = 9.</summary>
        public static int CopiesFor(int star) => star >= 3 ? 9 : star == 2 ? 3 : 1;
    }

    /// <summary>Cấp Uid tăng dần cho mọi tướng sinh ra trong một ván.</summary>
    public sealed class UidSource
    {
        private int _next = 1;
        public int Next() => _next++;
    }
}
