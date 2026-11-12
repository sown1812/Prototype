using System.Diagnostics;
using System.Globalization;
using System.Text;
using System.Text.Json;
using Game.Logic;
using Game.Logic.Tft;

namespace Game.Balance.Adapters;

/// <summary>
/// Adapter BalanceKit cho Pixel Beast Tactics (ADAPTER_SPEC.md, bk_version 1).
///   BalanceSim adapter tft describe [--overrides f.json]
///   BalanceSim adapter tft simulate --seed S --n N --out DIR [--overrides f.json] [--policy easy|normal|hard]
/// Ván i dùng seed S+i (TftMatch + 8 TftBot cùng mức, AI giao tranh L1 UtilityBrain cố định – AUTO_BALANCE.md §6).
/// Ghi một record "duel" cho mỗi trận PvP (bỏ PvE và trận đánh bóng) và một record "ffa" cho cả ván (đội cuối + hạng).
/// Mọi số cân bằng đi qua <see cref="CatalogOverrides"/>; adapter không chứa luật chơi.
/// </summary>
internal static class TftAdapter
{
    public const int MaxRounds = 80;
    private static readonly string[] Policies = { "easy", "normal", "hard" };
    private static readonly HashSet<string> LockedChampionStats = new() { "cost", "range", "mana_start" };
    /// <summary>Khoá cấu trúc (số ô, số đòn, số mục tiêu…) – đổi là đổi cơ chế, không phải cân bằng số.</summary>
    private static readonly HashSet<string> StructuralKeys = new() { "radius", "hits", "targets", "bounces" };

    /// <summary>Một tham số BalanceKit ↔ một ô trong đường dẫn CatalogOverrides (tier = −1: số đơn; ≥ 0: chỉ số trong mảng bậc).</summary>
    private sealed record Param(string Id, string Component, string Path, int Tier, int Value, int Min, int Max, int Step,
        bool Locked, string Group);

    public static int Main(string[] args)
    {
        // args: adapter tft <lệnh> [--k v ...]
        if (args.Length < 3 || args[1] != "tft")
        {
            Console.Error.WriteLine("dùng: BalanceSim adapter tft describe|simulate [...]");
            return 2;
        }
        var opts = Args.Parse(args[2..]);
        try
        {
            var baseCat = TftCatalog.Default;
            var parms = BuildParams(baseCat);
            var values = opts.Has("overrides") ? ReadOverrides(opts.Get("overrides", null), parms) : new Dictionary<string, int>();
            var catalog = Apply(baseCat, parms, values);
            switch (opts.Command)
            {
                case "describe":
                    using (var stdout = Console.OpenStandardOutput())
                        WriteSchema(stdout, baseCat, catalog, parms);
                    return 0;
                case "simulate":
                    int seed = int.Parse(opts.Get("seed", "-1"), CultureInfo.InvariantCulture);
                    int n = int.Parse(opts.Get("n", "-1"), CultureInfo.InvariantCulture);
                    string outDir = opts.Get("out", null) ?? throw new ArgumentException("thiếu --out");
                    string policy = opts.Get("policy", "normal");
                    if (seed < 0 || n < 0) throw new ArgumentException("--seed và --n phải ≥ 0");
                    if (Array.IndexOf(Policies, policy) < 0) throw new ArgumentException("chính sách lạ: " + policy);
                    Simulate(catalog, parms, seed, n, policy, outDir);
                    return 0;
                default:
                    throw new ArgumentException("lệnh lạ: " + opts.Command);
            }
        }
        catch (Exception e) when (e is ArgumentException or FormatException or IOException or JsonException or KeyNotFoundException)
        {
            Console.Error.WriteLine("tft adapter: " + e.Message);
            return 2;
        }
    }

    // ------------------------------------------------------------------ tham số

