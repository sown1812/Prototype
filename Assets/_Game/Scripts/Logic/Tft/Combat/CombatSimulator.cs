using System;
using System.Collections.Generic;

namespace Game.Logic.Tft
{
    /// <summary>Đội hình một phe đưa vào giao tranh (toạ độ sân của chính phe đó, hàng 0..3).</summary>
    public sealed class CombatSetup
    {
        public readonly struct Entry
        {
            public int Uid { get; }
            public Cell Cell { get; }
            /// <summary>Một trong hai khác null.</summary>
            public ChampionInstance Champion { get; }
            public CreepDef Creep { get; }

            public Entry(int uid, Cell cell, ChampionInstance champion, CreepDef creep)
            {
                Uid = uid;
                Cell = cell;
                Champion = champion;
                Creep = creep;
            }
        }

        private readonly List<Entry> _entries = new List<Entry>();
        public IReadOnlyList<Entry> Entries => _entries;

        public CombatSetup Add(ChampionInstance champion, Cell cell)
        {
            _entries.Add(new Entry(champion.Uid, cell, champion, null));
            return this;
        }

        /// <summary>Quái nhận Uid âm (−1, −2…) để không trùng tướng người chơi.</summary>
        public CombatSetup Add(CreepDef creep, Cell cell)
        {
            int uid = -1;
            foreach (var e in _entries) if (e.Uid <= uid) uid = e.Uid - 1;
            _entries.Add(new Entry(uid, cell, null, creep));
            return this;
        }

        public static CombatSetup FromBoard(TftPlayer player)
        {
            var s = new CombatSetup();
            for (int r = 0; r < TftRules.HalfRows; r++)
                for (int c = 0; c < TftRules.BoardCols; c++)
                {
                    var cell = new Cell(c, r);
                    if (player.Board.TryGetValue(cell, out var ch)) s.Add(ch, cell);
                }
            return s;
        }
    }

    /// <summary>Chạy một trận giao tranh tất định: cùng đội hình + brain + seed → cùng nhật ký.</summary>
    public static class CombatSimulator
    {
        public const int TickMs = 50;
        /// <summary>30 giây + 10 giây hiệp phụ; quá giờ thì hoà (cả hai bên tính thua).</summary>
        public const int TimeLimitMs = 40000;
        /// <summary>Từ đây sát thương +25% mỗi giây (cộng dồn) và hồi máu giảm một nửa, để trận dứt điểm.</summary>
        public const int OvertimeStartMs = 30000;

        /// <param name="catalog">Bộ số hiệu ứng (kỹ năng, tộc/hệ, trang bị) dùng cho trận; null = <see cref="TftCatalog.Default"/>.
        /// Chỉ số gốc của tướng đã nằm trong <see cref="ChampionInstance"/> của đội hình.</param>
        public static CombatResult Run(CombatSetup a, CombatSetup b, IUnitBrain brainA, IUnitBrain brainB, IRandom random,
            bool recordEvents = true, TftCatalog catalog = null)
        {
            var combat = new Combat(a, b, brainA, brainB, random, recordEvents, catalog ?? TftCatalog.Default);
            return combat.Run();
        }
    }

    /// <summary>Trạng thái và luật của một trận. Kỹ năng ở <see cref="AbilityBook"/> gọi các hàm internal ở đây.</summary>
    internal sealed class Combat : ICombatState
    {
        private const int MoveMs = 500;
        private const int CastMs = 300;
        private const int ProjectileMsPerCell = 70;

        private struct Pending
        {
            public int Time;
            public int Seq;
            public Action Act;
        }

        private readonly List<CombatUnit> _units = new List<CombatUnit>();
        private readonly List<CombatUnit>[] _bySide = { new List<CombatUnit>(), new List<CombatUnit>() };
        private readonly Dictionary<int, CombatUnit> _byUid = new Dictionary<int, CombatUnit>();
        private readonly CombatUnit[] _grid = new CombatUnit[TftRules.CombatCells];
        private readonly IUnitBrain[] _brains;
        private readonly IRandom _random;
        private readonly List<CombatEvent> _events;
        private readonly List<Pending> _pending = new List<Pending>();
        private int _seq;

