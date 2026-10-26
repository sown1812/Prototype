using System.Diagnostics;
using System.Text;
using Game.Logic;
using Game.Logic.Tft;

namespace Game.Balance
{
    /// <summary>
    /// <c>combat-eval</c>: đấu các brain giao tranh trên bộ đề cố định (GAME_DESIGN_TFT.md mục 7). Mỗi cặp đội hình (X, Y) và
    /// mỗi cặp brain (i, j) đánh 4 trận đối xứng: i cầm X / j cầm Y và ngược lại, mỗi lần ở cả hai phe – loại được lệch do
    /// đội hình và do phe. Báo tỉ lệ thắng + Wilson CI 95%, Elo (Bradley–Terry), µs mỗi quyết định, độ dài trận.
    /// </summary>
    internal static class CombatEval
    {
        private sealed class TimedBrain : IUnitBrain
        {
            private readonly IUnitBrain _inner;
            public long Calls, Ticks;
            public TimedBrain(IUnitBrain inner) => _inner = inner;

            public UnitAction Decide(CombatUnit self, ICombatState state)
            {
                long t = Stopwatch.GetTimestamp();
                var a = _inner.Decide(self, state);
                Ticks += Stopwatch.GetTimestamp() - t;
                Calls++;
                return a;
            }
        }

        public static IUnitBrain Create(string name) => name switch
        {
            "rule" => new RuleBrain(),
            "utility" => new UtilityBrain(),
            _ => Rl.CombatRlEnv.MakeBrain(name), // rl:<policy.json>
        };

        /// <summary>Đội ngẫu nhiên: <paramref name="size"/> tướng khác nhau, cùng sao, 0–1 đồ ghép mỗi tướng, xếp theo vai trò.</summary>
        public static CombatSetup RandomTeam(IRandom rng, int size, int star, UidSource uids)
        {
            var cat = TftCatalog.Default;
            var pool = cat.Champions.ToList();
            var combined = cat.Items.Where(i => !i.IsComponent).ToList();
            var team = new List<ChampionInstance>();
            for (int k = 0; k < size; k++)
            {
                int i = rng.Next(pool.Count);
                var c = new ChampionInstance(uids.Next(), pool[i], star);
                pool.RemoveAt(i);
                if (rng.Next(2) == 0) c.AddItem(combined[rng.Next(combined.Count)]);
                team.Add(c);
            }
            // Tank trước để giữ ô giữa hàng đầu.
            team = team.OrderBy(c => c.Def.Role == Role.Tank ? 0 : c.Def.Role == Role.Assassin ? 1 : 2).ToList();
            var cells = TftBot.Layout(team);
            var setup = new CombatSetup();
            for (int k = 0; k < team.Count; k++) setup.Add(team[k], cells[k]);
            return setup;
        }

