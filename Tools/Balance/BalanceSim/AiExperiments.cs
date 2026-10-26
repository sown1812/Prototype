using System.Diagnostics;
using System.Globalization;
using System.Text;
using Game.Logic;
using Game.Logic.Tft;

namespace Game.Balance
{
    /// <summary>
    /// <c>ai-experiments</c> (M10): bộ thí nghiệm AI giao tranh cho báo cáo. Ba brain L0 (RuleBrain), L1 (UtilityBrain), L2 (RlBrain).
    ///   A. Vòng tròn trên bộ đề kiểm lại (8 tướng 2★): tỉ lệ thắng từng cặp + Wilson CI, Elo, µs/quyết định.
    ///   B. Theo cỡ đội (1, 2, 3, 5, 8 tướng) và C. theo số sao (1★, 2★, 3★).
    ///   D. Theo vai trò: chỉ tướng một vai trò dùng L1/L2, còn lại L0 – đấu đội toàn L0 (cùng đội hình, đối xứng).
    ///   E. Hành vi theo vai trò (Lx đấu L0): sát thương gây ra/nhận, tỉ lệ sống, bước đi/giây, đòn đánh/giây, số lần dùng kỹ năng.
    ///   F. Ván 8 người thật (TftMatch + bot Normal): 4 ghế dùng Lx, 4 ghế dùng L0 → tỉ lệ top-4 / hạng TB của ghế Lx.
    /// Xuất <c>report.md</c> + CSV (vẽ biểu đồ: <c>py/combat/plots.py</c>).
    /// </summary>
    internal static class AiExperiments
    {
        private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;
        private static readonly Role[] Roles = { Role.Tank, Role.Ranged, Role.Assassin, Role.Support };

        /// <summary>Tướng vai trò <see cref="_role"/> nghe brain nâng cấp, còn lại nghe brain gốc.</summary>
        private sealed class RoleMixBrain : IUnitBrain
        {
            private readonly Role _role;
            private readonly IUnitBrain _upgraded, _base;

            public RoleMixBrain(Role role, IUnitBrain upgraded, IUnitBrain @base)
            {
                _role = role;
                _upgraded = upgraded;
                _base = @base;
            }

            public UnitAction Decide(CombatUnit self, ICombatState state) =>
                self.Role == _role ? _upgraded.Decide(self, state) : _base.Decide(self, state);
        }

        private sealed class Behavior
        {
            public long Units, Survived, DamageDealt, DamageTaken, AliveMs, Moves, Attacks, Casts;
        }