        public int NowMs { get; private set; }
        public IReadOnlyList<CombatUnit> Units => _units;
        internal IRandom Random => _random;
        /// <summary>Bảng số của catalog trận (AbilityBook, TraitEffects, ItemEffects đọc qua đây, không đọc <c>*.Default</c>).</summary>
        internal readonly AbilityNumbers AbilityN;
        internal readonly TraitNumbers TraitN;
        internal readonly ItemNumbers ItemN;
        private readonly int _rangerStepMs;

        public Combat(CombatSetup a, CombatSetup b, IUnitBrain brainA, IUnitBrain brainB, IRandom random, bool record, TftCatalog catalog)
        {
            AbilityN = catalog.AbilityNumbers;
            TraitN = catalog.TraitNumbers;
            ItemN = catalog.ItemNumbers;
            _rangerStepMs = Math.Max(CombatSimulator.TickMs, TraitN.Get("ranger", "step_ms", 1));
            _brains = new[] { brainA, brainB };
            _random = random;
            _events = record ? new List<CombatEvent>(512) : null;
            var setups = new[] { a, b };
            for (int side = 0; side < 2; side++)
                foreach (var e in setups[side].Entries) AddUnit(side, e);
            _units.Sort((x, y) => x.Uid.CompareTo(y.Uid));
            foreach (var u in _units) _bySide[u.Side].Add(u);
            for (int side = 0; side < 2; side++) TraitEffects.Apply(this, side, setups[side]);
        }

        public CombatUnit Find(int uid) => _byUid.TryGetValue(uid, out var u) ? u : null;
        public bool IsFree(Cell cell) => TftRules.InCombatBoard(cell) && _grid[TftRules.CombatIndex(cell)] == null;

        // ---------------- Dựng trận ----------------

        private void AddUnit(int side, CombatSetup.Entry e)
        {
            var cell = e.Cell.ForSide(side);
            if (!TftRules.InCombatBoard(cell) || _grid[TftRules.CombatIndex(cell)] != null || _byUid.ContainsKey(e.Uid)) return;

            CombatUnit u;
            if (e.Champion != null)
            {
                var ch = e.Champion;
                var def = ch.Def;
                u = new CombatUnit(e.Uid, side, def.Id, def, ch.Star, def.Role, AbilityBook.TargetingOf(def.AbilityId))
                {
                    MaxHp = ch.MaxHp,
                    Range = def.Range,
                    ManaMax = def.ManaMax,
                };
                u.AttackDmg = ch.Attack;
                u.AbilityPower = ch.AbilityPower;
                u.BaseAttackSpeed = def.AttackSpeed;
                u.ArmorBase = ch.Armor;
                u.MagicResistBase = ch.MagicResist;
                foreach (var item in ch.Items)
                {
                    u.AttackSpeedPct += item.AttackSpeedPct;
                    u.Items |= ItemEffects.FlagOf(item.Id);
                }
                ItemEffects.ApplyStatic(this, u);
                u.Mana = Math.Min(ch.ManaStart, u.ManaMax);
            }
            else
            {
                var c = e.Creep;
                u = new CombatUnit(e.Uid, side, c.Id, null, 1, Role.Tank, AbilityTargeting.None)
                {
                    MaxHp = c.MaxHp,
                    Range = c.Range,
                    ManaMax = 0,
                };
                u.AttackDmg = c.Attack;
                u.AbilityPower = 100;
                u.BaseAttackSpeed = c.AttackSpeed;
                u.ArmorBase = c.Armor;
                u.MagicResistBase = c.MagicResist;
            }
            u.Hp = u.MaxHp;
            u.Cell = cell;
            _grid[TftRules.CombatIndex(cell)] = u;
            _units.Add(u);
            _byUid[u.Uid] = u;
        }