    private static List<Param> BuildParams(TftCatalog cat)
    {
        var abilityOwner = cat.Champions.ToDictionary(c => c.AbilityId, c => c.Id);
        var traitDef = cat.Traits.ToDictionary(t => t.Id);
        var list = new List<Param>();
        foreach (var (path, vals) in CatalogOverrides.Enumerate(cat))
        {
            var parts = path.Split('/');
            string group = parts[0], id = parts[1], key = parts[2];
            switch (group)
            {
                case "champion":
                    list.Add(Make(path, -1, "champion:" + id, vals[0], key, ChampionStep(key), LockedChampionStats.Contains(key)));
                    break;
                case "item_stat":
                    list.Add(Make(path, -1, "item:" + id, vals[0], key, key == "attack_speed" ? 5 : 1, false));
                    break;
                case "ability":
                    for (int t = 0; t < vals.Length; t++)
                        list.Add(Make(path, t, "champion:" + abilityOwner[id], vals[t], key, EffectStep(key), StructuralKeys.Contains(key)));
                    break;
                case "trait":
                    for (int t = 0; t < vals.Length; t++)
                        list.Add(Make(path, t, $"trait:{id}@{traitDef[id].Thresholds[t]}", vals[t], key, EffectStep(key), StructuralKeys.Contains(key)));
                    break;
                case "item":
                    list.Add(Make(path, -1, "item:" + id, vals[0], key, EffectStep(key), StructuralKeys.Contains(key)));
                    break;
                // creep/*: PvE không thuộc phạm vi cân bằng → không đưa vào schema
            }
        }
        return list;
    }

    private static int ChampionStep(string stat) => stat is "attack" or "cost" or "range" ? 1 : 5;
    private static int EffectStep(string key) => key.EndsWith("_ms", StringComparison.Ordinal) ? 50 : 1;

    private static Param Make(string path, int tier, string component, int value, string group, int step, bool locked)
    {
        string id = tier < 0 ? path : $"{path}@{tier + 1}";
        // giá trị 0 (vd mốc 2 không có phần thưởng cả đội) không có biên ±50% → khoá
        if (value == 0) locked = true;
        int min = value <= 0 ? value : Math.Max(1, (int)Math.Floor(value * 0.5));
        int max = value <= 0 ? value : (int)Math.Ceiling(value * 1.5);
        return new Param(id, component, path, tier, value, min, max, step, locked, group);
    }

    private static Dictionary<string, int> ReadOverrides(string file, List<Param> parms)
    {
        using var doc = JsonDocument.Parse(File.ReadAllText(file));
        var root = doc.RootElement;
        if (!root.TryGetProperty("bk_version", out var v) || v.GetInt32() != 1 || !root.TryGetProperty("params", out var ps)
            || ps.ValueKind != JsonValueKind.Object)
            throw new ArgumentException("overrides cần {\"bk_version\": 1, \"params\": {...}}");
        var byId = parms.ToDictionary(p => p.Id);
        var result = new Dictionary<string, int>();
        foreach (var prop in ps.EnumerateObject())
        {
            if (!byId.TryGetValue(prop.Name, out var p)) throw new ArgumentException("tham số không tồn tại: " + prop.Name);
            double d = prop.Value.GetDouble();
            if (Math.Abs(d - Math.Round(d)) > 1e-9) throw new ArgumentException($"{p.Id}: chỉ nhận số nguyên ({d})");
            int x = (int)Math.Round(d);
            if (p.Locked && x != p.Value) throw new ArgumentException(p.Id + ": tham số bị khoá");
            if (x < p.Min || x > p.Max) throw new ArgumentException($"{p.Id}: {x} ngoài [{p.Min}, {p.Max}]");
            result[p.Id] = x;
        }
        return result;
    }

    private static TftCatalog Apply(TftCatalog baseCat, List<Param> parms, Dictionary<string, int> values)
    {
        if (values.Count == 0) return baseCat;
        var current = CatalogOverrides.Enumerate(baseCat).ToDictionary(kv => kv.Key, kv => (int[])kv.Value.Clone());
        var changed = new Dictionary<string, int[]>();
        foreach (var p in parms)
        {
            if (!values.TryGetValue(p.Id, out int x)) continue;
            var arr = changed.TryGetValue(p.Path, out var a) ? a : changed[p.Path] = current[p.Path];
            arr[Math.Max(p.Tier, 0)] = x;
        }
        return CatalogOverrides.Apply(baseCat, changed);
    }

    private static Dictionary<string, int> Effective(TftCatalog cat, List<Param> parms)
    {
        var cur = CatalogOverrides.Enumerate(cat).ToDictionary(kv => kv.Key, kv => kv.Value);
        return parms.ToDictionary(p => p.Id, p => cur[p.Path][Math.Max(p.Tier, 0)]);
    }

    // ------------------------------------------------------------------ schema

