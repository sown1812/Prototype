using System.Collections.Generic;

namespace Game.Logic.Tft
{
    /// <summary>Một tộc/hệ trên sân: số tướng khác nhau đang có và mốc đã đạt.</summary>
    public readonly struct TraitStatus
    {
        public TraitDef Trait { get; }
        public int Count { get; }
        /// <summary>0 = chưa kích hoạt.</summary>
        public int ActiveThreshold { get; }
        /// <summary>Mốc kế tiếp để hiện "3/4"; 0 khi đã đạt mốc cao nhất.</summary>
        public int NextThreshold { get; }
        public bool IsActive => ActiveThreshold > 0;

        public TraitStatus(TraitDef trait, int count)
        {
            Trait = trait;
            Count = count;
            ActiveThreshold = trait.ActiveThreshold(count);
            int next = 0;
            foreach (int t in trait.Thresholds) if (t > count) { next = t; break; }
            NextThreshold = next;
        }

        public override string ToString() => $"{Trait.Id} {Count}/{(NextThreshold > 0 ? NextThreshold : ActiveThreshold)}";
    }

    public static class TraitCounter
    {
        /// <summary>Tộc/hệ của các tướng trên sân người chơi (hàng chờ không tính).</summary>
        public static List<TraitStatus> Count(TftPlayer player, TftCatalog catalog = null)
        {
            var defs = new List<ChampionDef>();
            foreach (var c in player.Board.Values) defs.Add(c.Def);
            return Count(defs, catalog);
        }

        /// <summary>
        /// Mỗi tướng chỉ tính một lần dù có nhiều bản. Kết quả: đang kích hoạt trước, rồi theo số lượng giảm dần,
        /// rồi theo thứ tự trong catalog. Chỉ trả tộc/hệ có ít nhất 1 tướng.
        /// </summary>
        public static List<TraitStatus> Count(IEnumerable<ChampionDef> champions, TftCatalog catalog = null)
        {
            catalog = catalog ?? TftCatalog.Default;
            var seen = new HashSet<string>();
            var counts = new Dictionary<string, int>();
            foreach (var d in champions)
            {
                if (d == null || !seen.Add(d.Id)) continue;
                foreach (var t in d.TraitIds) counts[t] = (counts.TryGetValue(t, out int n) ? n : 0) + 1;
            }

            var result = new List<TraitStatus>();
            var order = new Dictionary<string, int>();
            for (int i = 0; i < catalog.Traits.Count; i++)
            {
                var t = catalog.Traits[i];
                order[t.Id] = i;
                if (counts.TryGetValue(t.Id, out int n)) result.Add(new TraitStatus(t, n));
            }
            result.Sort((a, b) =>
            {
                if (a.IsActive != b.IsActive) return a.IsActive ? -1 : 1;
                if (a.Count != b.Count) return b.Count - a.Count;
                return order[a.Trait.Id] - order[b.Trait.Id];
            });
            return result;
        }
    }
}