        // ---------------- Vòng chính ----------------

        public CombatResult Run()
        {
            foreach (var u in _units)
            {
                u.Hp = u.MaxHp; // tộc/hệ có thể đã tăng máu tối đa
                Emit(new CombatEvent { Type = CombatEventType.Spawn, Source = u.Uid, To = u.Cell, Amount = u.MaxHp, Hp = u.Hp });
                if (u.Mana > 0) Emit(new CombatEvent { Type = CombatEventType.Mana, Source = u.Uid, Amount = u.Mana });
            }
            foreach (var u in _units) ItemEffects.OnBattleStart(this, u);
            TraitEffects.OnBattleStart(this);

            for (NowMs = 0; ; NowMs += CombatSimulator.TickMs)
            {
                ProcessPending();
                ExpireShields();
                if (NowMs > 0 && NowMs % 1000 == 0) PerSecond();
                if (AliveCount(0) == 0 || AliveCount(1) == 0 || NowMs >= CombatSimulator.TimeLimitMs) break;

                // Hai phe xen kẽ, phe đi trước đổi mỗi tick – không phe nào luôn ra tay trước.
                int first = (NowMs / CombatSimulator.TickMs) & 1;
                int n = Math.Max(_bySide[0].Count, _bySide[1].Count);
                for (int i = 0; i < n; i++)
                    for (int k = 0; k < 2; k++)
                    {
                        var list = _bySide[k ^ first];
                        if (i >= list.Count) continue;
                        var u = list[i];
                        if (!u.IsAlive || u.IsStunned(NowMs) || NowMs < u.BusyUntil) continue;
                        var brain = _brains[u.Side];
                        Act(u, brain.Decide(u, this));
                        if (_events != null && brain is IExplainableBrain x) Explain(u, x);
                    }
            }

            int a = AliveCount(0), b = AliveCount(1);
            int winner = a > 0 && b == 0 ? 0 : b > 0 && a == 0 ? 1 : -1;
            Emit(new CombatEvent { Type = CombatEventType.End, Amount = winner });
            return new CombatResult((IReadOnlyList<CombatEvent>)_events ?? Array.Empty<CombatEvent>(), winner, NowMs,
                a, b, SurvivorStars(0), SurvivorStars(1));
        }

        private void Act(CombatUnit u, UnitAction a)
        {
            switch (a.Kind)
            {
                case UnitActionKind.Step:
                    if (Cell.Distance(u.Cell, a.StepTo) == 1 && IsFree(a.StepTo)) MoveTo(u, a.StepTo, MoveMs);
                    break;
                case UnitActionKind.Attack:
                    var t = Find(a.TargetUid);
                    if (t != null && t.IsAlive && t.Side != u.Side && Cell.Distance(u.Cell, t.Cell) <= u.Range && NowMs >= u.NextAttackAt)
                        StartAttack(u, t);
                    break;
                case UnitActionKind.Cast:
                    if (u.CanCast) StartCast(u, a.TargetUid);
                    break;
            }
        }

        private void StartAttack(CombatUnit u, CombatUnit t)
        {
            int period = 100000 / u.AttackSpeed(NowMs);
            int windup = Math.Min(period / 3, 350);
            u.NextAttackAt = NowMs + period;
            u.BusyUntil = NowMs + windup;
            u.TargetUid = t.Uid;
            Emit(new CombatEvent { Type = CombatEventType.Attack, Source = u.Uid, Target = t.Uid });

            bool crit = u.NextAttackCrit || _random.Next(100) < u.CritChance;
            u.NextAttackCrit = false;
            int dmg = crit ? u.AttackDmg * u.CritDamagePct / 100 : u.AttackDmg;
            AddMana(u, u.ManaPerAttack);
            if ((u.Items & ItemFx.Windblade) != 0) u.AttackSpeedPct += ItemN.Value("windblade", "attack_speed_per_hit");

            int travel = 0;
            if (u.Range > 1)
            {
                travel = Cell.Distance(u.Cell, t.Cell) * ProjectileMsPerCell;
                var kind = ProjectileOf(u);
                int dur = travel;
                Schedule(NowMs + windup, () => Emit(new CombatEvent
                    { Type = CombatEventType.Projectile, Source = u.Uid, Target = t.Uid, DurationMs = dur, Projectile = kind }));
            }
            Schedule(NowMs + windup + travel, () =>
            {
                if (!t.IsAlive) return;
                DealDamage(u, t, dmg, DamageType.Physical, crit, true);
                ItemEffects.OnAttackHit(this, u, t, dmg);
            });
        }

