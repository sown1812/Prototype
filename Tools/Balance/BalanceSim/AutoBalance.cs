using System.Text;
using System.Text.Json;
using Game.Logic;

namespace Game.Balance;

/// <summary>
/// Bộ điều khiển cân bằng (B5): mỗi vòng chọn vài quân lệch nhất, đổi ±1 chỉ số (hết biên thì chỉnh Value kỹ năng),
/// chạy lại cùng bộ seed (CRN), giữ nếu hàm lỗi giảm đủ. Chạy nhiều lần với bộ seed khác nhau rồi chỉ giữ thay đổi
/// đa số đồng ý (đồng thuận), cuối cùng kiểm định trên bộ seed chưa dùng. Quân không chỉnh được bằng số → báo người xem.
/// </summary>
public sealed class AutoBalance
{
    public string[] Agents = { "search" };
    public int Games = 600;
    public int Seed = 1;
    public int Warmup = 300;
    public int GhostIters = 2;
    public int Iterations = 5;
    public int UnitsPerStep = 4;
    /// <summary>Mỗi chỉ số đổi tối đa ±MaxDelta so với config xuất phát.</summary>
    public int MaxDelta = 2;
    public double DrawTarget = 0.10;
    /// <summary>Quân được coi là lệch khi |wr − mục tiêu| > Band và vượt CI 95%.</summary>
    public double Band = 0.05;
    /// <summary>Chỉ giữ thay đổi khi hàm lỗi giảm ít nhất chừng này.</summary>
    public double MinGain = 0.003;
    /// <summary>Kiểm định cuối trên bộ seed khác (0 = bỏ qua).</summary>
    public int HoldoutGames = 1000;
    /// <summary>Số lần chạy độc lập (seed khác nhau) để lấy đồng thuận. 1 = không đồng thuận.</summary>
    public int Restarts = 1;
    /// <summary>Tỉ lệ thắng mục tiêu theo quân (mặc định 0.5). Dùng cho kiểm định khôi phục tham số.</summary>
    public Dictionary<string, double> Targets;
    /// <summary>Tính thêm lệch theo tier và tỉ lệ hoà vào hàm lỗi.</summary>
    public bool UseGlobalTerms = true;
    public bool Quiet;
    /// <summary>
    /// "batch": mỗi vòng đổi cùng lúc vài quân lệch nhất (nhanh). "greedy": thử riêng từng thay đổi của GreedyUnits quân
    /// lệch nhất, chọn thay đổi làm TỔNG lỗi giảm nhiều nhất – ưu tiên nguyên nhân gốc thay vì quân chỉ bị ảnh hưởng ké.
    /// </summary>
    public string Strategy = "batch";
    public int GreedyUnits = 5;

    private readonly StringBuilder _log = new();

    public sealed class Outcome
    {
        public BalanceConfig Config;
        public double LossStart, LossEnd, NoiseFloor;
        public Summary Summary;
        public SortedDictionary<string, string> NeedsDesign = new();
        public string Holdout = "";
        public bool HoldoutImproved = true;
        public List<string> RestartChanges = new();
    }

    public (BalanceConfig result, string report) Run(BalanceConfig start, string version)
    {
        var o = Optimize(start, version);
        return (o.Config, Report(start, o));
    }

    public Outcome Optimize(BalanceConfig start, string version)
    {
        var runs = new List<Outcome>();
        int seed0 = Seed;
        for (int r = 0; r < Math.Max(1, Restarts); r++)
        {
            Seed = seed0 + r * 101;
            if (Restarts > 1) Log($"=== Lần chạy {r + 1}/{Restarts} (seed {Seed}) ===");
            runs.Add(OptimizeOnce(start, version));
        }
        Seed = seed0;

        Outcome result;
        if (runs.Count == 1) result = runs[0];
        else
        {
            var consensus = Consensus(start, runs.Select(x => x.Config).ToList());
            consensus.Version = version;
            var (s, l) = Evaluate(consensus, "đồng thuận");
            result = new Outcome { Config = consensus, LossStart = runs[0].LossStart, LossEnd = l, Summary = s, NoiseFloor = s.NoiseFloor };
            foreach (var run in runs)
            {
                result.RestartChanges.Add(string.Join(", ", Diff(start, run.Config)));
                foreach (var (k, v) in run.NeedsDesign) result.NeedsDesign[k] = v;
            }
        }

        if (HoldoutGames > 0)
        {
            int games = Games;
            (Seed, Games) = (seed0 + 7_777_777, HoldoutGames);
            var (_, lb) = Evaluate(start, "kiểm định: xuất phát");
            var (_, lr) = Evaluate(result.Config, "kiểm định: mới");
            (Seed, Games) = (seed0, games);
            result.HoldoutImproved = lr < lb;
            result.Holdout = $"Kiểm định trên {HoldoutGames} ván seed chưa dùng: xuất phát {lb:F4} → mới **{lr:F4}** " +
                             (lr < lb ? "(cải thiện thật)" : "(KHÔNG cải thiện – thay đổi có thể chỉ khớp nhiễu, đừng áp)");
        }
        return result;
    }

