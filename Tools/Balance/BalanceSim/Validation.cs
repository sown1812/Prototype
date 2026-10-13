using System.Diagnostics;
using System.Text;
using System.Text.Json;
using Game.Logic;

namespace Game.Balance;

/// <summary>
/// Bộ kiểm định tính đúng đắn của hệ thống auto-balance, trước khi tin vào bất kỳ đề xuất nào.
/// Học theo cách Riot kiểm chứng AI cho TFT (GDC 2023 "Simulating Teamfight Tactics"): cho AI chạy trên trường hợp
/// đã biết đáp án và xem nó có phát hiện đúng không. Chưa có dữ liệu người chơi thật nên đáp án được "cài sẵn"
/// (buff/nerf có chủ đích), cộng các phép thử thống kê cho thước đo và bộ tối ưu.
/// </summary>
public sealed class Validation
{
    public int Games = 20000;         // ván cho mỗi phép đo heuristic (~5 s)
    public int Seed = 424242;
    public int Replicates = 8;
    public bool Full;                 // thêm phép thử dùng SearchAgent (chậm)
    public int SearchGames = 600;

    private readonly StringBuilder _md = new();
    private readonly List<(string name, string status)> _results = new();
    private static readonly string[] H = { "heuristic" };

    public string Run(BalanceConfig cfg)
    {
        _md.AppendLine("# Kiểm định auto-balance");
        _md.AppendLine();
        _md.AppendLine($"Config `{cfg.Version}` · {Games} ván/phép đo (heuristic) · seed {Seed}. ĐẠT / CẢNH BÁO / HỎNG theo ngưỡng ghi ở từng mục.");
        _md.AppendLine();

        Step("V1 Tất định", () => Determinism(cfg));
        Step("V2 Công bằng ghế", () => SeatFairness(cfg));
        Step("V3 Nhiễu nền (A/A) và độ trung thực của CI", () => NullTest(cfg));
        Step("V4 Quân nhân bản", () => CloneTest(cfg));
        Step("V5 Hai thước đo khớp nhau", () => MetricAgreement(cfg));
        Step("V6 Phát hiện lệch cài sẵn", () => PlantedDetection(cfg));
        Step("V7 Khôi phục tham số", () => ParameterRecovery(cfg));
        Step("V8 Độ ổn định của bộ tối ưu", () => OptimizerStability(cfg));
        if (Full)
        {
            Step("V9 Thang trình độ bot", () => SkillLadder(cfg));
            Step("V10 Kết luận theo trình độ bot", () => CrossAgent(cfg));
        }

        var head = new StringBuilder();
        head.AppendLine("| Phép thử | Kết quả |");
        head.AppendLine("|---|---|");
        foreach (var (n, s) in _results) head.AppendLine($"| {n} | {s} |");
        return _md.ToString().Replace("<!--TABLE-->", head.ToString());
    }

    private void Step(string name, Func<string> test)
    {
        if (_results.Count == 0) _md.AppendLine("<!--TABLE-->");
        var sw = Stopwatch.StartNew();
        Console.WriteLine($"… {name}");
        _md.AppendLine($"## {name}");
        string status;
        try { status = test(); }
        catch (Exception e) { status = "HỎNG"; _md.AppendLine($"Lỗi: {e.Message}"); }
        _md.AppendLine($"**{status}** ({sw.Elapsed.TotalSeconds:F0}s)");
        _md.AppendLine();
        _results.Add((name, status));
        Console.WriteLine($"   {status} ({sw.Elapsed.TotalSeconds:F0}s)");
    }

    private (MatchRecord[] recs, Summary sum) Measure(BalanceConfig cfg, int games, int seed, bool pairs = false, string[] agents = null)
    {
        agents ??= H;
        GhostPool ghosts = AgentFactory.NeedsGhosts(agents) ? Simulator.BuildGhosts(cfg, 300, 2, agents, seed, quiet: true) : null;
        var recs = Simulator.Run(cfg, games, seed, agents, false, ghosts, collectPairs: pairs);
        return (recs, Summary.Build(recs, cfg));
    }