        private void StartCast(CombatUnit u, int targetUid)
        {
            var target = Find(targetUid);
            if (target == null || !target.IsAlive || target.Side == u.Side)
            {
                var cur = Find(u.TargetUid);
                target = cur != null && cur.IsAlive && cur.Side != u.Side ? cur : NearestEnemy(u);
            }
            u.Mana = 0;
            Emit(new CombatEvent { Type = CombatEventType.Mana, Source = u.Uid, Amount = 0 });
            Emit(new CombatEvent { Type = CombatEventType.Cast, Source = u.Uid, Target = target?.Uid ?? 0, AbilityId = u.Def?.AbilityId });
            u.BusyUntil = NowMs + CastMs;
            Schedule(NowMs + CastMs, () =>
            {
                if (!u.IsAlive) return;
                AbilityBook.Resolve(this, u, target != null && target.IsAlive ? target : NearestEnemy(u));
                ItemEffects.OnCast(this, u);
            });
        }

        private void PerSecond()
        {
            foreach (var u in _units)
            {
                if (!u.IsAlive) continue;
                if (u.RegenPctPerSecond > 0) Heal(u, u, u.MaxHp * u.RegenPctPerSecond / 100);
                if (u.ManaPerSecond > 0) AddMana(u, u.ManaPerSecond);
                if (u.RangerStepPct > 0 && NowMs % _rangerStepMs == 0) u.AttackSpeedPct += u.RangerStepPct;
                if (NowMs <= u.BurnUntil && u.BurnPerSecond > 0) DealDamage(Find(u.BurnSource), u, u.BurnPerSecond, DamageType.Magic, false, false);
                if ((u.Items & ItemFx.FlameCloak) != 0 && u.IsAlive)
                    foreach (var e in EnemiesWithin(u.Side, u.Cell, ItemN.Value("flame_cloak", "radius")))
                        DealDamage(u, e, ItemN.Value("flame_cloak", "burn_per_second"), DamageType.Magic, false, false);
            }
        }

        // ---------------- Hàng đợi việc trễ (đạn bay, kỹ năng) ----------------

        internal void Schedule(int time, Action act)
        {
            _pending.Add(new Pending { Time = time, Seq = _seq++, Act = act });
        }

        private void ProcessPending()
        {
            while (true)
            {
                int best = -1;
                for (int i = 0; i < _pending.Count; i++)
                {
                    var p = _pending[i];
                    if (p.Time > NowMs) continue;
                    if (best < 0 || p.Time < _pending[best].Time || (p.Time == _pending[best].Time && p.Seq < _pending[best].Seq)) best = i;
                }
                if (best < 0) return;
                var act = _pending[best].Act;
                _pending.RemoveAt(best);
                act();
            }
        }

        private void ExpireShields()
        {
            foreach (var u in _units)
                if (u.IsAlive && u.Shield > 0 && NowMs >= u.ShieldUntil)
                {
                    u.Shield = 0;
                    Emit(new CombatEvent { Type = CombatEventType.Shield, Target = u.Uid, Amount = 0 });
                }
        }

        // ---------------- Hành động dùng chung cho kỹ năng / tộc / trang bị ----------------

