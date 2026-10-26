using System.Diagnostics;
using System.Text;
using System.Text.Json;
using Game.Logic;
using Game.Logic.Tft;

namespace Game.Balance
{
    /// <summary>Một ván 8 bot: hạng, máu, đội cuối và tộc/hệ đang kích hoạt của từng người, số vòng, số trận hoà.</summary>
    public sealed class TftGameRecord
    {
        public int Seed { get; set; }
        public int Rounds { get; set; }
        public int PvpFights { get; set; }
        public int Draws { get; set; }
        public long CombatMs { get; set; }
        public int Combats { get; set; }
        public List<TftSeat> Seats { get; set; } = new();
    }

    public sealed class TftSeat
    {
        public int Id { get; set; }
        public string Difficulty { get; set; }
        public int Placement { get; set; }
        public int Level { get; set; }
        /// <summary>Đội trên sân lúc bị loại / kết thúc: "id:sao".</summary>
        public List<string> Board { get; set; } = new();
        public List<string> Traits { get; set; } = new();
    }

    /// <summary>
    /// <c>run</c> bản TFT: chạy ván 8 bot song song bằng đúng code Logic (ván i dùng seed + i), xuất games.jsonl + summary.md:
    /// tỉ lệ top-4 / hạng TB theo tướng, tộc/hệ và mức bot; độ dài ván; tỉ lệ hoà.
    /// </summary>
    internal static class TftRun
    {
        public const int MaxRounds = 80;

        public static TftGameRecord PlayOne(int seed, BotDifficulty[] seats)
        {
            var match = new TftMatch(new TftMatchSettings { BotCount = TftRules.MaxPlayers }, seed);
            for (int i = 0; i < match.Players.Count; i++)
                match.SetAgent(i, new TftBot(seats[i % seats.Length], new SeededRandom(seed * 31 + i)));

            var rec = new TftGameRecord { Seed = seed };
            var finalBoards = new Dictionary<int, TftSeat>();
            while (match.Phase != TftPhase.Ended && match.Round <= MaxRounds)
            {
                // Chụp đội từ setup của trận (sau khi bot xếp và tự điền sân): người bị loại bị trả tướng về kho ngay sau đó.
                var before = new Dictionary<int, TftSeat>();
                foreach (var c in match.EndPrep())
                {
                    rec.Combats++;
                    rec.CombatMs += c.Result.DurationMs;
                    Capture(match, c.PlayerA, c.SetupA, before);
                    if (c.IsPve) continue;
                    if (!c.IsGhost) Capture(match, c.PlayerB, c.SetupB, before);
                    rec.PvpFights++;
                    if (c.Result.Winner < 0) rec.Draws++;
                }
                foreach (int id in match.FinishRound().Eliminated) finalBoards[id] = before[id];
            }
            rec.Rounds = match.Round;

            foreach (var p in match.Players)
            {
                var seat = finalBoards.TryGetValue(p.Id, out var s) ? s : Snapshot(p);
                seat.Difficulty = seats[p.Id % seats.Length].ToString();
                seat.Placement = p.Placement == 0 ? 1 : p.Placement;
                rec.Seats.Add(seat);
            }
            return rec;
        }

        private static void Capture(TftMatch match, int id, CombatSetup setup, Dictionary<int, TftSeat> before)
        {
            var seat = new TftSeat { Id = id, Level = match.PlayerById(id).Level };
            var defs = new List<ChampionDef>();
            foreach (var e in setup.Entries)
            {
                if (e.Champion == null) continue;
                seat.Board.Add($"{e.Champion.Def.Id}:{e.Champion.Star}");
                defs.Add(e.Champion.Def);
            }
            foreach (var t in TraitCounter.Count(defs)) if (t.IsActive) seat.Traits.Add($"{t.Trait.Id}:{t.ActiveThreshold}");
            before[id] = seat;
        }

        private static TftSeat Snapshot(TftPlayer p)
        {
            var seat = new TftSeat { Id = p.Id, Level = p.Level };
            var defs = new List<ChampionDef>();
            foreach (var c in p.Board.Values)
            {
                seat.Board.Add($"{c.Def.Id}:{c.Star}");
                defs.Add(c.Def);
            }
            seat.Board.Sort(StringComparer.Ordinal);
            foreach (var t in TraitCounter.Count(defs)) if (t.IsActive) seat.Traits.Add($"{t.Trait.Id}:{t.ActiveThreshold}");
            return seat;
        }

        public static BotDifficulty[] ParseSeats(string s) => s switch
        {
            "mixed" => new[] { BotDifficulty.Easy, BotDifficulty.Normal, BotDifficulty.Hard, BotDifficulty.Normal },
            _ => s.Split(',').Select(x => Enum.Parse<BotDifficulty>(x, true)).ToArray(),
        };