        public static int Run(Args opts, string toolDir)
        {
            int seed = int.Parse(opts.Get("seed", "3"));
            int pairs = int.Parse(opts.Get("pairs", "300"));
            int games = int.Parse(opts.Get("games", "1000"));
            string rl = opts.Get("rl", Path.Combine(toolDir, "models", "combat-l2.json"));
            string outDir = opts.Get("out", Path.Combine(toolDir, "runs", "ai-experiments"));
            Directory.CreateDirectory(outDir);

            var names = new[] { "L0", "L1", "L2" };
            var factories = new Func<IUnitBrain>[] { () => new RuleBrain(), () => new UtilityBrain(), () => CombatEval.Create("rl:" + rl) };
            if (opts.Get("only", "") == "full")
            {
                // Chỉ mục F cho brain --rl (chọn model theo đúng chỉ số ván 8 người).
                var (t4, first, place, n) = FullGames(factories[2], games, seed * 1000);
                var (lo, hi) = CombatEval.Wilson(t4 / (double)n, n);
                Console.WriteLine($"{Path.GetFileName(rl)}: top-4 {Pct(t4 / (double)n)} ({Pct(lo)}–{Pct(hi)}), nhất {Pct(first / (double)n)}, hạng TB {F2(place / (double)n)}");
                return 0;
            }
            var md = new StringBuilder();
            var total = Stopwatch.StartNew();
            md.AppendLine("# Thí nghiệm AI giao tranh (M10)");
            md.AppendLine();
            md.AppendLine($"L0 = RuleBrain, L1 = UtilityBrain, L2 = RlBrain (`{Path.GetFileName(rl)}`). Bộ đề seed {seed} (khác seed 1–2 dùng lúc phát triển/chọn checkpoint). " +
                          "Mỗi cặp đội × cặp brain đánh 4 trận đối xứng (đổi đội, đổi phe), hoà tính ½. Khoảng tin cậy: Wilson 95%.");
            md.AppendLine();

            // A. Vòng tròn
            Console.WriteLine("A. round robin");
            var mainSet = CombatEval.MakeSet(pairs, seed, 8, 2);
            var main = CombatEval.Evaluate(factories, mainSet, seed);
            var elo = CombatEval.Elo(main.Score, main.Games, 3);
            md.AppendLine($"## A. Vòng tròn – {pairs} cặp đội 8 tướng 2★");
            md.AppendLine();
            md.AppendLine("| Brain | Elo (L0 = 1000) | µs/quyết định | Số quyết định |");
            md.AppendLine("|---|---|---|---|");
            var csvA = new StringBuilder("brain,elo,us_per_decision,decisions\n");
            for (int i = 0; i < 3; i++)
            {
                double us = main.Calls[i] == 0 ? 0 : main.Ticks[i] * 1e6 / Stopwatch.Frequency / main.Calls[i];
                md.AppendLine($"| {names[i]} | {F0(elo[i])} | {F2(us)} | {main.Calls[i]} |");
                csvA.AppendLine($"{names[i]},{F0(elo[i])},{F2(us)},{main.Calls[i]}");
            }
            md.AppendLine();
            md.AppendLine("| Cặp | Trận | Điểm brain trái | Wilson 95% | Hoà |");
            md.AppendLine("|---|---|---|---|---|");
            var csvPairs = new StringBuilder("experiment,setting,pair,games,rate,lo,hi,draws\n");
            PairRows(md, csvPairs, "main", "8x2", main, names);
            md.AppendLine();
            File.WriteAllText(Path.Combine(outDir, "elo.csv"), csvA.ToString());

            // B. Cỡ đội
            Console.WriteLine("B. team size");
            md.AppendLine("## B. Theo cỡ đội (2★, 200 cặp mỗi cỡ)");
            md.AppendLine();
            md.AppendLine("| Cỡ đội | L1 vs L0 | L2 vs L0 | L2 vs L1 | Độ dài TB (giây) |");
            md.AppendLine("|---|---|---|---|---|");
            foreach (int size in new[] { 1, 2, 3, 5, 8 })
            {
                var r = CombatEval.Evaluate(factories, CombatEval.MakeSet(200, seed + 100 + size, size, 2), seed);
                md.AppendLine($"| {size} | {Cell(r, 1, 0)} | {Cell(r, 2, 0)} | {Cell(r, 2, 1)} | {F1(r.DurSum / 1000.0 / Math.Max(1, r.DurN))} |");
                PairRows(null, csvPairs, "size", size.ToString(), r, names);
            }
            md.AppendLine();

            // C. Số sao
            Console.WriteLine("C. stars");
            md.AppendLine("## C. Theo số sao (8 tướng, 150 cặp mỗi mức)");
            md.AppendLine();
            md.AppendLine("| Sao | L1 vs L0 | L2 vs L0 | L2 vs L1 | Độ dài TB (giây) |");
            md.AppendLine("|---|---|---|---|---|");
            foreach (int star in new[] { 1, 2, 3 })
            {
                var r = CombatEval.Evaluate(factories, CombatEval.MakeSet(150, seed + 200 + star, 8, star), seed);
                md.AppendLine($"| {star}★ | {Cell(r, 1, 0)} | {Cell(r, 2, 0)} | {Cell(r, 2, 1)} | {F1(r.DurSum / 1000.0 / Math.Max(1, r.DurN))} |");
                PairRows(null, csvPairs, "star", star.ToString(), r, names);
            }
            md.AppendLine();

            // D. Theo vai trò
            Console.WriteLine("D. roles");
            md.AppendLine($"## D. Nâng brain cho một vai trò (còn lại L0) – đấu đội toàn L0, {pairs} cặp 8 tướng 2★");
            md.AppendLine();
            md.AppendLine("Tỉ lệ thắng của đội được nâng cấp. 30 tướng gồm 10 tank, 10 ranged, 5 assassin, 5 support nên đội 8 tướng ngẫu nhiên có trung bình ~2,7 tank, ~2,7 ranged, ~1,3 assassin, ~1,3 support.");
            md.AppendLine();
            md.AppendLine("| Vai trò được nâng | L1 | L2 |");
            md.AppendLine("|---|---|---|");
            var csvRole = new StringBuilder("upgrade,role,games,rate,lo,hi\n");
            foreach (var role in Roles.Cast<Role?>().Append(null))
            {
                var row = new List<string>();
                for (int up = 1; up <= 2; up++)
                {
                    int u = up;
                    Func<IUnitBrain> mix = role == null ? factories[u] : () => new RoleMixBrain(role.Value, factories[u](), new RuleBrain());
                    var r = CombatEval.Evaluate(new[] { mix, factories[0] }, mainSet, seed);
                    double p = r.Rate(0, 1);
                    var (lo, hi) = CombatEval.Wilson(p, r.Games[0, 1]);
                    row.Add($"{Pct(p)} ({Pct(lo)}–{Pct(hi)})");
                    csvRole.AppendLine($"{names[u]},{role?.ToString() ?? "All"},{r.Games[0, 1]},{F4(p)},{F4(lo)},{F4(hi)}");
                }
                md.AppendLine($"| {role?.ToString() ?? "**Cả đội**"} | {row[0]} | {row[1]} |");
            }
            md.AppendLine();
            File.WriteAllText(Path.Combine(outDir, "roles.csv"), csvRole.ToString());

            // E. Hành vi
            Console.WriteLine("E. behavior");
            md.AppendLine($"## E. Hành vi theo vai trò (brain đấu L0, {pairs} cặp × 2 trận, chỉ tính phe của brain)");
            md.AppendLine();
            md.AppendLine("| Brain | Vai trò | Sát thương gây ra | Sát thương nhận | Sống tới cuối | Bước đi/giây | Đòn đánh/giây | Kỹ năng/trận |");
            md.AppendLine("|---|---|---|---|---|---|---|---|");
            var csvBeh = new StringBuilder("brain,role,units,damage_dealt,damage_taken,survival,moves_per_s,attacks_per_s,casts\n");
            for (int b = 0; b < 3; b++)
            {
                var stats = MeasureBehavior(factories[b], factories[0], mainSet, seed);
                foreach (var role in Roles)
                {
                    var s = stats[role];
                    if (s.Units == 0) continue;
                    double sec = Math.Max(1, s.AliveMs) / 1000.0;
                    string[] v =
                    {
                        F0(s.DamageDealt / (double)s.Units), F0(s.DamageTaken / (double)s.Units), Pct(s.Survived / (double)s.Units),
                        F2(s.Moves / sec), F2(s.Attacks / sec), F2(s.Casts / (double)s.Units),
                    };
                    md.AppendLine($"| {names[b]} | {role} | {string.Join(" | ", v)} |");
                    csvBeh.AppendLine($"{names[b]},{role},{s.Units},{string.Join(",", v).Replace("%", "")}");
                }
            }
            md.AppendLine();
            File.WriteAllText(Path.Combine(outDir, "behavior.csv"), csvBeh.ToString());

            // G. Đội hình thật: cặp đội của các trận PvP trong ván 8 bot (đồ, sao, lệch số tướng như ván thật).
            Console.WriteLine("G. real boards");
            var realSet = CombatEval.RealSet(Math.Max(50, pairs / 2), seed + 500, pairs);
            var real = CombatEval.Evaluate(factories, realSet, seed);
            md.AppendLine($"## G. Đội hình thật – {realSet.Count} cặp đội lấy từ trận PvP của ván 8 bot Normal");
            md.AppendLine();
            md.AppendLine("Bộ đề A–E là đội ngẫu nhiên hai bên bằng số tướng, 0–1 đồ. Ở đây là đội bot xây theo tộc/hệ, tới 3 đồ, có 3★ và hai bên thường lệch số tướng.");
            md.AppendLine();
            md.AppendLine("| Cặp | Trận | Điểm brain trái | Wilson 95% | Hoà |");
            md.AppendLine("|---|---|---|---|---|");
            PairRows(md, csvPairs, "real", "bot-boards", real, names);
            md.AppendLine();

            // F. Ván 8 người
            Console.WriteLine("F. full games");
            md.AppendLine($"## F. Ván 8 người (bot Normal, {games} ván mỗi dòng): ghế 0–3 dùng brain thử, ghế 4–7 dùng L0");
            md.AppendLine();
            md.AppendLine("Ghép cặp ngẫu nhiên nên ghế không có lợi thế; dòng L0 vs L0 là đối chứng (kỳ vọng 50%).");
            md.AppendLine();
            md.AppendLine("| Ghế 0–3 | Top-4 | Wilson 95% | Nhất | Hạng TB |");
            md.AppendLine("|---|---|---|---|---|");
            var csvGame = new StringBuilder("brain,seats,top4,lo,hi,first,avg_place\n");
            for (int b = 0; b < 3; b++)
            {
                var (top4, first, place, n) = FullGames(factories[b], games, seed * 1000);
                double p = top4 / (double)n;
                var (lo, hi) = CombatEval.Wilson(p, n);
                md.AppendLine($"| {names[b]} | {Pct(p)} | {Pct(lo)}–{Pct(hi)} | {Pct(first / (double)n)} | {F2(place / (double)n)} |");
                csvGame.AppendLine($"{names[b]},{n},{F4(p)},{F4(lo)},{F4(hi)},{F4(first / (double)n)},{F2(place / (double)n)}");
            }
            md.AppendLine();
            File.WriteAllText(Path.Combine(outDir, "fullgame.csv"), csvGame.ToString());
            File.WriteAllText(Path.Combine(outDir, "pairs.csv"), csvPairs.ToString());

            md.AppendLine($"Tổng thời gian chạy {F1(total.Elapsed.TotalMinutes)} phút. Tái lập: `dotnet run -c Release -- ai-experiments --seed {seed} --pairs {pairs} --games {games}`.");
            File.WriteAllText(Path.Combine(outDir, "report.md"), md.ToString());
            Console.WriteLine(md);
            Console.WriteLine($"→ {outDir}");
            return 0;
        }

