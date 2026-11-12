using System.Diagnostics;
using System.Text.Json;
using Game.Balance;
using Game.Logic;

// BalanceSim – chạy ván Match 4 người headless bằng đúng code Logic, xuất games.jsonl + summary.
//   run [--games 500] [--seed 1] [--bots normal|mixed|easy,hard,...] [--out runs/tft-<bots>]
//       → ván TFT 8 bot (TftMatch + TftBot): top-4 theo tướng/tộc/hệ, độ dài ván, tỉ lệ hoà (TftRun.cs)
//   adapter tft describe|simulate ...   (adapter BalanceKit – Adapters/TftAdapter.cs, py/balancekit/ADAPTER_SPEC.md)
//   combat-eval [--brains rule,utility] [--pairs 200] [--size 8] [--star 2] [--seed 1] [--out runs/combat-eval-<brains>]
//       → brain giao tranh đấu đối xứng trên bộ đề cố định: tỉ lệ thắng + Wilson CI, Elo, µs/quyết định (CombatEval.cs)
//   ai-experiments [--seed 3] [--pairs 300] [--games 1000] [--rl models/combat-l2.json] [--out runs/ai-experiments]
//       → thí nghiệm M10: L0/L1/L2 vòng tròn, theo cỡ đội / sao / vai trò, hành vi, ván 8 người (AiExperiments.cs)
//   combat-serve [--envs 16]   (môi trường RL giao tranh qua stdin/stdout JSON-lines – Rl/CombatServer.cs, py/combat/)
//   rl-check --policy runs/combat-<name>/policy.json [--samples 1000]   (RlPolicy C# so với ONNX)
//   Các lệnh dưới đây là của bản cũ (Match 4 người kiểu Super Auto Pets) – đóng băng, chỉ để tham khảo:
//   export-config [--out configs/base.json]
//   run-legacy --config configs/base.json [--games 2000] [--seed 1] [--agents heuristic] [--out runs/<version>] [--battles]
//       [--warmup 400] [--ghost-iters 2]   (khi có agent search: số ván gom bóng, số lượt tự đấu)
//   autobalance --config configs/base.json --version v2 [--iters 5] [--games 600] [--agents search] [--max-delta 2] [--units-per-step 4] [--strategy batch|greedy] [--restarts 3]
//       → configs/<version>.json + runs/<version>/autobalance.md
//   validate [--config base.json] [--games 20000] [--full]   (kiểm định tính đúng đắn → reports/validation.md)
//   compare --config A.json --against B.json [--games 1000] [--seed 7777778]   (kiểm định trên seed khác)
//   serve --config configs/base.json [--envs 16]   (môi trường RL qua stdin/stdout JSON-lines – xem Rl/RlServer.cs)
//   Agent RL (B8) dùng được ở mọi lệnh: --agents rl:<model.onnx>,heuristic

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
        return TftRun.Main(opts, toolDir);
    case "adapter":
        return Game.Balance.Adapters.TftAdapter.Main(args);
    case "combat-eval":
        return CombatEval.Main(opts, toolDir);
    case "ai-experiments":
        return AiExperiments.Run(opts, toolDir);
    case "rl-check":
        return Game.Balance.Rl.RlCheck.Run(opts.Get("policy", null), int.Parse(opts.Get("samples", "1000")));
    case "combat-serve":
        return Game.Balance.Rl.CombatServer.Run(int.Parse(opts.Get("envs", "16")));
    case "run-legacy":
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
            MinGain = double.Parse(opts.Get("min-gain", "0.003"), System.Globalization.CultureInfo.InvariantCulture),
            HoldoutGames = int.Parse(opts.Get("holdout", "1000")),
            Restarts = int.Parse(opts.Get("restarts", "1")),
            Strategy = opts.Get("strategy", "batch"),
            Band = double.Parse(opts.Get("band", "0.05"), System.Globalization.CultureInfo.InvariantCulture),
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
    case "validate":
    {
        // validate [--config base.json] [--games 20000] [--full]  → reports/validation.md
        var cfg = opts.Has("config") ? BalanceConfig.Load(opts.Get("config", null)) : BalanceConfig.FromProject(unitsDir);
        var v = new Validation
        {
            Games = int.Parse(opts.Get("games", "20000")),
            Seed = int.Parse(opts.Get("seed", "424242")),
            Full = opts.Has("full"),
            SearchGames = int.Parse(opts.Get("search-games", "600")),
        };
        string md = v.Run(cfg);
        string outPath = opts.Get("out", Path.Combine(toolDir, "reports", "validation.md"));
        Directory.CreateDirectory(Path.GetDirectoryName(outPath));
        File.WriteAllText(outPath, md);
        Console.WriteLine($"→ {outPath}");
        return 0;
    }
    case "serve":
    {
        var cfg = opts.Has("config") ? BalanceConfig.Load(opts.Get("config", null)) : BalanceConfig.FromProject(unitsDir);
        return Game.Balance.Rl.RlServer.Run(cfg, int.Parse(opts.Get("envs", "16")));
    }
    case "compare":
    {
        // compare --config A.json --against B.json [--games 1000] [--seed 7777778] [--agents search]
        var a = BalanceConfig.Load(opts.Get("config", null));
        var b = BalanceConfig.Load(opts.Get("against", null));
        var ab = new AutoBalance
        {
            Agents = opts.Get("agents", "search").Split(',', StringSplitOptions.RemoveEmptyEntries),
            Games = int.Parse(opts.Get("games", "1000")),
            Seed = int.Parse(opts.Get("seed", "7777778")),
            Warmup = int.Parse(opts.Get("warmup", "300")),
        };
        var (sa, la) = ab.Evaluate(a, a.Version);
        var (sb2, lb) = ab.Evaluate(b, b.Version);
        Console.WriteLine($"Hàm lỗi: {a.Version} {la:F4} → {b.Version} {lb:F4} ({(lb < la ? "tốt hơn" : "KHÔNG tốt hơn")})");
        foreach (var u in sb2.Units)
        {
            var o = sa.Units.FirstOrDefault(x => x.Id == u.Id);
            Console.WriteLine($"  {u.Name,-14} {o?.BattleWinRate,7:P1} → {u.BattleWinRate,7:P1} ±{u.BattleCi:P1} {u.Flag}");
        }
        return 0;
    }
    default:
        Console.WriteLine("Lệnh: run (TFT) | combat-eval | combat-serve | run-legacy | export-config | autobalance | compare | validate | serve (xem đầu Program.cs)");
        return 1;
}

static string FindRepoRoot()
{
    // Dò từ thư mục exe, rồi từ thư mục làm việc (exe build ra ngoài repo, vd khi đang có tiến trình giữ bin/).
    foreach (var start in new[] { AppContext.BaseDirectory, Directory.GetCurrentDirectory() })
    {
        var dir = new DirectoryInfo(start);
        while (dir != null && !Directory.Exists(Path.Combine(dir.FullName, "Assets", "_Game"))) dir = dir.Parent;
        if (dir != null) return dir.FullName;
    }
    throw new InvalidOperationException("Không tìm thấy thư mục project (Assets/_Game).");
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
