using System.Text;

namespace Game.Balance;

/// <summary>
/// Chỉ số nhanh để đọc ngay sau khi chạy. Hạng trung bình lý tưởng = 2.5 (4 người).
/// Phân tích sâu (hồi quy, SHAP) làm ở B3/B6 bằng Python trên games.jsonl.
/// </summary>
public sealed class Summary
{
    public const double FairPlacement = 2.5;

    public double AvgRounds { get; set; }
    public double DrawRate { get; set; }
    public List<UnitStat> Units { get; set; } = new();
    public SortedDictionary<int, double> TierPlacement { get; set; } = new();
    public SortedDictionary<int, double> TierWinRate { get; set; } = new();
    public SortedDictionary<string, double> AgentPlacement { get; set; } = new();

    public static Summary Build(MatchRecord[] records, BalanceConfig cfg)
    {
        var s = new Summary();
        var final = new Dictionary<string, Acc>();
        var fielded = new Dictionary<string, Acc>();
        var agents = new Dictionary<string, Acc>();
        var battleWr = new Dictionary<string, int[]>();
        long battles = 0, draws = 0, rounds = 0;

        foreach (var m in records)
        {
            battles += m.BattleCount;
            draws += m.Draws;
            rounds += m.Rounds;
            foreach (var (id, v) in m.UnitBattles)
            {
                if (!battleWr.TryGetValue(id, out var t)) battleWr[id] = t = new int[2];
                t[0] += v[0];
                t[1] += v[1];
            }
            foreach (var p in m.Players)
            {
                Get(agents, p.Agent).Add(p.Placement);
                foreach (var id in p.FinalBoard.Select(u => u.Id).Distinct()) Get(final, id).Add(p.Placement);
                // "Đã dùng" = có trên bàn ít nhất 3 vòng – loại quân mua tạm rồi bán.
                foreach (var (id, n) in p.Fielded) if (n >= 3) Get(fielded, id).Add(p.Placement);
            }
        }

        s.AvgRounds = (double)rounds / Math.Max(1, records.Length);
        s.DrawRate = (double)draws / Math.Max(1, battles);
        foreach (var (agent, acc) in agents) s.AgentPlacement[agent] = acc.Mean;

        var tierAcc = new Dictionary<int, Acc>();
        var tierWr = new Dictionary<int, int[]>();
        foreach (var u in cfg.Units.Where(u => u.Enabled && u.Tier >= 1))
        {
            var bw = battleWr.GetValueOrDefault(u.Id) ?? new int[2];
            var f = final.GetValueOrDefault(u.Id) ?? new Acc();
            var d = fielded.GetValueOrDefault(u.Id) ?? new Acc();
            var stat = new UnitStat
            {
                Id = u.Id, Name = u.Name, Tier = u.Tier,
                FinalN = f.N, FinalPlacement = f.Mean, FinalCi = f.Ci95, Top1Rate = f.Top1Rate,
                FieldedN = d.N, FieldedPlacement = d.Mean, FieldedCi = d.Ci95,
                BattleN = bw[0], BattleWinRate = bw[0] == 0 ? double.NaN : (double)bw[1] / bw[0],
            };
            stat.BattleCi = bw[0] == 0 ? double.NaN : 1.96 * Math.Sqrt(stat.BattleWinRate * (1 - stat.BattleWinRate) / bw[0]);
            stat.Flag = Flag(stat.BattleWinRate, stat.BattleCi, stat.BattleN);
            if (!tierWr.TryGetValue(u.Tier, out var tw)) tierWr[u.Tier] = tw = new int[2];
            tw[0] += bw[0];
            tw[1] += bw[1];
            s.Units.Add(stat);
            if (f.N > 0)
            {
                if (!tierAcc.TryGetValue(u.Tier, out var t)) tierAcc[u.Tier] = t = new Acc();
                t.AddWeighted(f.Mean, f.N);
            }
        }
        foreach (var (tier, acc) in tierAcc) s.TierPlacement[tier] = acc.WeightedMean;
        foreach (var (tier, v) in tierWr) if (v[0] > 0) s.TierWinRate[tier] = (double)v[1] / v[0];
        s.Units.Sort((a, b) => b.BattleWinRate.CompareTo(a.BattleWinRate));
        return s;
    }