    private static void WriteSchema(Stream outStream, TftCatalog baseCat, TftCatalog cat, List<Param> parms)
    {
        var eff = Effective(cat, parms);
        using var w = new Utf8JsonWriter(outStream, new JsonWriterOptions { Indented = true, Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping });
        w.WriteStartObject();
        w.WriteNumber("bk_version", 1);
        w.WriteString("game", "tft");
        w.WriteString("title", "Pixel Beast Tactics – 8 bot, AI giao tranh L1");

        w.WriteStartArray("components");
        foreach (var c in baseCat.Champions)
        {
            w.WriteStartObject();
            w.WriteString("id", "champion:" + c.Id);
            w.WriteString("kind", "champion_c" + c.Cost);
            w.WriteStartArray("tags");
            foreach (var tid in c.TraitIds)
                foreach (int th in baseCat.Traits.First(t => t.Id == tid).Thresholds) w.WriteStringValue($"trait:{tid}@{th}");
            w.WriteEndArray();
            w.WriteString("label", $"{c.Id} ({c.Cost} vàng)");
            w.WriteEndObject();
        }
        foreach (var t in baseCat.Traits)
            foreach (int th in t.Thresholds)
            {
                w.WriteStartObject();
                w.WriteString("id", $"trait:{t.Id}@{th}");
                w.WriteString("kind", "trait@" + th);
                w.WriteStartArray("tags");
                w.WriteEndArray();
                w.WriteString("label", $"{t.Id} ≥ {th}");
                w.WriteEndObject();
            }
        foreach (var it in baseCat.Items)
        {
            w.WriteStartObject();
            w.WriteString("id", "item:" + it.Id);
            w.WriteString("kind", it.IsComponent ? "item_component" : "item_combined");
            w.WriteStartArray("tags");
            w.WriteEndArray();
            w.WriteEndObject();
        }
        w.WriteEndArray();

        w.WriteStartArray("params");
        foreach (var p in parms)
        {
            w.WriteStartObject();
            w.WriteString("id", p.Id);
            w.WriteString("component", p.Component);
            w.WriteNumber("value", eff[p.Id]);
            w.WriteNumber("min", p.Min);
            w.WriteNumber("max", p.Max);
            w.WriteNumber("step", p.Step);
            w.WriteBoolean("locked", p.Locked);
            w.WriteString("group", p.Group);
            w.WriteEndObject();
        }
        w.WriteEndArray();

        // kỹ năng: 3 mức sao đổi cùng tỉ lệ
        w.WriteStartArray("constraints");
        foreach (var g in parms.Where(p => p.Tier >= 0 && p.Path.StartsWith("ability/", StringComparison.Ordinal) && !p.Locked)
                     .GroupBy(p => p.Path).Where(g => g.Count() > 1))
        {
            w.WriteStartObject();
            w.WriteString("type", "tie");
            w.WriteStartArray("params");
            foreach (var p in g) w.WriteStringValue(p.Id);
            w.WriteEndArray();
            w.WriteEndObject();
        }
        w.WriteEndArray();

        w.WriteStartObject("limits");
        w.WriteNumber("max_step_pct", 10);
        w.WriteNumber("max_drift_pct", 25);
        w.WriteNumber("max_components_per_round", 4);
        w.WriteEndObject();

        w.WriteStartArray("covariates");
        foreach (var (id, label) in new[] { ("value", "Giá trị đội (vàng: giá × 1/3/9 theo sao + 3/thành phần đồ)"), ("level", "Cấp người chơi") })
        {
            w.WriteStartObject();
            w.WriteString("id", id);
            w.WriteString("label", label);
            w.WriteEndObject();
        }
        w.WriteEndArray();

        w.WriteStartArray("metrics");
        foreach (var (id, label, lo, hi) in new (string, string, double?, double?)[]
                 {
                     ("avg_rounds", "Số vòng TB của ván", 22, 32), ("pvp_draw_rate", "Tỉ lệ trận PvP hoà", 0, 0.03),
                     ("combat_seconds", "Độ dài giao tranh TB (giây)", 15, 30), ("three_star_rate", "Tỉ lệ đội cuối có tướng 3★", null, null),
                 })
        {
            w.WriteStartObject();
            w.WriteString("id", id);
            w.WriteString("label", label);
            if (lo is null) w.WriteNull("target");
            else
            {
                w.WriteStartArray("target");
                w.WriteNumberValue(lo.Value);
                w.WriteNumberValue(hi!.Value);
                w.WriteEndArray();
            }
            w.WriteEndObject();
        }
        w.WriteEndArray();

        w.WriteStartArray("policies");
        foreach (var p in Policies) w.WriteStringValue(p);
        w.WriteEndArray();
        w.WriteString("default_policy", "normal");
        w.WriteStartArray("outcomes");
        w.WriteStringValue("duel");
        w.WriteStringValue("ffa");
        w.WriteEndArray();
        // tướng so với tướng cùng giá, mốc 2 so với mốc 2, đồ ghép so với đồ ghép
        w.WriteStartArray("kinds");
        // tướng chỉ so với tướng CÙNG GIÁ: tướng đắt mạnh hơn là đúng thiết kế, không tuyến tính theo giá nên không để biến value gánh
        foreach (var k in baseCat.Champions.Select(c => c.Cost).Distinct().OrderBy(x => x).Select(c => "champion_c" + c)
                     .Concat(new[] { "item_component", "item_combined" })
                     .Concat(baseCat.Traits.SelectMany(t => t.Thresholds).Distinct().OrderBy(x => x).Select(th => "trait@" + th)))
        {
            w.WriteStartObject();
            w.WriteString("id", k);
            w.WriteString("baseline", "mean");
            w.WriteEndObject();
        }
        w.WriteEndArray();
        w.WriteStartArray("capabilities");
        w.WriteEndArray();
        w.WriteEndObject();
    }