        /// <summary>Ghi sự kiện Decision khi mục tiêu hoặc chế độ brain chọn cho tướng thay đổi (chỉ khi đang ghi nhật ký).</summary>
        private void Explain(CombatUnit u, IExplainableBrain brain)
        {
            if (!brain.Explain(u.Uid, out int target, out int mode)) return;
            if (target == u.LastDecisionTarget && mode == u.LastDecisionMode) return;
            u.LastDecisionTarget = target;
            u.LastDecisionMode = mode;
            Emit(new CombatEvent { Type = CombatEventType.Decision, Source = u.Uid, Target = target, Amount = mode });
        }

        internal void Emit(CombatEvent e)
        {
            if (_events == null) return;
            e.TimeMs = NowMs;
            _events.Add(e);
        }

        internal void MoveTo(CombatUnit u, Cell to, int durationMs)
        {
            var from = u.Cell;
            _grid[TftRules.CombatIndex(from)] = null;
            _grid[TftRules.CombatIndex(to)] = u;
            u.Cell = to;
            u.BusyUntil = NowMs + durationMs;
            Emit(new CombatEvent { Type = CombatEventType.Move, Source = u.Uid, From = from, To = to, DurationMs = durationMs });
        }

        /// <summary>Nhảy tới ô trống kề <paramref name="near"/> (ô đầu tiên theo thứ tự hướng). Không còn ô thì đứng yên.</summary>
        internal void LeapNextTo(CombatUnit u, CombatUnit near, int durationMs = 200)
        {
            if (Cell.Distance(u.Cell, near.Cell) == 1) return;
            for (int d = 0; d < 6; d++)
            {
                var c = near.Cell.Neighbor((d + u.Side * 3) % 6);
                if (IsFree(c))
                {
                    MoveTo(u, c, durationMs);
                    return;
                }
            }
        }

        internal int Magic(CombatUnit u, int baseAmount) => baseAmount * u.AbilityPower / 100;

        internal void DealDamage(CombatUnit src, CombatUnit t, int raw, DamageType type, bool crit, bool isAttack)
        {
            if (t == null || !t.IsAlive || raw <= 0) return;
            int amount = raw;
            if (src != null) amount = amount * Math.Max(0, 100 + src.DamageDealtPct(NowMs)) / 100;
            if (type == DamageType.Physical) amount = amount * 100 / (100 + t.Armor(NowMs));
            else if (type == DamageType.Magic) amount = amount * 100 / (100 + t.MagicResist(NowMs));
            amount = amount * (100 - t.DamageReductionPct(NowMs)) / 100;
            if (NowMs > CombatSimulator.OvertimeStartMs)
                amount = amount * (100 + 25 * ((NowMs - CombatSimulator.OvertimeStartMs) / 1000 + 1)) / 100;
            if (amount <= 0) amount = 1;

            AddMana(t, Math.Min(15, raw * 100 / Math.Max(1, t.MaxHp)));

            int rest = amount;
            if (t.Shield > 0)
            {
                int absorbed = Math.Min(t.Shield, rest);
                t.Shield -= absorbed;
                rest -= absorbed;
            }
            t.Hp -= rest;
            Emit(new CombatEvent { Type = CombatEventType.Damage, Source = src?.Uid ?? 0, Target = t.Uid, Amount = amount,
                Hp = Math.Max(0, t.Hp), DamageType = type, IsCrit = crit });

            if (src != null && src.IsAlive)
            {
                int ls = src.LifestealPct(NowMs);
                if (ls > 0) Heal(src, src, amount * ls / 100);
            }
            if (t.Hp <= 0)
            {
                Kill(t);
                return;
            }
            ItemEffects.OnDamaged(this, t, src, isAttack);
        }

