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
    /// AI mức L1 = **Behavior Tree + Utility AI**.
    /// <para>
    /// Behavior Tree quyết định *làm gì*: mỗi vai trò có một cây riêng (<see cref="TreeFor"/>) dựng từ tập nút
    /// <see cref="BtSelector"/> / <see cref="BtSequence"/> / <see cref="BtGuard"/> / <see cref="BtCondition"/> /
    /// <see cref="BtAction"/>. Thứ tự nhánh: bị khiêu khích → dùng kỹ năng → đánh khi mục tiêu trong tầm
    /// (đánh xa còn nhánh lùi một ô khi bị áp sát lúc đang hồi đòn) → tiến tới mục tiêu → dự phòng khi bị chặn đường.
    /// Cây chạy lại từ gốc mỗi lần quyết định (reactive) nên không giữ trạng thái giữa các tick.
    /// </para>
    /// <para>
    /// Utility AI quyết định *làm với ai / ở đâu*: <see cref="BestTarget"/> chấm điểm từng địch theo trọng số của vai trò
    /// (<see cref="UtilityWeights"/>, nặng nhất là ưu tiên hạ gục = sát thương/giây ÷ máu hiệu dụng), và chọn thời điểm
    /// dùng kỹ năng (vùng ≥ 2 địch, hồi máu khi đồng minh &lt; 60%, khiên khi bị áp sát; giữ năng lượng tối đa
    /// <see cref="HoldMs"/>). Chế độ báo cho View (<see cref="BrainMode"/>) do nút lá đặt.
    /// </para>
    /// Chỉ đọc trạng thái public của trận. Bộ nhớ theo tướng là trạng thái của instance nên mỗi trận dùng một brain riêng.
    /// </summary>
    public sealed class UtilityBrain : IUnitBrain, IExplainableBrain
    {
        /// <summary>Giữ năng lượng đầy tối đa bấy lâu để chờ thời điểm tốt; 0 = dùng ngay.</summary>
        public int HoldMs { get; set; } = 400;
        private const int KiteMinCooldownMs = 450;

        private readonly UtilityWeights[] _weights = new UtilityWeights[4];
        private readonly BtNode[] _trees = new BtNode[4];
        private readonly BtContext _context = new BtContext();
        private readonly Dictionary<int, int> _manaFullSince = new Dictionary<int, int>();
        private readonly Dictionary<int, BrainMode> _modes = new Dictionary<int, BrainMode>();
        private readonly Dictionary<int, int> _targets = new Dictionary<int, int>();
        private int _lastNow = -1;

        public UtilityBrain(System.Func<Role, UtilityWeights> weights = null)
        {
            for (int r = 0; r < _weights.Length; r++) _weights[r] = (weights ?? UtilityWeights.For)((Role)r);
            for (int r = 0; r < _trees.Length; r++) _trees[r] = BuildTree((Role)r, _weights[r]);
        }

        /// <summary>Cây hành vi của một vai trò – để in ra báo cáo hoặc kiểm tra bằng test.</summary>
        public BtNode TreeFor(Role role) => _trees[(int)role];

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

            _context.Begin(self, state, _weights[(int)self.Role]);
            var status = _trees[(int)self.Role].Tick(_context);
            return status == BtStatus.Failure ? UnitAction.Hold : _context.Action;
        }

        // ---------------- Cây hành vi ----------------

        /// <summary>
        /// Cây hành vi của một vai trò. Hai hình dạng: vai trò biết lùi (<see cref="UtilityWeights.Kite"/> –
        /// đánh xa và trợ thủ) có thêm nhánh "lùi một ô" trong nhánh *trong tầm*; tank và sát thủ không có.
        /// Phần khác nhau còn lại giữa 4 vai trò nằm ở trọng số chấm điểm, không ở hình dạng cây.
        /// </summary>
        private BtNode BuildTree(Role role, UtilityWeights w)
        {
            var inRange = new List<BtNode>
            {
                new BtSequence("đánh mục tiêu",
                    new BtCondition("hồi đòn xong", c => c.State.NowMs >= c.Self.NextAttackAt),
                    new BtAction("Đánh", DoAttackTarget)),
            };
            if (w.Kite)
                inRange.Add(new BtSequence("lùi khi bị áp sát",
                    new BtCondition("còn đủ thời gian hồi đòn", c => c.Self.NextAttackAt - c.State.NowMs >= KiteMinCooldownMs),
                    new BtAction("LùiMộtÔ", DoKite)));
            inRange.Add(new BtAction("ĐứngYên", DoHold));

            return new BtSelector($"gốc ({role})",
                new BtSequence("bị khiêu khích",
                    new BtCondition("đang bị khiêu khích", IsTaunted),
                    new BtAction("ĐánhKẻKhiêuKhích", DoForcedTarget)),
                new BtSequence("giao chiến",
                    new BtAction("ChọnMụcTiêu", SelectTarget),
                    new BtSelector("hành động với mục tiêu",
                        new BtGuard("đủ năng lượng", c => c.Self.CanCast,
                            new BtAction("DùngKỹNăng", DoCast)),
                        new BtGuard("mục tiêu trong tầm", c => InRange(c.Self, c.Target),
                            new BtSelector("trong tầm", inRange.ToArray())),
                        new BtAction("TiếnTớiMụcTiêu", DoStepToTarget),
                        new BtSequence("dự phòng khi bị chặn",
                            new BtCondition("có địch trong tầm", HasEnemyInRange),
                            new BtAction("ĐánhĐịchTrongTầm", DoAttackNearest)),
                        new BtAction("TiếnTớiĐịchBấtKỳ", DoStepToAnyEnemy))));
        }

        // ---------------- Nút lá ----------------

        /// <summary>Điều kiện: đang bị khiêu khích và kẻ khiêu khích còn sống. Ghi lại kẻ đó vào ngữ cảnh.</summary>
        private static bool IsTaunted(BtContext c)
        {
            if (c.State.NowMs >= c.Self.ForcedUntil) return false;
            var forced = c.State.Find(c.Self.ForcedTargetUid);
            if (forced == null || !forced.IsAlive) return false;
            c.Forced = forced;
            return true;
        }

        private BtStatus DoForcedTarget(BtContext c)
        {
            var self = c.Self;
            var forced = c.Forced;
            _modes[self.Uid] = BrainMode.Engage;
            _targets[self.Uid] = forced.Uid;
            c.Action = InRange(self, forced)
                ? self.CanCast ? UnitAction.Cast(forced.Uid) : UnitAction.Attack(forced.Uid)
                : RuleBrain.StepToward(self, c.State, cell => Cell.Distance(cell, forced.Cell) <= self.Range);
            return BtStatus.Success;
        }

        /// <summary>Utility AI chấm điểm mục tiêu. Không còn địch sống thì thất bại → cây trả về đứng yên.</summary>
        private BtStatus SelectTarget(BtContext c)
        {
            c.Target = BestTarget(c.Self, c.State, c.Weights, out bool protecting);
            if (c.Target == null) return BtStatus.Failure;
            c.Protecting = protecting;
            _targets[c.Self.Uid] = c.Target.Uid;
            return BtStatus.Success;
        }

        private BtStatus DoCast(BtContext c)
        {
            if (!TryCast(c.Self, c.State, c.Target, out var cast)) return BtStatus.Failure;
            c.Action = cast;
            return BtStatus.Success;
        }

        private BtStatus DoAttackTarget(BtContext c)
        {
            _modes[c.Self.Uid] = c.Protecting ? BrainMode.Support : BrainMode.Engage;
            c.Action = UnitAction.Attack(c.Target.Uid);
            return BtStatus.Success;
        }

        private BtStatus DoKite(BtContext c)
        {
            if (!TryKite(c.Self, c.State, out var back)) return BtStatus.Failure;
            _modes[c.Self.Uid] = BrainMode.Retreat;
            c.Action = back;
            return BtStatus.Success;
        }

        /// <summary>Trong tầm nhưng chưa hồi đòn và không lùi được: đứng yên, giữ nguyên chế độ cũ.</summary>
        private static BtStatus DoHold(BtContext c)
        {
            c.Action = UnitAction.Hold;
            return BtStatus.Success;
        }

        private BtStatus DoStepToTarget(BtContext c)
        {
            var self = c.Self;
            _modes[self.Uid] = c.Protecting ? BrainMode.Support : BrainMode.Engage;
            var target = c.Target;
            var step = RuleBrain.StepToward(self, c.State, cell => Cell.Distance(cell, target.Cell) <= self.Range);
            if (step.Kind == UnitActionKind.Hold) return BtStatus.Failure;
            c.Action = step;
            return BtStatus.Success;
        }

        private static bool HasEnemyInRange(BtContext c)
        {
            c.Nearest = RuleBrain.NearestEnemyInRange(c.Self, c.State);
            return c.Nearest != null;
        }

        private static BtStatus DoAttackNearest(BtContext c)
        {
            c.Action = c.State.NowMs >= c.Self.NextAttackAt ? UnitAction.Attack(c.Nearest.Uid) : UnitAction.Hold;
            return BtStatus.Success;
        }

        private static BtStatus DoStepToAnyEnemy(BtContext c)
        {
            c.Action = RuleBrain.StepToward(c.Self, c.State, cell => RuleBrain.AnyEnemyWithin(c.Self, c.State, cell));
            return BtStatus.Success;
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
