using System.Collections.Generic;

namespace Game.Logic.Tft
{
    /// <summary>Chế độ UtilityBrain chọn cho tướng ở lần quyết định gần nhất (cho lớp phủ debug).</summary>
    public enum BrainMode { Engage, Retreat, Support }

    /// <summary>
    /// Trọng số chấm điểm mục tiêu của <see cref="UtilityBrain"/> theo vai trò (GAME_DESIGN_TFT.md mục 7). Điểm là số nguyên,
    /// mỗi số hạng tối đa bằng trọng số của nó, nên so được trực tiếp giữa các số hạng.
    /// </summary>
    public sealed class UtilityWeights
    {
        /// <summary>Trừ mỗi ô phải đi thêm mới tới tầm đánh.</summary>
        public int Distance;
        /// <summary>Cộng khi đã trong tầm (khỏi phải đi).</summary>
        public int InRange;
        /// <summary>× phần máu đã mất (0..1) – dồn sát thương vào địch sắp chết.</summary>
        public int LowHp;
        /// <summary>Địch tuyến sau (đánh xa / trợ thủ).</summary>
        public int Backline;
        /// <summary>Mỗi đồng minh đang đánh cùng mục tiêu (tối đa 3).</summary>
        public int Focus;
        /// <summary>Giữ mục tiêu cũ để khỏi đổi qua lại.</summary>
        public int Stick;
        /// <summary>Địch đang áp sát đồng minh tuyến sau / đánh đồng minh thấp máu – tank và trợ thủ che chắn.</summary>
        public int Protect;
        /// <summary>× sao × giá của địch.</summary>
        public int Value;
        /// <summary>× (sát thương/giây ÷ máu hiệu dụng) của địch so với địch cao nhất – hạ kẻ nguy hiểm và dễ chết trước.</summary>
        public int Kill;
        /// <summary>Đánh xa: lùi một ô khi bị cận chiến áp sát lúc đang hồi đòn.</summary>
        public bool Kite;

        /// <summary>
        /// Mặc định theo vai trò. Chọn bằng <c>combat-eval</c> (300 cặp đội, 3 bộ đề, 2026-10-26): số hạng Kill quyết định
        /// (0 → 250: 51% → 58% trước RuleBrain); không rời mục tiêu trong tầm (InRange 100) và dồn mục tiêu có lợi nhỏ;
        /// LowHp/Value/Backline gần như không đổi kết quả.
        /// </summary>
        public static UtilityWeights For(Role role)
        {
            switch (role)
            {
                case Role.Tank: return new UtilityWeights { Distance = 12, InRange = 100, LowHp = 10, Stick = 20, Protect = 25, Value = 1, Kill = 250 };
                case Role.Ranged: return new UtilityWeights { Distance = 8, InRange = 100, LowHp = 25, Backline = 5, Focus = 8, Stick = 15, Protect = 5, Value = 2, Kill = 250, Kite = true };
                case Role.Assassin: return new UtilityWeights { Distance = 12, InRange = 100, LowHp = 30, Backline = 30, Focus = 5, Stick = 25, Value = 2, Kill = 250 };
                default: return new UtilityWeights { Distance = 10, InRange = 100, LowHp = 15, Focus = 5, Stick = 15, Protect = 20, Value = 1, Kill = 250, Kite = true };
            }
        }
    }

    /// <summary>
    /// AI mức L1: cây hành vi nhỏ chọn chế độ (bị khiêu khích → đánh kẻ khiêu khích; đánh xa bị áp sát lúc hồi đòn → Rút lui;
    /// trợ thủ/tank có đồng minh bị áp sát → Hỗ trợ; còn lại Giao chiến), rồi Utility AI chấm điểm mục tiêu theo vai trò
    /// (<see cref="UtilityWeights"/>, nặng nhất là ưu tiên hạ gục: sát thương/giây ÷ máu hiệu dụng) và chọn thời điểm dùng
    /// kỹ năng (vùng ≥ 2 địch, hồi máu khi đồng minh &lt; 60%, khiên khi bị áp sát; giữ năng lượng tối đa <see cref="HoldMs"/>).
    /// Chỉ đọc trạng thái public của trận.
    /// </summary>
    public sealed class UtilityBrain : IUnitBrain, IExplainableBrain
    {
        /// <summary>Giữ năng lượng đầy tối đa bấy lâu để chờ thời điểm tốt; 0 = dùng ngay.</summary>
        public int HoldMs { get; set; } = 400;
        private const int KiteMinCooldownMs = 450;

        private readonly UtilityWeights[] _weights = new UtilityWeights[4];
        private readonly Dictionary<int, int> _manaFullSince = new Dictionary<int, int>();
        private readonly Dictionary<int, BrainMode> _modes = new Dictionary<int, BrainMode>();
        private readonly Dictionary<int, int> _targets = new Dictionary<int, int>();
        private int _lastNow = -1;