    // ---------- V1 ----------
    private string Determinism(BalanceConfig cfg)
    {
        string A() => string.Join("\n", Simulator.Run(cfg, 500, Seed, H, true).Select(r => JsonSerializer.Serialize(r, Simulator.JsonLine)));
        bool same = A() == A();
        _md.AppendLine($"Chạy 2 lần 500 ván cùng seed, so từng byte của games.jsonl (kể cả từng trận): {(same ? "giống hệt" : "KHÁC")}.");
        return same ? "ĐẠT" : "HỎNG";
    }

    // ---------- V2 ----------
    private string SeatFairness(BalanceConfig cfg)
    {
        var (_, s) = Measure(cfg, Games, Seed);
        bool ok = true;
        foreach (var (seat, mean) in s.SeatPlacement)
        {
            double ci = s.SeatCi[seat];
            bool fair = Math.Abs(mean - 2.5) <= ci + 0.01;
            ok &= fair;
            _md.AppendLine($"- Ghế {seat}: hạng {mean:F3} ± {ci:F3} {(fair ? "" : "← lệch")}");
        }
        _md.AppendLine("Cùng một bot ở cả 4 ghế thì hạng trung bình mỗi ghế phải ≈ 2.50 (luật ghép cặp, thứ tự ghế, RNG không thiên vị).");
        return ok ? "ĐẠT" : "HỎNG";
    }

    // ---------- V3 ----------
    private string NullTest(BalanceConfig cfg)
    {
        var sums = new List<Summary>();
        for (int r = 0; r < Replicates; r++) sums.Add(Measure(cfg, Games, Seed + 1_000_003 * (r + 1)).sum);
        var ids = sums[0].Units.Where(u => u.BattleN >= 2000).Select(u => u.Id).ToList();

        var ratios = new List<double>();
        var naive = new List<double>();
        int outside = 0, total = 0;
        foreach (var id in ids)
        {
            var wr = sums.Select(s => s.Units.First(u => u.Id == id)).ToList();
            double mean = wr.Average(u => u.BattleWinRate);
            double sd = Math.Sqrt(wr.Sum(u => Sq(u.BattleWinRate - mean)) / (wr.Count - 1));
            double se = wr.Average(u => u.BattleSe);
            double seNaive = wr.Average(u => Math.Sqrt(u.BattleWinRate * (1 - u.BattleWinRate) / u.BattleN));
            ratios.Add(sd / se);
            naive.Add(sd / seNaive);
            foreach (var u in wr)
            {
                total++;
                if (Math.Abs(u.BattleWinRate - mean) > u.BattleCi * Math.Sqrt((double)wr.Count / (wr.Count - 1))) outside++;
            }
        }
        double ratio = Median(ratios), ratioNaive = Median(naive);
        double fp = (double)outside / total;

        var ab = new AutoBalance { UseGlobalTerms = true };
        var losses = sums.Select(ab.Loss).ToList();
        double lMean = losses.Average(), lSd = Math.Sqrt(losses.Sum(l => Sq(l - lMean)) / (losses.Count - 1));

        _md.AppendLine($"{Replicates} lần đo độc lập × {Games} ván, cùng config. Với {ids.Count} quân đủ mẫu:");
        _md.AppendLine($"- Độ dao động thật giữa các lần / sai số chuẩn **theo cụm ván** (đang dùng): trung vị **{ratio:F2}** (lý tưởng 1.0).");
        _md.AppendLine($"- Cùng tỉ số với sai số **nhị thức** (cách tính cũ): {ratioNaive:F2} → CI cũ hẹp hơn thực tế {ratioNaive:F1} lần.");
        _md.AppendLine($"- Tỉ lệ lần đo mà CI 95% không chứa giá trị trung bình chung: **{fp:P1}** (lý tưởng ≈ 5%).");
        _md.AppendLine($"- Hàm lỗi (đã trừ nhiễu) giữa các lần đo: {lMean:F4} ± {lSd:F4} → thay đổi giảm lỗi < {2 * lSd:F4} trên seed khác là chưa phân biệt được với nhiễu.");
        bool ok = ratio is > 0.75 and < 1.35 && fp < 0.10;
        bool warn = ratio is > 0.6 and < 1.6 && fp < 0.15;
        return ok ? "ĐẠT" : warn ? "CẢNH BÁO" : "HỎNG";
    }