        public static int Main(Args opts, string toolDir)
        {
            var names = opts.Get("brains", "rule,utility").Split(',', StringSplitOptions.RemoveEmptyEntries);
            int pairs = int.Parse(opts.Get("pairs", "200"));
            int seed = int.Parse(opts.Get("seed", "1"));
            int size = int.Parse(opts.Get("size", "8"));
            int star = int.Parse(opts.Get("star", "2"));
            string outDir = opts.Get("out", Path.Combine(toolDir, "runs", "combat-eval-" + string.Join("-", names)));

            // Bộ đề cố định theo seed, không phụ thuộc brain.
            // --real N: cặp đội thật từ N ván 8 bot thay cho đội ngẫu nhiên.
            var set = opts.Has("real") ? RealSet(int.Parse(opts.Get("real", "200")), seed, pairs) : MakeSet(pairs, seed, size, star);
            var sw = Stopwatch.StartNew();
            var r = Evaluate(names.Select(nm => (Func<IUnitBrain>)(() => Create(nm))).ToArray(), set, seed);
            sw.Stop();
            int n = names.Length;
            var (score, games, draws, calls, ticks) = (r.Score, r.Games, r.Draws, r.Calls, r.Ticks);
            long durSum = r.DurSum;
            int durN = r.DurN;

            var elo = Elo(score, games, n);
            // rl:<…/combat-v1/policy.json> → rl:combat-v1, rl:<…/pool/ckpt_300000.json> → rl:pool/ckpt_300000 cho bảng gọn.
            names = names.Select(ShortName).ToArray();
            var inv = System.Globalization.CultureInfo.InvariantCulture;
            var sb = new StringBuilder();
            sb.AppendLine($"# Combat eval – {string.Join(" vs ", names)}");
            sb.AppendLine();
            sb.AppendLine($"{pairs} cặp đội hình ngẫu nhiên ({size} tướng {star}★, 0–1 đồ ghép), 4 trận đối xứng mỗi cặp và mỗi cặp brain (đổi đội, đổi phe), seed {seed}. Hoà tính ½.");
            sb.AppendLine();
            sb.AppendLine("| Brain | Elo | µs/quyết định | Quyết định |");
            sb.AppendLine("|---|---|---|---|");
            for (int i = 0; i < n; i++)
            {
                double us = calls[i] == 0 ? 0 : ticks[i] * 1e6 / Stopwatch.Frequency / calls[i];
                sb.AppendLine($"| {names[i]} | {elo[i].ToString("F0", inv)} | {us.ToString("F2", inv)} | {calls[i]} |");
            }
            sb.AppendLine();
            sb.AppendLine("| Cặp | Trận | Điểm brain trái | Wilson 95% | Hoà |");
            sb.AppendLine("|---|---|---|---|---|");
            for (int i = 0; i < n; i++)
                for (int j = i + 1; j < n; j++)
                {
                    double p = score[i, j] / games[i, j];
                    var (lo, hi) = Wilson(p, games[i, j]);
                    sb.AppendLine($"| {names[i]} vs {names[j]} | {games[i, j]} | {(100 * p).ToString("F1", inv)}% | {(100 * lo).ToString("F1", inv)}–{(100 * hi).ToString("F1", inv)}% | {(100.0 * draws[i, j] / games[i, j]).ToString("F1", inv)}% |");
                }
            sb.AppendLine();
            sb.AppendLine($"Độ dài trận TB {(durN == 0 ? 0 : durSum / 1000.0 / durN).ToString("F1", inv)} giây · {durN} trận trong {sw.Elapsed.TotalSeconds.ToString("F1", inv)} giây.");

            Directory.CreateDirectory(outDir);
            File.WriteAllText(Path.Combine(outDir, "report.md"), sb.ToString());
            Console.WriteLine(sb);
            Console.WriteLine($"→ {outDir}");
            return 0;
        }

        public sealed class EvalResult
        {
            public double[,] Score;
            public int[,] Games, Draws;
            public long[] Calls, Ticks;
            public long DurSum;
            public int DurN;
            /// <summary>Tỉ lệ điểm của brain i trước brain j.</summary>
            public double Rate(int i, int j) => Score[i, j] / Games[i, j];
        }

        public static List<(CombatSetup X, CombatSetup Y)> MakeSet(int pairs, int seed, int size = 8, int star = 2)
        {
            var rng = new SeededRandom(seed);
            var uids = new UidSource();
            var set = new List<(CombatSetup X, CombatSetup Y)>();
            for (int p = 0; p < pairs; p++) set.Add((RandomTeam(rng, size, star, uids), RandomTeam(rng, size, star, uids)));
            return set;
        }

        /// <summary>
        /// Cặp đội của các trận PvP (không tính bóng) trong <paramref name="games"/> ván 8 bot Normal (L0 điều khiển giao tranh),
        /// lấy đều tới tối đa <paramref name="maxPairs"/> cặp. Tướng được chụp sâu (sao, đồ) vì về sau còn gộp sao/lắp đồ.
        /// </summary>
        public static List<(CombatSetup X, CombatSetup Y)> RealSet(int games, int seed, int maxPairs)
        {
            var perGame = new List<(CombatSetup, CombatSetup)>[games];
            Parallel.For(0, games, g =>
            {
                var list = new List<(CombatSetup, CombatSetup)>();
                var match = new TftMatch(new TftMatchSettings { BotCount = TftRules.MaxPlayers }, seed + g);
                while (match.Phase != TftPhase.Ended && match.Round <= TftRun.MaxRounds)
                {
                    foreach (var c in match.EndPrep())
                        if (!c.IsPve && !c.IsGhost && c.SetupA.Entries.Count > 0 && c.SetupB.Entries.Count > 0)
                            list.Add((Copy(c.SetupA), Copy(c.SetupB)));
                    match.FinishRound();
                }
                perGame[g] = list;
            });
            var all = perGame.SelectMany(l => l).ToList();
            if (all.Count <= maxPairs) return all;
            var picked = new List<(CombatSetup, CombatSetup)>(maxPairs);
            for (int i = 0; i < maxPairs; i++) picked.Add(all[(int)((long)i * all.Count / maxPairs)]);
            return picked;
        }