        public UtilityBrain(System.Func<Role, UtilityWeights> weights = null)
        {
            for (int r = 0; r < _weights.Length; r++) _weights[r] = (weights ?? UtilityWeights.For)((Role)r);
        }

        public BrainMode ModeOf(int uid) => _modes.TryGetValue(uid, out var m) ? m : BrainMode.Engage;

        public bool Explain(int uid, out int targetUid, out int mode)
        {
            mode = (int)ModeOf(uid);
            return _targets.TryGetValue(uid, out targetUid);
        }

        public UnitAction Decide(CombatUnit self, ICombatState state)
        {
            // Một brain có thể được dùng lại qua nhiều trận: thời gian lùi lại nghĩa là trận mới.
            if (state.NowMs < _lastNow)
            {
                _manaFullSince.Clear();
                _targets.Clear();
                _modes.Clear();
            }
            _lastNow = state.NowMs;

            if (state.NowMs < self.ForcedUntil)
            {
                var forced = state.Find(self.ForcedTargetUid);
                if (forced != null && forced.IsAlive)
                {
                    _modes[self.Uid] = BrainMode.Engage;
                    _targets[self.Uid] = forced.Uid;
                    if (InRange(self, forced)) return self.CanCast ? UnitAction.Cast(forced.Uid) : UnitAction.Attack(forced.Uid);
                    return RuleBrain.StepToward(self, state, c => Cell.Distance(c, forced.Cell) <= self.Range);
                }
            }

            var w = _weights[(int)self.Role];
            var target = BestTarget(self, state, w, out bool protecting);
            if (target == null) return UnitAction.Hold;
            _targets[self.Uid] = target.Uid;

            if (self.CanCast && TryCast(self, state, target, out var cast)) return cast;

            if (InRange(self, target))
            {
                if (state.NowMs >= self.NextAttackAt)
                {
                    _modes[self.Uid] = protecting ? BrainMode.Support : BrainMode.Engage;
                    return UnitAction.Attack(target.Uid);
                }
                if (w.Kite && self.NextAttackAt - state.NowMs >= KiteMinCooldownMs && TryKite(self, state, out var back))
                {
                    _modes[self.Uid] = BrainMode.Retreat;
                    return back;
                }
                return UnitAction.Hold;
            }

            _modes[self.Uid] = protecting ? BrainMode.Support : BrainMode.Engage;
            var step = RuleBrain.StepToward(self, state, c => Cell.Distance(c, target.Cell) <= self.Range);
            if (step.Kind != UnitActionKind.Hold) return step;
            // Không có đường tới mục tiêu đã chọn (bị chặn): đánh ai trong tầm hoặc đi tới bất kỳ địch nào.
            var near = RuleBrain.NearestEnemyInRange(self, state);
            if (near != null) return state.NowMs >= self.NextAttackAt ? UnitAction.Attack(near.Uid) : UnitAction.Hold;
            return RuleBrain.StepToward(self, state, c => RuleBrain.AnyEnemyWithin(self, state, c));
        }

        // ---------------- Chọn mục tiêu ----------------

        private CombatUnit BestTarget(CombatUnit self, ICombatState state, UtilityWeights w, out bool protecting)
        {
            CombatUnit best = null;
            int bestScore = int.MinValue;
            protecting = false;
            long maxKill = 1;
            if (w.Kill > 0)
                foreach (var e in state.Units)
                    if (e.IsAlive && e.Side != self.Side) maxKill = System.Math.Max(maxKill, KillValue(e, state.NowMs));
            foreach (var e in state.Units)
            {
                if (!e.IsAlive || e.Side == self.Side) continue;
                int d = Cell.Distance(self.Cell, e.Cell);
                int outOfRange = d > self.Range ? d - self.Range : 0;
                int s = outOfRange == 0 ? w.InRange : -w.Distance * outOfRange;
                s += w.LowHp * (100 - e.HpPct) / 100;
                if (e.Role == Role.Ranged || e.Role == Role.Support) s += w.Backline;
                if (e.Uid == self.TargetUid) s += w.Stick;
                s += w.Value * e.Star * (e.Def?.Cost ?? 1);
                if (w.Kill > 0) s += (int)(w.Kill * KillValue(e, state.NowMs) / maxKill);

                int focus = 0;
                bool threat = false;
                foreach (var a in state.Units)
                {
                    if (!a.IsAlive || a.Side != self.Side || a == self) continue;
                    if (a.TargetUid == e.Uid) focus++;
                    if (a.Role == Role.Ranged || a.Role == Role.Support ? Cell.Distance(a.Cell, e.Cell) <= 1 : e.TargetUid == a.Uid && a.HpPct < 50)
                        threat = true;
                }
                s += w.Focus * System.Math.Min(focus, 3);
                if (threat) s += w.Protect;

                // Hoà điểm: Uid nhỏ trước – tất định.
                if (s > bestScore || s == bestScore && best != null && e.Uid < best.Uid)
                {
                    best = e;
                    bestScore = s;
                    protecting = threat && w.Protect > 0;
                }
            }
            return best;
        }

