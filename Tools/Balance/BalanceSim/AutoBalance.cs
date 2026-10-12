using System.Text;
using System.Text.Json;
using Game.Logic;

namespace Game.Balance;

/// <summary>
/// Bộ điều khiển cân bằng nhanh (B5): mỗi vòng chọn vài quân lệch nhất, đổi ±1 chỉ số (hết biên thì chỉnh
/// Value kỹ năng), chạy lại cùng bộ seed (CRN), giữ nếu hàm lỗi giảm. Quân không chỉnh được bằng số → báo "cần sửa thiết kế".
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
    /// <summary>Mỗi chỉ số đổi tối đa ±MaxDelta so với config gốc.</summary>
    public int MaxDelta = 2;
    public int MinSamples = 300;
    public double DrawTarget = 0.10;
    /// <summary>Chỉ giữ thay đổi khi hàm lỗi giảm ít nhất chừng này (chống học thuộc nhiễu của bộ seed).</summary>
    public double MinGain = 0.003;
    /// <summary>Kiểm định cuối trên bộ seed khác (0 = bỏ qua).</summary>
    public int HoldoutGames = 1000;

    private readonly StringBuilder _log = new();
    private readonly HashSet<string> _tabu = new();

    public (BalanceConfig result, string report) Run(BalanceConfig baseCfg, string version)
    {
        var current = Clone(baseCfg);
        current.Version = version;
        var (sumCur, lossCur) = Evaluate(current, "gốc");
        double lossStart = lossCur;
        var noLever = new SortedDictionary<string, string>();

        for (int it = 1; it <= Iterations; it++)
        {
            var moves = Propose(current, baseCfg, sumCur, noLever);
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

            // Cả gói không tốt hơn: thử riêng thay đổi lệch nhất.
            if (moves.Count > 1)
            {
                var single = Clone(current);
                moves[0].Apply(single);
                var (s1, l1) = Evaluate(single, $"vòng {it} (riêng): {moves[0]}");
                if (l1 < lossCur - MinGain)
                {
                    (current, sumCur, lossCur) = (single, s1, l1);
                    foreach (var m in moves.Skip(1)) _tabu.Add(m.Key);
                    Log("  → GIỮ (1 thay đổi)");
                    continue;
                }
            }
            foreach (var m in moves) _tabu.Add(m.Key);
            Log("  → BỎ");
        }

        string holdout = "";
        if (HoldoutGames > 0)
        {
            int seed = Seed, games = Games;
            (Seed, Games) = (Seed + 7_777_777, HoldoutGames);
            var (_, lb) = Evaluate(baseCfg, "kiểm định: gốc");
            var (_, lr) = Evaluate(current, "kiểm định: mới");
            (Seed, Games) = (seed, games);
            holdout = $"Kiểm định trên {HoldoutGames} ván seed khác: gốc {lb:F4} → mới **{lr:F4}** " +
                      (lr < lb ? "(cải thiện thật)" : "(KHÔNG cải thiện – thay đổi có thể chỉ khớp nhiễu, đừng áp)");
        }
        return (current, Report(baseCfg, current, sumCur, lossStart, lossCur, noLever, holdout));
    }

    public (Summary, double) Evaluate(BalanceConfig cfg, string label)
    {
        var sw = System.Diagnostics.Stopwatch.StartNew();
        GhostPool ghosts = AgentFactory.NeedsGhosts(Agents) ? Simulator.BuildGhosts(cfg, Warmup, GhostIters, Agents, Seed) : null;
        var records = Simulator.Run(cfg, Games, Seed, Agents, false, ghosts);
        var s = Summary.Build(records, cfg);
        double loss = Loss(s);
        Log($"[{label}] lỗi {loss:F4} · hoà {s.DrawRate:P1} · lệch: {string.Join(", ", s.Units.Where(u => u.Flag is "MẠNH" or "YẾU").Select(u => $"{u.Name} {u.BattleWinRate:P0}"))} ({sw.Elapsed.TotalSeconds:F0}s)");
        return (s, loss);
    }

    /// <summary>Σ (wr−0.5)² theo quân đủ mẫu + Σ (wr tier−0.5)² + 2·(hoà vượt mục tiêu)².</summary>
    public double Loss(Summary s)
    {
        double l = 0;
        foreach (var u in s.Units)
            if (u.BattleN >= MinSamples) l += Sq(u.BattleWinRate - 0.5);
        foreach (var t in s.TierWinRate.Values) l += Sq(t - 0.5);
        l += 2 * Sq(Math.Max(0, s.DrawRate - DrawTarget));
        return l;
    }

    private List<Move> Propose(BalanceConfig cur, BalanceConfig baseCfg, Summary s, SortedDictionary<string, string> noLever)
    {
        var moves = new List<Move>();
        var flagged = s.Units.Where(u => u.Flag is "MẠNH" or "YẾU")
            .OrderByDescending(u => Math.Abs(u.BattleWinRate - 0.5));
        foreach (var st in flagged)
        {
            if (moves.Count >= UnitsPerStep) break;
            var u = cur.Units.First(x => x.Id == st.Id);
            if (u.Locked) continue;
            var b = baseCfg.Units.First(x => x.Id == st.Id);
            int dir = st.Flag == "MẠNH" ? -1 : 1;
            var m = PickMove(cur, u, b, baseCfg, dir, st.BattleWinRate, out bool triedAll);
            if (m == null)
                noLever[u.Name] = $"{u.Name} ({st.BattleWinRate:P0}) – " + (triedAll ? "đã thử mọi hướng chỉnh số, không cải thiện" : "hết biên chỉnh số");
            else moves.Add(m);
        }
        return moves;
    }

    /// <summary>Mạnh → giảm chỉ số lớn hơn trước; yếu → tăng chỉ số nhỏ hơn trước; hết biên → Value kỹ năng.</summary>
    private Move PickMove(BalanceConfig cur, UnitConfig u, UnitConfig b, BalanceConfig baseCfg, int dir, double wr, out bool triedAll)
    {
        triedAll = false;
        var options = new List<Move>();
        bool atkFirst = dir < 0 ? u.Attack >= u.Health : u.Attack <= u.Health;
        var atk = new Move(u.Id, u.Name, "attack", dir, wr);
        var hp = new Move(u.Id, u.Name, "health", dir, wr);
        if (atkFirst) { options.Add(atk); options.Add(hp); } else { options.Add(hp); options.Add(atk); }

        if (!string.IsNullOrEmpty(u.Ability) && cur.Abilities.TryGetValue(u.Ability, out var ab) && !ab.Locked)
        {
            int step = baseCfg.Abilities[u.Ability].Value >= 10 ? 10 : 1;
            options.Add(new Move(u.Id, u.Name, "ability", dir * step, wr) { AbilityId = u.Ability });
        }

        foreach (var m in options)
        {
            if (_tabu.Contains(m.Key)) { triedAll = true; continue; }
            if (m.Stat == "attack" && Within(u.Attack + dir, b.Attack, 1)) return m;
            if (m.Stat == "health" && Within(u.Health + dir, b.Health, 1)) return m;
            if (m.Stat == "ability")
            {
                int bv = baseCfg.Abilities[m.AbilityId].Value;
                int nv = cur.Abilities[m.AbilityId].Value + m.Delta;
                int step = Math.Abs(m.Delta);
                if (nv >= 1 && Math.Abs(nv - bv) <= MaxDelta * step) return m;
            }
        }
        return null;
    }

    private bool Within(int value, int baseValue, int min) => value >= min && Math.Abs(value - baseValue) <= MaxDelta;

    private string Report(BalanceConfig baseCfg, BalanceConfig result, Summary s, double lossStart, double lossEnd, SortedDictionary<string, string> noLever, string holdout)
    {
        var sb = new StringBuilder();
        sb.AppendLine($"# Auto-balance `{result.Version}`");
        sb.AppendLine();
        sb.AppendLine($"Agents {string.Join(",", Agents)} · {Games} ván/lần đo · seed {Seed} · tối đa ±{MaxDelta}/chỉ số. Hàm lỗi {lossStart:F4} → **{lossEnd:F4}** · hoà {s.DrawRate:P1}.");
        if (holdout != "") sb.AppendLine().AppendLine(holdout);
        sb.AppendLine();
        sb.AppendLine("## Thay đổi đề xuất (so với gốc)");
        sb.AppendLine("| Quân | Trước | Sau | Kỹ năng | Thắng trận sau |");
        sb.AppendLine("|---|---|---|---|---|");
        foreach (var u in result.Units)
        {
            var b = baseCfg.Units.First(x => x.Id == u.Id);
            string abil = "";
            if (!string.IsNullOrEmpty(u.Ability) && result.Abilities.TryGetValue(u.Ability, out var a) && baseCfg.Abilities.TryGetValue(u.Ability, out var ba)
                && (a.Value != ba.Value || a.Count != ba.Count))
                abil = $"`{u.Ability}` value {ba.Value}→{a.Value}";
            if (u.Attack == b.Attack && u.Health == b.Health && abil == "") continue;
            var st = s.Units.FirstOrDefault(x => x.Id == u.Id);
            sb.AppendLine($"| {u.Name} | {b.Attack}/{b.Health} | {u.Attack}/{u.Health} | {abil} | {st?.BattleWinRate:P1} |");
        }
        if (noLever.Count > 0)
        {
            sb.AppendLine();
            sb.AppendLine("## Cần người xem / sửa thiết kế");
            foreach (var n in noLever.Values) sb.AppendLine($"- {n}");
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
        Console.WriteLine(line);
        _log.AppendLine(line);
    }

    private static double Sq(double x) => x * x;

    private static BalanceConfig Clone(BalanceConfig c) =>
        JsonSerializer.Deserialize<BalanceConfig>(JsonSerializer.Serialize(c, BalanceConfig.Json), BalanceConfig.Json);

    private sealed class Move
    {
        public readonly string UnitId, Name, Stat;
        public readonly int Delta;
        public readonly double WinRate;
        public string AbilityId;

        public Move(string unitId, string name, string stat, int delta, double winRate)
        {
            UnitId = unitId;
            Name = name;
            Stat = stat;
            Delta = delta;
            WinRate = winRate;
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