    // ---------- V4 ----------
    private string CloneTest(BalanceConfig cfg)
    {
        var (_, baseSum) = Measure(cfg, 2000, Seed);
        var picks = baseSum.Units.Where(u => u.BattleN >= 3000).OrderByDescending(u => u.BattleN).Take(3).Select(u => u.Id).ToList();
        var c = AutoBalance.Clone(cfg);
        foreach (var id in picks)
        {
            var src = c.Units.First(u => u.Id == id);
            c.Units.Add(new UnitConfig
            {
                Id = id + "_clone", Name = src.Name + " (bản sao)", Attack = src.Attack, Health = src.Health,
                Tier = src.Tier, Ability = src.Ability, Zodiac = src.Zodiac,
            });
        }
        var (_, s) = Measure(c, Games, Seed + 17);
        bool ok = true;
        double z = 2.39;   // Bonferroni cho 3 phép so sánh (95% chung)
        foreach (var id in picks)
        {
            var a = s.Units.First(u => u.Id == id);
            var b = s.Units.First(u => u.Id == id + "_clone");
            double d = a.BattleWinRate - b.BattleWinRate, se = Math.Sqrt(Sq(a.BattleSe) + Sq(b.BattleSe));
            bool same = Math.Abs(d) <= z * se;
            ok &= same;
            _md.AppendLine($"- {a.Name}: gốc {a.BattleWinRate:P1} vs bản sao {b.BattleWinRate:P1} (chênh {d:+0.0%;-0.0%}, ngưỡng ±{z * se:P1}) {(same ? "" : "← khác")}");
        }
        _md.AppendLine("Hai quân giống hệt nhau (chỉ khác id) phải có tỉ lệ thắng như nhau trong sai số (ngưỡng hiệu chỉnh Bonferroni cho 3 phép so sánh).");
        return ok ? "ĐẠT" : "HỎNG";
    }

    // ---------- V5 ----------
    private string MetricAgreement(BalanceConfig cfg)
    {
        var (recs, s) = Measure(cfg, Games, Seed + 29, pairs: true);
        var units = s.Units.Where(u => u.BattleN >= 2000).ToList();
        var beta = Strength.Fit(recs, units.Select(u => u.Id).ToList());
        double rho = Strength.Spearman(units.Select(u => u.BattleWinRate).ToList(), units.Select(u => beta[u.Id]).ToList());
        _md.AppendLine($"Tương quan hạng Spearman giữa **tỉ lệ thắng trận** và **hệ số hồi quy logistic** (tách đóng góp riêng của quân khỏi quân đi cùng): **ρ = {rho:F2}** trên {units.Count} quân.");
        var rankWr = units.OrderByDescending(u => u.BattleWinRate).Select((u, i) => (u.Id, i)).ToDictionary(x => x.Id, x => x.i);
        var rankB = units.OrderByDescending(u => beta[u.Id]).Select((u, i) => (u.Id, i)).ToDictionary(x => x.Id, x => x.i);
        var worst = units.OrderByDescending(u => Math.Abs(rankWr[u.Id] - rankB[u.Id])).Take(4);
        _md.AppendLine("Lệch hạng lớn nhất (tỉ lệ thắng bị nhiễu bởi quân đi cùng): " +
                       string.Join(", ", worst.Select(u => $"{u.Name} #{rankWr[u.Id] + 1}→#{rankB[u.Id] + 1}")));
        return rho >= 0.8 ? "ĐẠT" : rho >= 0.6 ? "CẢNH BÁO" : "HỎNG";
    }

    // ---------- V6 + V7 ----------
    /// <summary>Chọn 6 quân đủ mẫu (rải đều theo tier), xen kẽ +1/+1 và −1/−1. Trả config đã cài lệch + danh sách.</summary>
    private (BalanceConfig planted, List<(string id, int dir)> list) Plant(BalanceConfig cfg, Summary baseSum)
    {
        var cand = baseSum.Units.Where(u => u.BattleN >= 3000).OrderBy(u => u.Tier).ThenBy(u => u.Id).ToList();
        var list = new List<(string, int)>();
        var p = AutoBalance.Clone(cfg);
        int step = Math.Max(1, cand.Count / 6);
        for (int i = 0; i < cand.Count && list.Count < 6; i += step)
        {
            var u = p.Units.First(x => x.Id == cand[i].Id);
            int dir = list.Count % 2 == 0 ? 1 : -1;
            if (dir < 0 && (u.Attack <= 1 || u.Health <= 1)) dir = 1;
            u.Attack += dir;
            u.Health += dir;
            list.Add((u.Id, dir));
        }
        return (p, list);
    }