        /// <summary>Sát thương/giây × 10⁶ ÷ máu hiệu dụng (máu + khiên, nhân giáp) – càng cao càng nên hạ trước.</summary>
        private static long KillValue(CombatUnit e, int now)
        {
            long dps = (long)e.AttackDamage * e.AttackSpeed(now) + (e.Def != null ? e.SpellPower * 20L : 0);
            long ehp = (long)(e.Hp + e.Shield) * (100 + e.Armor(now)) / 100 + 1;
            return dps * 1000000 / ehp;
        }

        // ---------------- Kỹ năng ----------------

        private bool TryCast(CombatUnit self, ICombatState state, CombatUnit target, out UnitAction action)
        {
            action = UnitAction.Hold;
            if (!_manaFullSince.TryGetValue(self.Uid, out int since)) _manaFullSince[self.Uid] = since = state.NowMs;
            bool waited = state.NowMs - since >= HoldMs;

            bool go;
            int castOn = 0;
            switch (self.Targeting)
            {
                case AbilityTargeting.Self:
                    go = waited || self.HpPct < 75 || EnemiesWithin(self, state, self.Cell, 1) > 0;
                    break;
                case AbilityTargeting.AllyLowest:
                    go = waited || LowestAllyPct(self, state) < 60;
                    break;
                case AbilityTargeting.EnemyArea:
                {
                    var center = DensestInRange(self, state, out int count);
                    if (center == null) return false;
                    castOn = center.Uid;
                    go = waited || count >= 2;
                    break;
                }
                case AbilityTargeting.Enemy:
                case AbilityTargeting.EnemyLine:
                    if (!InRange(self, target)) return false;
                    castOn = target.Uid;
                    go = true;
                    break;
                default:
                    go = true; // engine tự chọn mục tiêu (máu thấp nhất, xa nhất, đông nhất)
                    break;
            }
            if (!go) return false;
            _manaFullSince.Remove(self.Uid);
            _modes[self.Uid] = self.Targeting == AbilityTargeting.AllyLowest ? BrainMode.Support : BrainMode.Engage;
            action = UnitAction.Cast(castOn);
            return true;
        }

        /// <summary>Địch trong tầm có nhiều địch khác quanh 1 ô nhất (tính cả nó).</summary>
        private static CombatUnit DensestInRange(CombatUnit self, ICombatState state, out int count)
        {
            CombatUnit best = null;
            count = 0;
            foreach (var e in state.Units)
            {
                if (!e.IsAlive || e.Side == self.Side || !InRange(self, e)) continue;
                int n = EnemiesWithin(self, state, e.Cell, 1);
                if (n > count || n == count && best != null && e.HpPct < best.HpPct) { best = e; count = n; }
            }
            return best;
        }

        private static int LowestAllyPct(CombatUnit self, ICombatState state)
        {
            int low = 100;
            foreach (var a in state.Units)
                if (a.IsAlive && a.Side == self.Side && a.HpPct < low) low = a.HpPct;
            return low;
        }

        // ---------------- Di chuyển ----------------

        /// <summary>Lùi sang ô kề trống xa cận chiến địch hơn mà vẫn còn địch trong tầm.</summary>
        private static bool TryKite(CombatUnit self, ICombatState state, out UnitAction action)
        {
            action = UnitAction.Hold;
            int now = NearestMelee(self, state, self.Cell);
            if (now > 1) return false;
            int bestGap = now;
            for (int dir = 0; dir < 6; dir++)
            {
                var c = self.Cell.Neighbor(dir);
                if (!state.IsFree(c) || !RuleBrain.AnyEnemyWithin(self, state, c)) continue;
                int gap = NearestMelee(self, state, c);
                if (gap > bestGap)
                {
                    bestGap = gap;
                    action = UnitAction.Step(c);
                }
            }
            return bestGap > now;
        }

        private static int NearestMelee(CombatUnit self, ICombatState state, Cell from)
        {
            int best = int.MaxValue;
            foreach (var e in state.Units)
                if (e.IsAlive && e.Side != self.Side && e.Range <= 1)
                    best = System.Math.Min(best, Cell.Distance(from, e.Cell));
            return best;
        }

        private static int EnemiesWithin(CombatUnit self, ICombatState state, Cell center, int radius)
        {
            int n = 0;
            foreach (var e in state.Units)
                if (e.IsAlive && e.Side != self.Side && Cell.Distance(center, e.Cell) <= radius) n++;
            return n;
        }

        private static bool InRange(CombatUnit self, CombatUnit other) => Cell.Distance(self.Cell, other.Cell) <= self.Range;
    }
}