    private Outcome OptimizeOnce(BalanceConfig start, string version)
    {
        var o = new Outcome();
        var current = Clone(start);
        current.Version = version;
        var tabu = new HashSet<string>();
        var (sumCur, lossCur) = Evaluate(current, "xuất phát");
        o.LossStart = lossCur;

        for (int it = 1; it <= Iterations; it++)
        {
            if (Strategy == "greedy")
            {
                var cands = new List<Move>();
                foreach (var st in sumCur.Units.Where(u => Deviation(u) != 0).OrderByDescending(u => Math.Abs(u.BattleWinRate - Target(u.Id))).Take(GreedyUnits))
                {
                    var u = current.Units.First(x => x.Id == st.Id);
                    if (u.Locked) continue;
                    var valid = ValidMoves(current, u, start.Units.First(x => x.Id == st.Id), start, Deviation(st));
                    if (valid.Count == 0) o.NeedsDesign[u.Name] = $"{u.Name} ({st.BattleWinRate:P0}) – hết biên chỉnh số";
                    cands.AddRange(valid);
                }
                if (cands.Count == 0) { Log($"Vòng {it}: không còn quân lệch chỉnh được – dừng."); break; }
                (Move m, BalanceConfig c, Summary s, double l) best = (null, null, null, double.MaxValue);
                foreach (var m in cands)
                {
                    var c = Clone(current);
                    m.Apply(c);
                    var (s, l) = Evaluate(c, $"vòng {it} thử: {m}");
                    if (l < best.l) best = (m, c, s, l);
                }
                if (best.l < lossCur - MinGain)
                {
                    (current, sumCur, lossCur) = (best.c, best.s, best.l);
                    Log($"  → GIỮ {best.m}");
                    continue;
                }
                Log($"Vòng {it}: không thay đổi nào giảm lỗi đủ ({MinGain}) – dừng.");
                break;
            }

            var moves = Propose(current, start, sumCur, o.NeedsDesign, tabu);
            if (moves.Count == 0)
            {
                Log($"Vòng {it}: không còn quân lệch chỉnh được – dừng.");
                break;
            }

            var cand = Clone(current);
            foreach (var m in moves) m.Apply(cand);
            var (sumCand, lossCand) = Evaluate(cand, $"vòng {it}: {string.Join(", ", moves)}");
            if (lossCand < lossCur - MinGain)
            {
                (current, sumCur, lossCur) = (cand, sumCand, lossCand);
                Log($"  → GIỮ ({moves.Count} thay đổi)");
                continue;
            }

            if (moves.Count > 1)
            {
                var single = Clone(current);
                moves[0].Apply(single);
                var (s1, l1) = Evaluate(single, $"vòng {it} (riêng): {moves[0]}");
                if (l1 < lossCur - MinGain)
                {
                    (current, sumCur, lossCur) = (single, s1, l1);
                    foreach (var m in moves.Skip(1)) tabu.Add(m.Key);
                    Log("  → GIỮ (1 thay đổi)");
                    continue;
                }
            }
            foreach (var m in moves) tabu.Add(m.Key);
            Log("  → BỎ");
        }

        o.Config = current;
        o.Summary = sumCur;
        o.LossEnd = lossCur;
        o.NoiseFloor = sumCur.NoiseFloor;
        return o;
    }