        internal void Heal(CombatUnit src, CombatUnit t, int amount)
        {
            if (t == null || !t.IsAlive || amount <= 0 || t.Hp >= t.MaxHp) return;
            if (NowMs > CombatSimulator.OvertimeStartMs) amount /= 2;
            int healed = Math.Min(amount, t.MaxHp - t.Hp);
            t.Hp += healed;
            Emit(new CombatEvent { Type = CombatEventType.Heal, Source = src?.Uid ?? 0, Target = t.Uid, Amount = healed, Hp = t.Hp });
        }

        internal void AddShield(CombatUnit t, int amount, int durationMs)
        {
            if (t == null || !t.IsAlive || amount <= 0) return;
            t.Shield += amount;
            t.ShieldUntil = Math.Max(t.ShieldUntil, NowMs + durationMs);
            Emit(new CombatEvent { Type = CombatEventType.Shield, Target = t.Uid, Amount = t.Shield, DurationMs = durationMs });
        }

        internal void AddMana(CombatUnit u, int amount)
        {
            if (u.ManaMax <= 0 || amount <= 0 || u.Mana >= u.ManaMax) return;
            u.Mana = Math.Min(u.ManaMax, u.Mana + amount);
            Emit(new CombatEvent { Type = CombatEventType.Mana, Source = u.Uid, Amount = u.Mana });
        }

        internal void Stun(CombatUnit t, int durationMs)
        {
            if (t == null || !t.IsAlive || NowMs < t.CcImmuneUntil) return;
            t.StunUntil = Math.Max(t.StunUntil, NowMs + durationMs);
            Status(t, StatusKind.Stun, durationMs);
        }

        internal void Burn(CombatUnit src, CombatUnit t, int perSecond, int durationMs)
        {
            if (t == null || !t.IsAlive) return;
            t.BurnPerSecond = perSecond;
            t.BurnUntil = NowMs + durationMs;
            t.BurnSource = src.Uid;
            Status(t, StatusKind.Burn, durationMs);
        }

        internal void Buff(CombatUnit t, BuffKind kind, int value, int durationMs, StatusKind shown = StatusKind.None)
        {
            if (t == null || !t.IsAlive) return;
            t.AddBuff(kind, value, NowMs + durationMs);
            if (shown != StatusKind.None) Status(t, shown, durationMs);
        }

        internal void Taunt(CombatUnit by, CombatUnit t, int durationMs)
        {
            if (t == null || !t.IsAlive || NowMs < t.CcImmuneUntil) return;
            t.ForcedTargetUid = by.Uid;
            t.ForcedUntil = NowMs + durationMs;
            Status(t, StatusKind.Taunt, durationMs);
        }

        internal void Status(CombatUnit t, StatusKind kind, int durationMs) =>
            Emit(new CombatEvent { Type = CombatEventType.StatusOn, Target = t.Uid, Status = kind, DurationMs = durationMs });

        private void Kill(CombatUnit t)
        {
            t.IsAlive = false;
            t.Hp = 0;
            t.Shield = 0;
            _grid[TftRules.CombatIndex(t.Cell)] = null;
            Emit(new CombatEvent { Type = CombatEventType.Death, Target = t.Uid });
        }

        // ---------------- Truy vấn ----------------

        internal int AliveCount(int side)
        {
            int n = 0;
            foreach (var u in _units) if (u.IsAlive && u.Side == side) n++;
            return n;
        }

        private int SurvivorStars(int side)
        {
            int n = 0;
            foreach (var u in _units) if (u.IsAlive && u.Side == side) n += u.Star;
            return n;
        }

        internal CombatUnit NearestEnemy(CombatUnit u) => NearestEnemyTo(u.Side, u.Cell);

        internal CombatUnit NearestEnemyTo(int side, Cell from, CombatUnit except = null)
        {
            CombatUnit best = null;
            int bestD = int.MaxValue;
            foreach (var e in _units)
            {
                if (!e.IsAlive || e.Side == side || e == except) continue;
                int d = Cell.Distance(from, e.Cell);
                if (d < bestD) { best = e; bestD = d; }
            }
            return best;
        }