    private string PlantedDetection(BalanceConfig cfg)
    {
        var (rb, b) = Measure(cfg, Games, Seed + 41, pairs: true);
        var (p, list) = Plant(cfg, b);
        var (rs, s) = Measure(p, Games, Seed + 41, pairs: true);
        var ids = b.Units.Where(u => u.BattleN >= 2000).Select(u => u.Id).ToList();
        var betaB = Strength.Fit(rb, ids);
        var betaS = Strength.Fit(rs, ids);
        var planted = list.ToDictionary(x => x.id, x => x.dir);

        int hit = 0, material = 0, others = 0;
        var sigWr = new List<double>(); var noiseWr = new List<double>();
        var sigB = new List<double>(); var noiseB = new List<double>();
        foreach (var id in ids)
        {
            var u = s.Units.First(x => x.Id == id);
            var o = b.Units.First(x => x.Id == id);
            double d = u.BattleWinRate - o.BattleWinRate, se = Math.Sqrt(Sq(u.BattleSe) + Sq(o.BattleSe));
            double db = betaS[id] - betaB[id];
            bool sig = Math.Abs(d) > 1.96 * se;
            if (planted.TryGetValue(id, out int dir))
            {
                bool ok = sig && Math.Sign(d) == dir;
                if (ok) hit++;
                sigWr.Add(dir * d);
                sigB.Add(dir * db);
                _md.AppendLine($"- Cài {(dir > 0 ? "+1/+1" : "−1/−1")} cho **{u.Name}**: thắng trận {o.BattleWinRate:P1} → {u.BattleWinRate:P1} ({d:+0.0%;-0.0%}), hệ số {db:+0.00;-0.00} {(ok ? "phát hiện" : "← BỎ SÓT")}");
            }
            else
            {
                others++;
                noiseWr.Add(Math.Abs(d));
                noiseB.Add(Math.Abs(db));
                if (sig && Math.Abs(d) >= 0.02) material++;
            }
        }
        double aucWr = Auc(sigWr, noiseWr), aucB = Auc(sigB, noiseB);
        _md.AppendLine($"Phát hiện {hit}/{list.Count} quân bị cài lệch (đúng hướng, có ý nghĩa). Quân không bị đụng mà đổi ≥ 2% có ý nghĩa (lan truyền meta): {material}/{others}.");
        _md.AppendLine($"Khả năng tách quân bị cài khỏi quân bị ảnh hưởng ké (AUC, 1.0 = tách hoàn hảo): **thắng trận {aucWr:F2}** · **hệ số hồi quy {aucB:F2}**.");
        _md.AppendLine("Quân không bị đụng vẫn đổi là **liên kết thật giữa các quân** (đối thủ đổi thì tỉ lệ thắng của mình đổi), không phải lỗi đo – V3/V4 đã xác nhận thước đo không thiên lệch. Tiêu chí: phát hiện đủ + tách được (AUC); lan truyền chỉ để tham khảo.");
        bool good = hit >= list.Count - 1 && Math.Max(aucWr, aucB) >= 0.85;
        bool okish = hit >= list.Count - 2 && Math.Max(aucWr, aucB) >= 0.75;
        return good ? "ĐẠT" : okish ? "CẢNH BÁO" : "HỎNG";
    }

    /// <summary>P(tín hiệu > nhiễu) qua mọi cặp.</summary>
    private static double Auc(List<double> signal, List<double> noise)
    {
        if (signal.Count == 0 || noise.Count == 0) return double.NaN;
        double win = 0;
        foreach (var a in signal) foreach (var n in noise) win += a > n ? 1 : a == n ? 0.5 : 0;
        return win / (signal.Count * noise.Count);
    }