    public (Summary, double) Evaluate(BalanceConfig cfg, string label)
    {
        var sw = System.Diagnostics.Stopwatch.StartNew();
        GhostPool ghosts = AgentFactory.NeedsGhosts(Agents) ? Simulator.BuildGhosts(cfg, Warmup, GhostIters, Agents, Seed, Quiet) : null;
        var records = Simulator.Run(cfg, Games, Seed, Agents, false, ghosts);
        var s = Summary.Build(records, cfg);
        double loss = Loss(s);
        var dev = s.Units.Where(u => Deviation(u) != 0).Select(u => $"{u.Name} {u.BattleWinRate:P0}");
        Log($"[{label}] lỗi {loss:F4} · hoà {s.DrawRate:P1} · lệch: {string.Join(", ", dev)} ({sw.Elapsed.TotalSeconds:F0}s)");
        return (s, loss);
    }

    public double Target(string unitId) => Targets != null && Targets.TryGetValue(unitId, out var t) ? t : 0.5;

    /// <summary>
    /// Σ [(wr − mục tiêu)² − SE²] theo quân đủ mẫu (trừ phần lệch do nhiễu mẫu → ≈ 0 khi đã cân bằng),
    /// + (tuỳ chọn) Σ (wr tier − 0.5)² + 2·(hoà vượt mục tiêu)².
    /// </summary>
    public double Loss(Summary s)
    {
        double l = 0;
        foreach (var u in s.Units)
            if (u.BattleN >= Summary.MinSamples && !double.IsNaN(u.BattleSe))
                l += Sq(u.BattleWinRate - Target(u.Id)) - Sq(u.BattleSe);
        if (UseGlobalTerms)
        {
            foreach (var t in s.TierWinRate.Values) l += Sq(t - 0.5);
            l += 2 * Sq(Math.Max(0, s.DrawRate - DrawTarget));
        }
        return l;
    }

    /// <summary>−1 = mạnh hơn mục tiêu (cần giảm), +1 = yếu hơn, 0 = trong ngưỡng hoặc chưa chắc.</summary>
    public int Deviation(UnitStat u)
    {
        if (u.BattleN < Summary.MinSamples || double.IsNaN(u.BattleWinRate)) return 0;
        double d = u.BattleWinRate - Target(u.Id);
        if (Math.Abs(d) <= Band || Math.Abs(d) <= u.BattleCi) return 0;
        return d > 0 ? -1 : 1;
    }

    private List<Move> Propose(BalanceConfig cur, BalanceConfig start, Summary s, SortedDictionary<string, string> needsDesign, HashSet<string> tabu)
    {
        var moves = new List<Move>();
        var flagged = s.Units.Where(u => Deviation(u) != 0)
            .OrderByDescending(u => Math.Abs(u.BattleWinRate - Target(u.Id)));
        foreach (var st in flagged)
        {
            if (moves.Count >= UnitsPerStep) break;
            var u = cur.Units.First(x => x.Id == st.Id);
            if (u.Locked) continue;
            var b = start.Units.First(x => x.Id == st.Id);
            var m = PickMove(cur, u, b, start, Deviation(st), tabu, out bool triedAll);
            if (m == null)
                needsDesign[u.Name] = $"{u.Name} ({st.BattleWinRate:P0}) – " + (triedAll ? "đã thử mọi hướng chỉnh số, không cải thiện" : "hết biên chỉnh số");
            else moves.Add(m);
        }
        return moves;
    }