    // ------------------------------------------------------------------ mô phỏng

    private sealed class GameOut
    {
        public readonly List<string> Lines = new();
        public int Rounds, Pvp, Draws, Combats, ThreeStarBoards;
        public long CombatMs;
    }

    /// <summary>Một phe: thành phần (tướng × hệ số sao, mốc tộc/hệ, trang bị) + biến kiểm soát.</summary>
    private static string Side(CombatSetup setup, int level, TftCatalog cat, string policy)
    {
        var x = new SortedDictionary<string, double>(StringComparer.Ordinal);
        var defs = new List<ChampionDef>();
        int value = 0;
        foreach (var e in setup.Entries)
        {
            if (e.Champion == null) continue;
            var c = e.Champion;
            defs.Add(c.Def);
            Add(x, "champion:" + c.Def.Id, TftRules.StarStatPct(c.Star) / 100.0);
            value += c.Def.Cost * (c.Star == 1 ? 1 : c.Star == 2 ? 3 : 9);
            foreach (var it in c.Items)
            {
                Add(x, "item:" + it.Id, 1);
                value += it.IsComponent ? 3 : 6;
            }
        }
        foreach (var t in TraitCounter.Count(defs, cat))
            if (t.IsActive) Add(x, $"trait:{t.Trait.Id}@{t.ActiveThreshold}", 1);
        return SideJson(x, value, level, policy);
    }

    private static void Add(SortedDictionary<string, double> x, string k, double w) => x[k] = x.TryGetValue(k, out var v) ? v + w : w;

    private static string SideJson(SortedDictionary<string, double> x, int value, int level, string policy)
    {
        var sb = new StringBuilder("{\"cov\":{\"level\":");
        sb.Append(level.ToString(CultureInfo.InvariantCulture)).Append(",\"value\":").Append(value.ToString(CultureInfo.InvariantCulture));
        sb.Append("},\"policy\":\"").Append(policy).Append("\",\"x\":{");
        bool first = true;
        foreach (var (k, w) in x)
        {
            if (!first) sb.Append(',');
            first = false;
            sb.Append('"').Append(k).Append("\":").Append(w.ToString("R", CultureInfo.InvariantCulture));
        }
        return sb.Append("}}").ToString();
    }