        private static void PairRows(StringBuilder md, StringBuilder csv, string exp, string setting, CombatEval.EvalResult r, string[] names)
        {
            for (int i = 0; i < names.Length; i++)
                for (int j = 0; j < i; j++)
                {
                    // Brain mạnh hơn (chỉ số lớn) đứng trái: "L1 vs L0".
                    double p = r.Rate(i, j);
                    var (lo, hi) = CombatEval.Wilson(p, r.Games[i, j]);
                    double d = r.Draws[Math.Min(i, j), Math.Max(i, j)] / (double)r.Games[i, j];
                    md?.AppendLine($"| {names[i]} vs {names[j]} | {r.Games[i, j]} | {Pct(p)} | {Pct(lo)}–{Pct(hi)} | {Pct(d)} |");
                    csv.AppendLine($"{exp},{setting},{names[i]}-{names[j]},{r.Games[i, j]},{F4(p)},{F4(lo)},{F4(hi)},{F4(d)}");
                }
        }

        private static string Cell(CombatEval.EvalResult r, int i, int j)
        {
            double p = r.Rate(i, j);
            var (lo, hi) = CombatEval.Wilson(p, r.Games[i, j]);
            return $"{Pct(p)} ({Pct(lo)}–{Pct(hi)})";
        }

        /// <summary>Brain thử đấu L0, mỗi cặp 2 trận (brain thử ở phe A với đội X, rồi phe B với đội Y). Ghi nhật ký để đếm hành vi.</summary>
        private static Dictionary<Role, Behavior> MeasureBehavior(Func<IUnitBrain> brain, Func<IUnitBrain> opponent,
            List<(CombatSetup X, CombatSetup Y)> set, int seed)
        {
            var total = Roles.ToDictionary(r => r, _ => new Behavior());
            var lk = new object();
            Parallel.For(0, set.Count, p =>
            {
                var local = Roles.ToDictionary(r => r, _ => new Behavior());
                var (x, y) = set[p];
                for (int g = 0; g < 2; g++)
                {
                    bool mineA = g == 0;
                    var mine = mineA ? x : y;
                    var other = mineA ? y : x;
                    var res = mineA
                        ? CombatSimulator.Run(mine, other, brain(), opponent(), new SeededRandom(seed * 7919 + p * 2 + g), true)
                        : CombatSimulator.Run(other, mine, opponent(), brain(), new SeededRandom(seed * 7919 + p * 2 + g), true);
                    var roleOf = mine.Entries.Where(e => e.Champion != null).ToDictionary(e => e.Uid, e => e.Champion.Def.Role);
                    var deathAt = new Dictionary<int, int>();
                    foreach (var e in res.Events)
                    {
                        switch (e.Type)
                        {
                            case CombatEventType.Damage:
                                if (roleOf.TryGetValue(e.Source, out var rs)) local[rs].DamageDealt += e.Amount;
                                if (roleOf.TryGetValue(e.Target, out var rt)) local[rt].DamageTaken += e.Amount;
                                break;
                            case CombatEventType.Move:
                                if (roleOf.TryGetValue(e.Source, out var rm)) local[rm].Moves++;
                                break;
                            case CombatEventType.Attack:
                                if (roleOf.TryGetValue(e.Source, out var ra)) local[ra].Attacks++;
                                break;
                            case CombatEventType.Cast:
                                if (roleOf.TryGetValue(e.Source, out var rc)) local[rc].Casts++;
                                break;
                            case CombatEventType.Death:
                                if (roleOf.ContainsKey(e.Target)) deathAt[e.Target] = e.TimeMs;
                                break;
                        }
                    }
                    foreach (var (uid, role) in roleOf)
                    {
                        var b = local[role];
                        b.Units++;
                        if (deathAt.TryGetValue(uid, out int t)) b.AliveMs += t;
                        else
                        {
                            b.Survived++;
                            b.AliveMs += res.DurationMs;
                        }
                    }
                }
                lock (lk)
                    foreach (var role in Roles)
                    {
                        var a = total[role];
                        var b = local[role];
                        a.Units += b.Units; a.Survived += b.Survived; a.DamageDealt += b.DamageDealt; a.DamageTaken += b.DamageTaken;
                        a.AliveMs += b.AliveMs; a.Moves += b.Moves; a.Attacks += b.Attacks; a.Casts += b.Casts;
                    }
            });
            return total;
        }