    private string ParameterRecovery(BalanceConfig cfg)
    {
        var (_, b) = Measure(cfg, Games, Seed + 53);
        var (p, list) = Plant(cfg, b);
        var statuses = new List<string>();
        foreach (var strategy in new[] { "batch", "greedy", "greedy×3" })
        {
            // Mục tiêu = tỉ lệ thắng của config gốc → bộ tối ưu đúng phải đưa các quân bị cài lệch về đúng chỉ số gốc.
            var ab = new AutoBalance
            {
                Agents = H, Games = Games / 2, Seed = Seed + 53, Iterations = strategy == "batch" ? 10 : 14, UnitsPerStep = 3, MaxDelta = 2,
                Targets = b.Units.ToDictionary(u => u.Id, u => u.BattleWinRate), Band = 0.02,
                UseGlobalTerms = false, HoldoutGames = 0, Quiet = true, MinGain = 0.0005, Strategy = strategy == "batch" ? "batch" : "greedy", GreedyUnits = 6,
                Restarts = strategy == "greedy×3" ? 3 : 1,
            };
            var o = ab.Optimize(p, "recovery");
            _md.AppendLine($"**Chiến lược {strategy}:**");
            int before = Distance(p, cfg), after = Distance(o.Config, cfg);
            int collateral = 0, toward = 0, overshoot = 0;
            foreach (var u in o.Config.Units)
            {
                var orig = cfg.Units.First(x => x.Id == u.Id);
                int d0 = Math.Abs(u.Attack - orig.Attack) + Math.Abs(u.Health - orig.Health);
                var pl = list.FirstOrDefault(x => x.id == u.Id);
                if (pl.id != null)
                {
                    var pu = p.Units.First(x => x.Id == u.Id);
                    int dPl = Math.Abs(pu.Attack - orig.Attack) + Math.Abs(pu.Health - orig.Health);
                    if (d0 < dPl) toward++;
                    if ((u.Attack - orig.Attack) * pl.dir < 0 || (u.Health - orig.Health) * pl.dir < 0) overshoot++;
                    _md.AppendLine($"- {u.Name}: gốc {orig.Attack}/{orig.Health}, cài thành {pu.Attack}/{pu.Health}, đưa về **{u.Attack}/{u.Health}**");
                }
                else if (d0 > 0) { collateral++; _md.AppendLine($"- (không bị cài) {u.Name}: {orig.Attack}/{orig.Health} → {u.Attack}/{u.Health}"); }
            }
            foreach (var (id, a) in o.Config.Abilities)
                if (cfg.Abilities[id].Value != a.Value) { collateral++; _md.AppendLine($"- (kỹ năng) `{id}`: {cfg.Abilities[id].Value} → {a.Value}"); }
            _md.AppendLine($"Kéo về đúng hướng **{toward}/{list.Count}** (vượt quá gốc {overshoot}) · khoảng cách chỉ số tới gốc {before} → {after} · đổi oan **{collateral}** · hàm lỗi {o.LossStart:F4} → {o.LossEnd:F4}.");
            _md.AppendLine();
            statuses.Add(toward == list.Count && overshoot == 0 && collateral <= 1 ? "ĐẠT"
                : toward >= list.Count - 1 && overshoot == 0 && collateral <= 3 ? "CẢNH BÁO" : "HỎNG");
        }
        _md.AppendLine("1 điểm chỉ số ≈ 2–3% tỉ lệ thắng, nên dừng ở nửa đường (đã vào ngưỡng ±2%) là giới hạn độ phân giải của thước đo, không phải sai hướng.");
        return $"batch {statuses[0]} · greedy {statuses[1]} · greedy×3 đồng thuận {statuses[2]}";
    }

    private static int Distance(BalanceConfig a, BalanceConfig b) =>
        a.Units.Sum(u => { var o = b.Units.First(x => x.Id == u.Id); return Math.Abs(u.Attack - o.Attack) + Math.Abs(u.Health - o.Health); });

    // ---------- V8 ----------
    private string OptimizerStability(BalanceConfig cfg)
    {
        var sets = new List<HashSet<string>>();
        var configs = new List<BalanceConfig>();
        for (int r = 0; r < 3; r++)
        {
            var ab = new AutoBalance { Agents = H, Games = Games / 2, Seed = Seed + 900 + r * 101, Iterations = 6, HoldoutGames = 0, Quiet = true };
            var o = ab.Optimize(cfg, "stab");
            configs.Add(o.Config);
            var set = new HashSet<string>(Moves(cfg, o.Config));
            sets.Add(set);
            _md.AppendLine($"- Lần {r + 1}: {(set.Count == 0 ? "(không đổi)" : string.Join(", ", set.OrderBy(x => x)))}");
        }
        var j = new List<double>();
        for (int a = 0; a < 3; a++)
            for (int c = a + 1; c < 3; c++)
            {
                int inter = sets[a].Intersect(sets[c]).Count(), uni = sets[a].Union(sets[c]).Count();
                j.Add(uni == 0 ? 1 : (double)inter / uni);
            }
        var cons = AutoBalance.Consensus(cfg, configs);
        _md.AppendLine($"Độ trùng (Jaccard) trung bình giữa 3 lần chạy với seed khác nhau: **{j.Average():P0}**. Đồng thuận (≥ 2/3 lần): {string.Join(", ", Moves(cfg, cons).DefaultIfEmpty("(không)"))}.");
        _md.AppendLine("Trùng thấp nghĩa là một lần chạy đơn lẻ bị nhiễu dẫn dắt → chỉ nên áp phần đồng thuận (`--restarts 3`).");
        double avg = j.Average();
        return avg >= 0.6 ? "ĐẠT" : avg >= 0.3 ? "CẢNH BÁO (dùng đồng thuận)" : "HỎNG";
    }

