using System.Diagnostics;
using System.Text.Json;
using Game.Balance;
using Game.Logic;

// BalanceSim – chạy ván Match 4 người headless bằng đúng code Logic, xuất games.jsonl + summary.
//   export-config [--out configs/base.json]
//   run --config configs/base.json [--games 2000] [--seed 1] [--agents heuristic] [--out runs/<version>] [--battles]
//       [--warmup 400] [--ghost-iters 2]   (khi có agent search: số ván gom bóng, số lượt tự đấu)
//   autobalance --config configs/base.json --version v2 [--iters 5] [--games 600] [--agents search] [--max-delta 2] [--units-per-step 4]
//       → configs/<version>.json + runs/<version>/autobalance.md

var opts = Args.Parse(args);
string root = FindRepoRoot();
string unitsDir = Path.Combine(root, "Assets", "_Game", "Data", "Units");
string toolDir = Path.Combine(root, "Tools", "Balance");

switch (opts.Command)
{
    case "export-config":
    {
        string outPath = opts.Get("out", Path.Combine(toolDir, "configs", "base.json"));
        BalanceConfig.FromProject(unitsDir).Save(outPath);
        Console.WriteLine($"Đã ghi {outPath}");
        return 0;
    }
    case "run":
    {
        var cfg = opts.Has("config") ? BalanceConfig.Load(opts.Get("config", null)) : BalanceConfig.FromProject(unitsDir);
        int games = int.Parse(opts.Get("games", "2000"));
        int seed = int.Parse(opts.Get("seed", "1"));
        var agents = opts.Get("agents", "heuristic").Split(',', StringSplitOptions.RemoveEmptyEntries);
        string outDir = opts.Get("out", Path.Combine(toolDir, "runs", cfg.Version));
        bool battles = opts.Has("battles");

        var sw = Stopwatch.StartNew();
        GhostPool ghosts = null;
        if (AgentFactory.NeedsGhosts(agents))
            ghosts = Simulator.BuildGhosts(cfg, int.Parse(opts.Get("warmup", "400")), int.Parse(opts.Get("ghost-iters", "2")), agents, seed);
        var records = Simulator.Run(cfg, games, seed, agents, battles, ghosts);
        sw.Stop();

        Directory.CreateDirectory(outDir);
        using (var w = new StreamWriter(Path.Combine(outDir, "games.jsonl")))
            foreach (var r in records) w.WriteLine(JsonSerializer.Serialize(r, Simulator.JsonLine));
        cfg.Save(Path.Combine(outDir, "config.json"));
        var summary = Summary.Build(records, cfg);
        File.WriteAllText(Path.Combine(outDir, "summary.json"), JsonSerializer.Serialize(summary, BalanceConfig.Json));
        File.WriteAllText(Path.Combine(outDir, "summary.md"), summary.ToMarkdown(cfg.Version, games, seed, agents));
        Console.WriteLine(summary.ToMarkdown(cfg.Version, games, seed, agents));
        Console.WriteLine($"{games} ván trong {sw.Elapsed.TotalSeconds:F1}s → {outDir}");
        return 0;
    }
    case "autobalance":
    {
        var cfg = opts.Has("config") ? BalanceConfig.Load(opts.Get("config", null)) : BalanceConfig.FromProject(unitsDir);
        string version = opts.Get("version", cfg.Version + "-auto");
        var ab = new AutoBalance
        {
            Agents = opts.Get("agents", "search").Split(',', StringSplitOptions.RemoveEmptyEntries),
            Games = int.Parse(opts.Get("games", "600")),
            Seed = int.Parse(opts.Get("seed", "1")),
            Warmup = int.Parse(opts.Get("warmup", "300")),
            GhostIters = int.Parse(opts.Get("ghost-iters", "2")),
            Iterations = int.Parse(opts.Get("iters", "5")),
            MaxDelta = int.Parse(opts.Get("max-delta", "2")),
            UnitsPerStep = int.Parse(opts.Get("units-per-step", "4")),
        };
        var (result, report) = ab.Run(cfg, version);
        result.Save(Path.Combine(toolDir, "configs", version + ".json"));
        string outDir = Path.Combine(toolDir, "runs", version);
        Directory.CreateDirectory(outDir);
        File.WriteAllText(Path.Combine(outDir, "autobalance.md"), report);
        Console.WriteLine();
        Console.WriteLine(report.Split("## Nhật ký")[0]);
        Console.WriteLine($"→ configs/{version}.json, runs/{version}/autobalance.md");
        return 0;
    }
    default:
        Console.WriteLine("Lệnh: export-config | run | autobalance (xem đầu Program.cs)");
        return 1;
}

static string FindRepoRoot()
{
    var dir = new DirectoryInfo(AppContext.BaseDirectory);
    while (dir != null && !Directory.Exists(Path.Combine(dir.FullName, "Assets", "_Game"))) dir = dir.Parent;
    return dir?.FullName ?? throw new InvalidOperationException("Không tìm thấy thư mục project (Assets/_Game).");
}

sealed class Args
{
    public string Command = "";
    private readonly Dictionary<string, string> _values = new();

    public static Args Parse(string[] args)
    {
        var a = new Args();
        for (int i = 0; i < args.Length; i++)
        {
            if (!args[i].StartsWith("--")) { if (a.Command == "") a.Command = args[i]; continue; }
            string key = args[i][2..];
            bool hasValue = i + 1 < args.Length && !args[i + 1].StartsWith("--");
            a._values[key] = hasValue ? args[++i] : "true";
        }
        return a;
    }

    public bool Has(string key) => _values.ContainsKey(key);
    public string Get(string key, string fallback) => _values.TryGetValue(key, out var v) ? v : fallback;
}