        /// <summary>Ván 8 bot Normal; ghế 0–3 dùng brain thử, 4–7 dùng L0. Trả số lần ghế thử vào top-4 / về nhất, tổng hạng, số ghế.</summary>
        private static (int Top4, int First, long Place, int N) FullGames(Func<IUnitBrain> brain, int games, int seed)
        {
            int top4 = 0, first = 0, n = 0;
            long place = 0;
            var lk = new object();
            Parallel.For(0, games, g =>
            {
                var match = new TftMatch(new TftMatchSettings { BotCount = TftRules.MaxPlayers }, seed + g);
                for (int i = 0; i < 4; i++) match.SetBrain(i, brain());
                while (match.Phase != TftPhase.Ended && match.Round <= TftRun.MaxRounds)
                {
                    match.EndPrep();
                    match.FinishRound();
                }
                lock (lk)
                    for (int i = 0; i < 4; i++)
                    {
                        int pl = match.PlayerById(i).Placement;
                        if (pl == 0) pl = 1;
                        n++;
                        place += pl;
                        if (pl <= 4) top4++;
                        if (pl == 1) first++;
                    }
            });
            return (top4, first, place, n);
        }

        private static string Pct(double p) => (100 * p).ToString("F1", Inv) + "%";
        private static string F0(double v) => v.ToString("F0", Inv);
        private static string F1(double v) => v.ToString("F1", Inv);
        private static string F2(double v) => v.ToString("F2", Inv);
        private static string F4(double v) => v.ToString("F4", Inv);
    }
}