        public static int Main(Args opts, string toolDir)
        {
            int games = int.Parse(opts.Get("games", "500"));
            int seed = int.Parse(opts.Get("seed", "1"));
            string bots = opts.Get("bots", "normal");
            var seats = ParseSeats(bots);
            string outDir = opts.Get("out", Path.Combine(toolDir, "runs", "tft-" + bots.Replace(',', '-')));

            var sw = Stopwatch.StartNew();
            var records = new TftGameRecord[games];
            Parallel.For(0, games, i => records[i] = PlayOne(seed + i, seats));
            sw.Stop();

            Directory.CreateDirectory(outDir);
            var json = new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase };
            using (var w = new StreamWriter(Path.Combine(outDir, "games.jsonl")))
                foreach (var r in records) w.WriteLine(JsonSerializer.Serialize(r, json));
            string md = Summarize(records, games, seed, bots, sw.Elapsed.TotalSeconds);
            File.WriteAllText(Path.Combine(outDir, "summary.md"), md);
            Console.WriteLine(md);
            Console.WriteLine($"→ {outDir}");
            return 0;
        }

        private sealed class Tally
        {
            public int N, Top4, Wins;
            public long PlaceSum;
            public void Add(int place)
            {
                N++;
                PlaceSum += place;
                if (place <= 4) Top4++;
                if (place == 1) Wins++;
            }
        }

        public static string Summarize(TftGameRecord[] records, int games, int seed, string bots, double seconds)
        {
            var byChamp = new Dictionary<string, Tally>();
            var byTrait = new Dictionary<string, Tally>();
            var byDiff = new Dictionary<string, Tally>();
            foreach (var r in records)
                foreach (var s in r.Seats)
                {
                    Get(byDiff, s.Difficulty).Add(s.Placement);
                    foreach (var id in s.Board.Select(b => b.Split(':')[0]).Distinct()) Get(byChamp, id).Add(s.Placement);
                    foreach (var t in s.Traits) Get(byTrait, t).Add(s.Placement);
                }

            var sb = new StringBuilder();
            var inv = System.Globalization.CultureInfo.InvariantCulture;
            sb.AppendLine($"# TFT – {games} ván 8 bot ({bots}), seed {seed}");
            sb.AppendLine();
            int pvp = records.Sum(r => r.PvpFights), draws = records.Sum(r => r.Draws), combats = records.Sum(r => r.Combats);
            sb.AppendLine($"- Số vòng TB: **{records.Average(r => r.Rounds).ToString("F1", inv)}** (min {records.Min(r => r.Rounds)}, max {records.Max(r => r.Rounds)})");
            sb.AppendLine($"- Trận PvP hoà: **{(pvp == 0 ? 0 : 100.0 * draws / pvp).ToString("F1", inv)}%** ({draws}/{pvp})");
            sb.AppendLine($"- Độ dài giao tranh TB: {(combats == 0 ? 0 : records.Sum(r => r.CombatMs) / 1000.0 / combats).ToString("F1", inv)} giây");
            sb.AppendLine($"- Tốc độ: {(games / seconds).ToString("F1", inv)} ván/giây ({seconds.ToString("F1", inv)} giây)");
            sb.AppendLine();
            sb.AppendLine("Top-4 kỳ vọng 50%, hạng TB 4.5. Tướng/tộc tính theo đội trên sân lúc bị loại hoặc kết thúc ván.");
            sb.AppendLine();
            if (byDiff.Count > 1) Table(sb, "Mức bot", byDiff, inv);
            Table(sb, "Tộc/hệ (mốc)", byTrait, inv);
            Table(sb, "Tướng", byChamp, inv);
            return sb.ToString();
        }

        private static Tally Get(Dictionary<string, Tally> d, string key)
        {
            if (!d.TryGetValue(key, out var t)) d[key] = t = new Tally();
            return t;
        }

        private static void Table(StringBuilder sb, string title, Dictionary<string, Tally> d, IFormatProvider inv)
        {
            sb.AppendLine($"## {title}");
            sb.AppendLine();
            sb.AppendLine("| | Lượt | Top-4 | Nhất | Hạng TB |");
            sb.AppendLine("|---|---|---|---|---|");
            foreach (var (k, t) in d.OrderByDescending(e => (double)e.Value.Top4 / e.Value.N))
                sb.AppendLine($"| {k} | {t.N} | {(100.0 * t.Top4 / t.N).ToString("F1", inv)}% | {(100.0 * t.Wins / t.N).ToString("F1", inv)}% | {((double)t.PlaceSum / t.N).ToString("F2", inv)} |");
            sb.AppendLine();
        }
    }
}
