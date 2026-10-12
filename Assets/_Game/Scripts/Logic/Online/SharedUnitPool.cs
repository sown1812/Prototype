using System.Collections.Generic;

namespace Game.Logic
{
    /// <summary>
    /// Kho quân chung của một phòng (kiểu TFT): mỗi loại có số bản giới hạn.
    /// Quân hiện trong shop của ai cũng đã bị rút khỏi kho; reroll/bán trả lại kho.
    /// </summary>
    public sealed class SharedUnitPool
    {
        private readonly List<UnitDef> _defs = new List<UnitDef>();
        private readonly Dictionary<string, int> _counts = new Dictionary<string, int>();

        /// <summary>Số bản mỗi loại theo tier (phòng 4 người).</summary>
        public static int CopiesForTier(int tier)
        {
            switch (tier)
            {
                case 1: return 15;
                case 2: return 13;
                case 3: return 11;
                case 4: return 9;
                case 5: return 7;
                default: return 5;
            }
        }

        public SharedUnitPool(IReadOnlyList<UnitDef> defs)
        {
            if (defs == null) return;
            foreach (var d in defs)
            {
                if (d == null || d.Tier < 1 || _counts.ContainsKey(d.Id)) continue;
                _defs.Add(d);
                _counts[d.Id] = CopiesForTier(d.Tier);
            }
        }

        public int Remaining(string unitId) => unitId != null && _counts.TryGetValue(unitId, out var n) ? n : 0;

        public int TotalRemaining
        {
            get
            {
                int n = 0;
                foreach (var v in _counts.Values) n += v;
                return n;
            }
        }

        /// <summary>Rút 1 quân tier ≤ maxTier, xác suất theo số bản còn lại. Null nếu hết.</summary>
        public UnitDef Draw(int maxTier, IRandom random)
        {
            int total = 0;
            foreach (var d in _defs)
                if (d.Tier <= maxTier) total += _counts[d.Id];
            if (total <= 0) return null;
            int pick = random.Next(total);
            foreach (var d in _defs)
            {
                if (d.Tier > maxTier) continue;
                pick -= _counts[d.Id];
                if (pick < 0)
                {
                    _counts[d.Id]--;
                    return d;
                }
            }
            return null;
        }

        /// <summary>Trả quân về kho (quân không thuộc kho, vd token, bị bỏ qua).</summary>
        public void Return(UnitDef def, int copies = 1)
        {
            if (def == null || copies <= 0 || !_counts.ContainsKey(def.Id)) return;
            _counts[def.Id] += copies;
        }

        /// <summary>Số bản một quân trên bàn đã tiêu thụ.</summary>
        public static int CopiesIn(UnitInstance unit) => unit == null ? 0 : unit.Copies;
    }
}