    /// <summary>Chỉ số chính: tỉ lệ thắng trận khi chỉ một bên có quân. Đánh dấu khi ngoài 45–55% và CI không chứa 50%.</summary>
    private static string Flag(double wr, double ci, int n)
    {
        if (n < 300) return "ít mẫu";
        if (wr - ci > 0.5 && wr > 0.55) return "MẠNH";
        if (wr + ci < 0.5 && wr < 0.45) return "YẾU";
        return "";
    }

    public string ToMarkdown(string version, int games, int seed, string[] agents)
    {
        var sb = new StringBuilder();
        sb.AppendLine($"# Balance run `{version}` – {games} ván, seed {seed}, agents {string.Join(",", agents)}");
        sb.AppendLine();
        sb.AppendLine($"- Số vòng trung bình: {AvgRounds:F1} · Tỉ lệ hoà: {DrawRate:P1}");
        sb.AppendLine($"- Tỉ lệ thắng trận theo tier: {string.Join(" · ", TierWinRate.Select(t => $"T{t.Key} {t.Value:P1}"))}");
        sb.AppendLine($"- Hạng theo tier (đội cuối – lệch do người sống lâu mới có tier cao): {string.Join(" · ", TierPlacement.Select(t => $"T{t.Key} {t.Value:F2}"))}");
        if (AgentPlacement.Count > 1)
            sb.AppendLine($"- Hạng theo agent: {string.Join(" · ", AgentPlacement.Select(a => $"{a.Key} {a.Value:F2}"))}");
        sb.AppendLine();
        sb.AppendLine("**Thắng trận** (chỉ số chính, mục tiêu 45–55%) = tỉ lệ thắng ở các trận chỉ một bên có quân này, bỏ hoà. **Hạng** (1 = tốt, công bằng 2.50) = hạng chung cuộc khi quân có trong đội cuối – lệch theo tier do người sống lâu mới lên tier cao, chỉ nên so trong cùng tier.");
        sb.AppendLine();
        sb.AppendLine("| Quân | Tier | Thắng trận ± CI | n trận | Hạng (đội cuối) | n | Top1 | |");
        sb.AppendLine("|---|---|---|---|---|---|---|---|");
        foreach (var u in Units)
            sb.AppendLine($"| {u.Name} | {u.Tier} | {u.BattleWinRate:P1} ± {u.BattleCi:P1} | {u.BattleN} | {u.FinalPlacement:F2} | {u.FinalN} | {u.Top1Rate:P0} | {u.Flag} |");
        return sb.ToString();
    }

    private static Acc Get(Dictionary<string, Acc> d, string key)
    {
        if (!d.TryGetValue(key, out var a)) d[key] = a = new Acc();
        return a;
    }

    private sealed class Acc
    {
        public int N;
        private double _sum, _sumSq, _wSum, _w;
        private int _top1;

        public void Add(int placement)
        {
            N++;
            _sum += placement;
            _sumSq += (double)placement * placement;
            if (placement == 1) _top1++;
        }

        public void AddWeighted(double value, int weight)
        {
            _wSum += value * weight;
            _w += weight;
        }

        public double Mean => N == 0 ? double.NaN : _sum / N;
        public double WeightedMean => _w == 0 ? double.NaN : _wSum / _w;
        public double Top1Rate => N == 0 ? 0 : (double)_top1 / N;

        public double Ci95
        {
            get
            {
                if (N < 2) return double.NaN;
                double var = (_sumSq - _sum * _sum / N) / (N - 1);
                return 1.96 * Math.Sqrt(var / N);
            }
        }
    }
}

public sealed class UnitStat
{
    public string Id { get; set; }
    public string Name { get; set; }
    public int Tier { get; set; }
    public int FinalN { get; set; }
    public double FinalPlacement { get; set; }
    public double FinalCi { get; set; }
    public double Top1Rate { get; set; }
    public int FieldedN { get; set; }
    public double FieldedPlacement { get; set; }
    public double FieldedCi { get; set; }
    public int BattleN { get; set; }
    public double BattleWinRate { get; set; }
    public double BattleCi { get; set; }
    public string Flag { get; set; }
}