        private static CombatSetup Copy(CombatSetup s)
        {
            var copy = new CombatSetup();
            foreach (var e in s.Entries)
                if (e.Champion != null) copy.Add(ChampionInstance.Restore(e.Uid, e.Champion.Def, e.Champion.Star, e.Champion.Items), e.Cell);
            return copy;
        }

        public static EvalResult Evaluate(Func<IUnitBrain>[] factories, List<(CombatSetup X, CombatSetup Y)> set, int seed)
        {
            int pairs = set.Count;
            int n = factories.Length;
            var score = new double[n, n];
            var games = new int[n, n];
            var draws = new int[n, n];
            long[] calls = new long[n], ticks = new long[n];
            var res = new EvalResult { Score = score, Games = games, Draws = draws, Calls = calls, Ticks = ticks };
            var lk = new object();

            for (int i = 0; i < n; i++)
                for (int j = i + 1; j < n; j++)
                {
                    int bi = i, bj = j;
                    Parallel.For(0, pairs, p =>
                    {
                        var (x, y) = set[p];
                        var bI = new TimedBrain(factories[bi]());
                        var bJ = new TimedBrain(factories[bj]());
                        double s = 0;
                        int d = 0;
                        long dur = 0;
                        // (đội của i, đội của j, i ở phe A?)
                        var games4 = new[] { (x, y, true), (y, x, false), (y, x, true), (x, y, false) };
                        for (int g = 0; g < games4.Length; g++)
                        {
                            var (ti, tj, iIsA) = games4[g];
                            var r = iIsA
                                ? CombatSimulator.Run(ti, tj, bI, bJ, new SeededRandom(seed * 7919 + p * 4 + g), false)
                                : CombatSimulator.Run(tj, ti, bJ, bI, new SeededRandom(seed * 7919 + p * 4 + g), false);
                            int iSide = iIsA ? 0 : 1;
                            if (r.Winner < 0) { s += 0.5; d++; }
                            else if (r.Winner == iSide) s += 1;
                            dur += r.DurationMs;
                        }
                        lock (lk)
                        {
                            score[bi, bj] += s;
                            score[bj, bi] += 4 - s;
                            games[bi, bj] += 4;
                            games[bj, bi] += 4;
                            draws[bi, bj] += d;
                            calls[bi] += bI.Calls; ticks[bi] += bI.Ticks;
                            calls[bj] += bJ.Calls; ticks[bj] += bJ.Ticks;
                            res.DurSum += dur;
                            res.DurN += 4;
                        }
                    });
                }

            return res;
        }

        private static string ShortName(string name)
        {
            if (!name.StartsWith("rl:")) return name;
            string full = Path.GetFullPath(name[3..]);
            string dir = new DirectoryInfo(Path.GetDirectoryName(full)!).Name, stem = Path.GetFileNameWithoutExtension(full);
            return "rl:" + (stem == "policy" ? dir : dir + "/" + stem);
        }

        public static (double Lo, double Hi) Wilson(double p, int n, double z = 1.96)
        {
            if (n == 0) return (0, 1);
            double den = 1 + z * z / n;
            double c = p + z * z / (2 * n);
            double m = z * Math.Sqrt(p * (1 - p) / n + z * z / (4.0 * n * n));
            return ((c - m) / den, (c + m) / den);
        }

        /// <summary>Elo từ Bradley–Terry (thuật toán MM), brain đầu tiên neo ở 1000.</summary>
        public static double[] Elo(double[,] score, int[,] games, int n)
        {
            var g = new double[n];
            for (int i = 0; i < n; i++) g[i] = 1;
            for (int it = 0; it < 500; it++)
                for (int i = 0; i < n; i++)
                {
                    double w = 0, den = 0;
                    for (int j = 0; j < n; j++)
                    {
                        if (j == i || games[i, j] == 0) continue;
                        w += score[i, j];
                        den += games[i, j] / (g[i] + g[j]);
                    }
                    if (den > 0) g[i] = Math.Max(1e-6, w / den);
                }
            var elo = new double[n];
            for (int i = 0; i < n; i++) elo[i] = 1000 + 400 * Math.Log10(g[i] / g[0]);
            return elo;
        }
    }
}