    private static GameOut PlayOne(TftCatalog cat, int seed, string policy)
    {
        var diff = Enum.Parse<BotDifficulty>(policy, true);
        var match = new TftMatch(new TftMatchSettings
        {
            BotCount = TftRules.MaxPlayers,
            BrainForBots = BrainKind.Utility,
            BrainForPlayer = BrainKind.Utility,
            Catalog = cat,
        }, seed);
        for (int i = 0; i < match.Players.Count; i++)
            match.SetAgent(i, new TftBot(diff, new SeededRandom(seed * 31 + i)));

        var g = new GameOut();
        var lastBoard = new Dictionary<int, (CombatSetup setup, int level)>();
        while (match.Phase != TftPhase.Ended && match.Round <= MaxRounds)
        {
            foreach (var c in match.EndPrep())
            {
                g.Combats++;
                g.CombatMs += c.Result.DurationMs;
                int levelA = match.PlayerById(c.PlayerA).Level;
                lastBoard[c.PlayerA] = (c.SetupA, levelA);
                if (c.IsPve || c.IsGhost) continue;
                int levelB = match.PlayerById(c.PlayerB).Level;
                lastBoard[c.PlayerB] = (c.SetupB, levelB);
                g.Pvp++;
                string outcome = c.Result.Winner < 0 ? "{\"draw\":true}" : "{\"winner\":" + c.Result.Winner + "}";
                if (c.Result.Winner < 0) g.Draws++;
                g.Lines.Add("{\"kind\":\"duel\",\"outcome\":" + outcome + ",\"seed\":" + seed + ",\"sides\":["
                            + Side(c.SetupA, levelA, cat, policy) + "," + Side(c.SetupB, levelB, cat, policy) + "]}");
            }
            match.FinishRound();
        }
        g.Rounds = match.Round;

        // ván: đội cuối của mỗi người (trận gần nhất họ đánh) + hạng
        var sides = new List<string>();
        var ranks = new List<int>();
        foreach (var p in match.Players)
        {
            if (!lastBoard.TryGetValue(p.Id, out var b)) continue;
            sides.Add(Side(b.setup, b.level, cat, policy));
            ranks.Add(p.Placement == 0 ? 1 : p.Placement);
            if (b.setup.Entries.Any(e => e.Champion != null && e.Champion.Star >= 3)) g.ThreeStarBoards++;
        }
        if (sides.Count >= 2 && ranks.Min() == 1)
            g.Lines.Add("{\"kind\":\"ffa\",\"outcome\":{\"ranks\":[" + string.Join(",", ranks) + "]},\"seed\":" + seed
                        + ",\"sides\":[" + string.Join(",", sides) + "]}");
        return g;
    }

    private static void Simulate(TftCatalog cat, List<Param> parms, int seed, int n, string policy, string outDir)
    {
        var sw = Stopwatch.StartNew();
        var games = new GameOut[n];
        Parallel.For(0, n, i => games[i] = PlayOne(cat, seed + i, policy));
        Directory.CreateDirectory(outDir);
        using (var w = new StreamWriter(Path.Combine(outDir, "records.jsonl"), false, new UTF8Encoding(false)) { NewLine = "\n" })
            foreach (var g in games)
                foreach (var line in g.Lines) w.WriteLine(line);

        double Avg(Func<GameOut, double> f) => n == 0 ? 0 : games.Average(f);
        int pvp = games.Sum(g => g.Pvp), combats = games.Sum(g => g.Combats);
        var inv = CultureInfo.InvariantCulture;
        var m = new StringBuilder();
        m.Append("{\n \"bk_version\": 1,\n \"seed\": ").Append(seed).Append(",\n \"n\": ").Append(n)
         .Append(",\n \"policy\": \"").Append(policy).Append("\",\n \"metrics\": {");
        m.Append("\n  \"avg_rounds\": ").Append(Avg(g => g.Rounds).ToString("R", inv));
        m.Append(",\n  \"pvp_draw_rate\": ").Append((pvp == 0 ? 0 : (double)games.Sum(g => g.Draws) / pvp).ToString("R", inv));
        m.Append(",\n  \"combat_seconds\": ").Append((combats == 0 ? 0 : games.Sum(g => g.CombatMs) / 1000.0 / combats).ToString("R", inv));
        m.Append(",\n  \"three_star_rate\": ").Append((n == 0 ? 0 : games.Sum(g => g.ThreeStarBoards) / (8.0 * n)).ToString("R", inv));
        m.Append("\n },\n \"effective\": {");
        bool first = true;
        foreach (var (k, v) in Effective(cat, parms))
        {
            m.Append(first ? "\n  \"" : ",\n  \"").Append(k).Append("\": ").Append(v);
            first = false;
        }
        m.Append("\n },\n \"seconds\": ").Append(sw.Elapsed.TotalSeconds.ToString("F2", inv)).Append("\n}\n");
        File.WriteAllText(Path.Combine(outDir, "metrics.json"), m.ToString(), new UTF8Encoding(false));
    }
}