    /// <summary>Mạnh → giảm chỉ số lớn hơn trước; yếu → tăng chỉ số nhỏ hơn trước; hết biên → Value kỹ năng.</summary>
    private Move PickMove(BalanceConfig cur, UnitConfig u, UnitConfig b, BalanceConfig start, int dir, HashSet<string> tabu, out bool triedAll)
    {
        triedAll = false;
        var options = new List<Move>();
        bool atkFirst = dir < 0 ? u.Attack >= u.Health : u.Attack <= u.Health;
        var atk = new Move(u.Id, u.Name, "attack", dir);
        var hp = new Move(u.Id, u.Name, "health", dir);
        if (atkFirst) { options.Add(atk); options.Add(hp); } else { options.Add(hp); options.Add(atk); }

        if (!string.IsNullOrEmpty(u.Ability) && cur.Abilities.TryGetValue(u.Ability, out var ab) && !ab.Locked)
        {
            int step = start.Abilities[u.Ability].Value >= 10 ? 10 : 1;
            options.Add(new Move(u.Id, u.Name, "ability", dir * step) { AbilityId = u.Ability });
        }

        foreach (var m in options)
        {
            if (tabu.Contains(m.Key)) { triedAll = true; continue; }
            if (m.Stat == "attack" && Within(u.Attack + dir, b.Attack)) return m;
            if (m.Stat == "health" && Within(u.Health + dir, b.Health)) return m;
            if (m.Stat == "ability")
            {
                int bv = start.Abilities[m.AbilityId].Value;
                int nv = cur.Abilities[m.AbilityId].Value + m.Delta;
                if (nv >= 1 && Math.Abs(nv - bv) <= MaxDelta * Math.Abs(m.Delta)) return m;
            }
        }
        return null;
    }

    /// <summary>Mọi thay đổi ±1 hợp lệ theo hướng dir cho quân u (công, máu, Value kỹ năng).</summary>
    private List<Move> ValidMoves(BalanceConfig cur, UnitConfig u, UnitConfig b, BalanceConfig start, int dir)
    {
        var list = new List<Move>();
        if (Within(u.Attack + dir, b.Attack)) list.Add(new Move(u.Id, u.Name, "attack", dir));
        if (Within(u.Health + dir, b.Health)) list.Add(new Move(u.Id, u.Name, "health", dir));
        if (!string.IsNullOrEmpty(u.Ability) && cur.Abilities.TryGetValue(u.Ability, out var ab) && !ab.Locked)
        {
            int bv = start.Abilities[u.Ability].Value;
            int step = bv >= 10 ? 10 : 1;
            int nv = ab.Value + dir * step;
            if (nv >= 1 && Math.Abs(nv - bv) <= MaxDelta * step) list.Add(new Move(u.Id, u.Name, "ability", dir * step) { AbilityId = u.Ability });
        }
        return list;
    }

    private bool Within(int value, int startValue) => value >= 1 && Math.Abs(value - startValue) <= MaxDelta;

    /// <summary>Giữ thay đổi mà quá nửa số lần chạy đồng ý về hướng; độ lớn = trung vị các lần đồng ý (làm tròn về 0).</summary>
    public static BalanceConfig Consensus(BalanceConfig start, List<BalanceConfig> runs)
    {
        var result = Clone(start);
        int need = runs.Count / 2 + 1;
        int Agree(List<int> deltas)
        {
            foreach (int sign in new[] { -1, 1 })
            {
                var same = deltas.Where(d => Math.Sign(d) == sign).OrderBy(d => Math.Abs(d)).ToList();
                if (same.Count >= need) return same[(same.Count - 1) / 2];
            }
            return 0;
        }
        foreach (var u in result.Units)
        {
            var b = start.Units.First(x => x.Id == u.Id);
            u.Attack = b.Attack + Agree(runs.Select(r => r.Units.First(x => x.Id == u.Id).Attack - b.Attack).ToList());
            u.Health = b.Health + Agree(runs.Select(r => r.Units.First(x => x.Id == u.Id).Health - b.Health).ToList());
        }
        foreach (var (id, a) in result.Abilities)
        {
            int bv = start.Abilities[id].Value;
            a.Value = bv + Agree(runs.Select(r => r.Abilities[id].Value - bv).ToList());
        }
        return result;
    }

    /// <summary>Danh sách thay đổi so với gốc, dạng "Tên 3/4→3/3", "`kỹ năng` 2→1".</summary>
    public static List<string> Diff(BalanceConfig from, BalanceConfig to)
    {
        var list = new List<string>();
        foreach (var u in to.Units)
        {
            var b = from.Units.First(x => x.Id == u.Id);
            if (u.Attack != b.Attack || u.Health != b.Health) list.Add($"{u.Name} {b.Attack}/{b.Health}→{u.Attack}/{u.Health}");
        }
        foreach (var (id, a) in to.Abilities)
            if (from.Abilities.TryGetValue(id, out var ba) && ba.Value != a.Value) list.Add($"`{id}` {ba.Value}→{a.Value}");
        return list;
    }