        internal CombatUnit FarthestEnemy(CombatUnit u)
        {
            CombatUnit best = null;
            int bestD = -1;
            foreach (var e in _units)
            {
                if (!e.IsAlive || e.Side == u.Side) continue;
                int d = Cell.Distance(u.Cell, e.Cell);
                if (d > bestD) { best = e; bestD = d; }
            }
            return best;
        }

        internal CombatUnit LowestHpEnemy(CombatUnit u)
        {
            CombatUnit best = null;
            foreach (var e in _units)
                if (e.IsAlive && e.Side != u.Side && (best == null || e.Hp < best.Hp)) best = e;
            return best;
        }

        /// <summary>Đồng minh còn sống có % máu thấp nhất, tối đa <paramref name="count"/> con.</summary>
        internal List<CombatUnit> LowestAllies(CombatUnit u, int count)
        {
            var list = new List<CombatUnit>();
            foreach (var a in _units) if (a.IsAlive && a.Side == u.Side) list.Add(a);
            list.Sort((x, y) => x.HpPct != y.HpPct ? x.HpPct.CompareTo(y.HpPct) : x.Uid.CompareTo(y.Uid));
            if (list.Count > count) list.RemoveRange(count, list.Count - count);
            return list;
        }

        internal List<CombatUnit> Allies(int side)
        {
            var list = new List<CombatUnit>();
            foreach (var a in _units) if (a.IsAlive && a.Side == side) list.Add(a);
            return list;
        }

        internal List<CombatUnit> EnemiesWithin(int side, Cell center, int radius)
        {
            var list = new List<CombatUnit>();
            foreach (var e in _units)
                if (e.IsAlive && e.Side != side && Cell.Distance(center, e.Cell) <= radius) list.Add(e);
            return list;
        }

        internal List<CombatUnit> AlliesWithin(int side, Cell center, int radius)
        {
            var list = new List<CombatUnit>();
            foreach (var a in _units)
                if (a.IsAlive && a.Side == side && Cell.Distance(center, a.Cell) <= radius) list.Add(a);
            return list;
        }

        /// <summary>Địch đứng trên đường thẳng từ <paramref name="u"/> đi qua hướng gần <paramref name="toward"/> nhất, tới mép bàn.</summary>
        internal List<CombatUnit> EnemiesInLine(CombatUnit u, CombatUnit toward)
        {
            int dir = 0, best = int.MaxValue;
            for (int k = 0; k < 6; k++)
            {
                int d = (k + u.Side * 3) % 6;
                int dist = Cell.Distance(u.Cell.Neighbor(d), toward.Cell);
                if (dist < best) { best = dist; dir = d; }
            }
            var list = new List<CombatUnit>();
            for (var c = u.Cell.Neighbor(dir); TftRules.InCombatBoard(c); c = c.Neighbor(dir))
            {
                var e = _grid[TftRules.CombatIndex(c)];
                if (e != null && e.Side != u.Side) list.Add(e);
            }
            if (!list.Contains(toward)) list.Add(toward);
            return list;
        }

        /// <summary>Địch có nhiều địch khác đứng quanh (bán kính 1) nhất.</summary>
        internal CombatUnit DensestEnemy(CombatUnit u)
        {
            CombatUnit best = null;
            int bestN = -1;
            foreach (var e in _units)
            {
                if (!e.IsAlive || e.Side == u.Side) continue;
                int n = EnemiesWithin(u.Side, e.Cell, 1).Count;
                if (n > bestN) { best = e; bestN = n; }
            }
            return best;
        }

        private static ProjectileKind ProjectileOf(CombatUnit u)
        {
            if (u.Id == "whelp") return ProjectileKind.Fireball;
            if (u.Def == null) return ProjectileKind.None;
            return u.Def.HasTrait("ranger") ? ProjectileKind.Arrow : ProjectileKind.Bolt;
        }
    }
}