    /// <summary>Hướng thay đổi theo quân/chỉ số, vd "rat:health:-".</summary>
    private static IEnumerable<string> Moves(BalanceConfig from, BalanceConfig to)
    {
        foreach (var u in to.Units)
        {
            var b = from.Units.First(x => x.Id == u.Id);
            if (u.Attack != b.Attack) yield return $"{u.Id}:công{(u.Attack > b.Attack ? "+" : "−")}";
            if (u.Health != b.Health) yield return $"{u.Id}:máu{(u.Health > b.Health ? "+" : "−")}";
        }
        foreach (var (id, a) in to.Abilities)
            if (from.Abilities.TryGetValue(id, out var ba) && ba.Value != a.Value) yield return $"{id}{(a.Value > ba.Value ? "+" : "−")}";
    }

    // ---------- V9 ----------
    private string SkillLadder(BalanceConfig cfg)
    {
        var agents = new[] { "random", "heuristic", "search", "heuristic" };
        var (_, s) = Measure(cfg, SearchGames, Seed + 71, agents: agents);
        foreach (var (a, v) in s.AgentPlacement) _md.AppendLine($"- {a}: hạng {v:F2}");
        double r = s.AgentPlacement["random"], h = s.AgentPlacement["heuristic"], se = s.AgentPlacement["search"];
        _md.AppendLine("Trình độ phải tăng dần random < heuristic < search (hạng nhỏ hơn = giỏi hơn). Bot giỏi hơn khai thác được kỹ năng, nên số liệu của nó gần người chơi thật hơn.");
        return r > h && h > se ? "ĐẠT" : "HỎNG";
    }

    // ---------- V10 ----------
    private string CrossAgent(BalanceConfig cfg)
    {
        var (_, hs) = Measure(cfg, Games, Seed + 83);
        var (_, ss) = Measure(cfg, SearchGames * 2, Seed + 83, agents: new[] { "search" });
        var ab = new AutoBalance();
        int both = 0, onlyH = 0, onlyS = 0;
        var lines = new List<string>();
        foreach (var u in ss.Units)
        {
            var h = hs.Units.First(x => x.Id == u.Id);
            int dh = ab.Deviation(h), ds = ab.Deviation(u);
            if (dh == 0 && ds == 0) continue;
            string kind = dh != 0 && dh == ds ? "chắc chắn (cả 2 bot)" : ds != 0 && dh == 0 ? "chỉ bot giỏi thấy" : dh != 0 && ds == 0 ? "chỉ bot yếu thấy (có thể do bot chơi kém)" : "ngược chiều";
            if (dh != 0 && dh == ds) both++; else if (ds != 0) onlyS++; else onlyH++;
            lines.Add($"- {u.Name}: heuristic {h.BattleWinRate:P0}, search {u.BattleWinRate:P0} → {kind}");
        }
        foreach (var l in lines) _md.AppendLine(l);
        _md.AppendLine($"Lệch ở cả hai trình độ: {both} · chỉ bot giỏi: {onlyS} · chỉ bot yếu: {onlyH}. " +
                       "Giống nguyên tắc của Riot: quân mạnh với mọi trình độ mới là vấn đề cân bằng; quân chỉ mạnh khi chơi giỏi là \"quân kỹ thuật\".");
        return "THÔNG TIN";
    }

    private static double Sq(double x) => x * x;
    private static double Median(List<double> v) { var s = v.OrderBy(x => x).ToList(); return s[s.Count / 2]; }
}