    private string Report(BalanceConfig start, Outcome o)
    {
        var sb = new StringBuilder();
        var s = o.Summary;
        sb.AppendLine($"# Auto-balance `{o.Config.Version}`");
        sb.AppendLine();
        sb.AppendLine($"Agents {string.Join(",", Agents)} · chiến lược {Strategy} · {Games} ván/lần đo · seed {Seed} · {Restarts} lần chạy đồng thuận · tối đa ±{MaxDelta}/chỉ số · ngưỡng ±{Band:P0}.");
        sb.AppendLine($"Hàm lỗi (đã trừ nhiễu) {o.LossStart:F4} → **{o.LossEnd:F4}** · hoà {s.DrawRate:P1}.");
        if (o.Holdout != "") sb.AppendLine().AppendLine(o.Holdout);
        if (o.RestartChanges.Count > 0)
        {
            sb.AppendLine().AppendLine("## Đề xuất của từng lần chạy");
            for (int i = 0; i < o.RestartChanges.Count; i++) sb.AppendLine($"{i + 1}. {o.RestartChanges[i]}");
        }
        sb.AppendLine();
        sb.AppendLine("## Thay đổi đề xuất (so với xuất phát)");
        sb.AppendLine("| Quân | Trước | Sau | Kỹ năng | Thắng trận sau ± CI |");
        sb.AppendLine("|---|---|---|---|---|");
        foreach (var u in o.Config.Units)
        {
            var b = start.Units.First(x => x.Id == u.Id);
            string abil = "";
            if (!string.IsNullOrEmpty(u.Ability) && o.Config.Abilities.TryGetValue(u.Ability, out var a) && start.Abilities.TryGetValue(u.Ability, out var ba)
                && a.Value != ba.Value)
                abil = $"`{u.Ability}` value {ba.Value}→{a.Value}";
            if (u.Attack == b.Attack && u.Health == b.Health && abil == "") continue;
            var st = s.Units.FirstOrDefault(x => x.Id == u.Id);
            sb.AppendLine($"| {u.Name} | {b.Attack}/{b.Health} | {u.Attack}/{u.Health} | {abil} | {st?.BattleWinRate:P1} ± {st?.BattleCi:P1} |");
        }
        var still = s.Units.Where(u => Deviation(u) != 0).Select(u => $"{u.Name} {u.BattleWinRate:P0}").ToList();
        if (still.Count > 0) sb.AppendLine().AppendLine($"Còn lệch sau đề xuất: {string.Join(", ", still)}.");
        if (o.NeedsDesign.Count > 0)
        {
            sb.AppendLine();
            sb.AppendLine("## Cần người xem / sửa thiết kế");
            foreach (var n in o.NeedsDesign.Values) sb.AppendLine($"- {n}");
        }
        sb.AppendLine();
        sb.AppendLine("## Nhật ký");
        sb.AppendLine("```");
        sb.Append(_log);
        sb.AppendLine("```");
        return sb.ToString();
    }

    private void Log(string line)
    {
        if (!Quiet) Console.WriteLine(line);
        _log.AppendLine(line);
    }

    private static double Sq(double x) => x * x;

    public static BalanceConfig Clone(BalanceConfig c) =>
        JsonSerializer.Deserialize<BalanceConfig>(JsonSerializer.Serialize(c, BalanceConfig.Json), BalanceConfig.Json);

    private sealed class Move
    {
        public readonly string UnitId, Name, Stat;
        public readonly int Delta;
        public string AbilityId;

        public Move(string unitId, string name, string stat, int delta)
        {
            UnitId = unitId;
            Name = name;
            Stat = stat;
            Delta = delta;
        }

        public string Key => $"{UnitId}:{Stat}:{Math.Sign(Delta)}";

        public void Apply(BalanceConfig cfg)
        {
            var u = cfg.Units.First(x => x.Id == UnitId);
            if (Stat == "attack") u.Attack += Delta;
            else if (Stat == "health") u.Health += Delta;
            else cfg.Abilities[AbilityId].Value += Delta;
        }

        public override string ToString() =>
            $"{Name} {(Stat == "attack" ? "công" : Stat == "health" ? "máu" : "kỹ năng")} {(Delta > 0 ? "+" : "")}{Delta}";
    }
}
