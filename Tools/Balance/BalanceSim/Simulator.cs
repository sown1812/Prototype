using System.Text.Json;
using System.Text.Json.Serialization;
using Game.Logic;

namespace Game.Balance;

/// <summary>Chạy nhiều ván Match song song. Ván i dùng seed + i (Common Random Numbers khi so 2 config).</summary>
public static class Simulator
{
    public static readonly JsonSerializerOptions JsonLine = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
    };

    public static MatchRecord[] Run(BalanceConfig cfg, int games, int seed, string[] agents, bool withBattles,
        GhostPool ghosts = null, bool collectBoards = false, bool collectPairs = false)
    {
        var defs = cfg.BuildDefs();
        var records = new MatchRecord[games];
        Parallel.For(0, games, i => records[i] = PlayOne(cfg, defs, seed + i, agents, withBattles, ghosts, collectBoards, collectPairs));
        return records;
    }

    /// <summary>
    /// Tạo kho bóng cho SearchAgent: chạy warmup ván heuristic, rồi (iters-1) lần chạy lại bằng chính agents
    /// với kho vừa có (tự đấu) – bóng mạnh dần theo trình độ agent. Seed warmup tách khỏi seed chính.
    /// </summary>
    public static GhostPool BuildGhosts(BalanceConfig cfg, int warmup, int iters, string[] agents, int seed, bool quiet = false)
    {
        GhostPool pool = null;
        for (int it = 0; it < Math.Max(1, iters); it++)
        {
            var who = it == 0 ? new[] { "heuristic" } : agents;
            var recs = Run(cfg, warmup, seed + 1_000_000 * (it + 1), who, false, pool, collectBoards: true);
            var next = new GhostPool();
            foreach (var r in recs)
                foreach (var (round, board) in r.Boards) next.Add(round, board);
            pool = next;
            if (!quiet) Console.WriteLine($"  bóng lượt {it + 1}/{iters}: {pool.Count} đội ({string.Join(",", who)})");
        }
        return pool;
    }

    public static MatchRecord PlayOne(BalanceConfig cfg, List<UnitDef> defs, int seed, string[] agents, bool withBattles,
        GhostPool ghosts = null, bool collectBoards = false, bool collectPairs = false)
    {
        var match = new Match(defs, new SeededRandom(seed), cfg.BuildAbilities()) { Economy = cfg.BuildEconomy() };
        for (int p = 0; p < Match.MaxPlayers; p++)
        {
            var mp = match.AddPlayer("p" + p, "P" + p, true);
            mp.Agent = AgentFactory.Create(agents[p % agents.Length], mp, ghosts);
        }

        var rec = new MatchRecord { Seed = seed, Battles = withBattles ? new List<BattleRecord>() : null };
        var lastBoard = new Dictionary<string, UnitRecord[]>();
        var fielded = new Dictionary<string, Dictionary<string, int>>();
        foreach (var p in match.Players) fielded[p.Id] = new Dictionary<string, int>();

        match.Start();
        while (true)
        {
            var battles = match.ResolveRound();
            foreach (var b in battles)
            {
                rec.BattleCount++;
                if (b.Result.Winner == BattleOutcome.Draw) rec.Draws++;
                if (collectBoards)
                {
                    rec.Boards.Add((match.Round, b.BoardA));
                    if (!b.BIsGhost) rec.Boards.Add((match.Round, b.BoardB));
                }
                var boardA = Units(b.BoardA);
                lastBoard[b.PlayerAId] = boardA;
                Count(fielded[b.PlayerAId], boardA);
                if (!b.BIsGhost)
                {
                    var boardB = Units(b.BoardB);
                    lastBoard[b.PlayerBId] = boardB;
                    Count(fielded[b.PlayerBId], boardB);
                }
                CountExclusive(rec.UnitBattles, b);
                if (collectPairs && b.Result.Winner != BattleOutcome.Draw)
                    rec.Pairs.Add((Ids(b.BoardA).ToArray(), Ids(b.BoardB).ToArray(), b.Result.Winner == BattleOutcome.SideAWins));
                rec.Battles?.Add(new BattleRecord
                {
                    Round = match.Round, A = b.PlayerAId, B = b.PlayerBId, Ghost = b.BIsGhost,
                    Winner = (int)b.Result.Winner, Turns = b.Result.Turns,
                    BoardA = boardA, BoardB = Units(b.BoardB),
                });
            }
            if (!match.NextRound()) break;
        }

        rec.Rounds = match.Round;
        foreach (var p in match.Players)
            rec.Players.Add(new PlayerRecord
            {
                Id = p.Id,
                Agent = agents[int.Parse(p.Id[1..]) % agents.Length],
                Placement = p.Placement,
                Hp = p.State.Hp,
                Wins = p.State.Wins,
                FinalBoard = lastBoard.TryGetValue(p.Id, out var fb) ? fb : Array.Empty<UnitRecord>(),
                Fielded = fielded[p.Id],
            });
        return rec;
    }

    private static UnitRecord[] Units(UnitInstance[] board)
    {
        var list = new List<UnitRecord>();
        foreach (var u in board)
            if (u != null) list.Add(new UnitRecord { Id = u.Def.Id, Lvl = u.Level, Atk = u.Attack, Hp = u.Health });
        return list.ToArray();
    }

    /// <summary>Quân có ở đúng một bên → ghi 1 trận, thắng nếu bên đó thắng. Bỏ trận hoà.</summary>
    private static void CountExclusive(Dictionary<string, int[]> stats, MatchBattle b)
    {
        if (b.Result.Winner == BattleOutcome.Draw) return;
        var a = Ids(b.BoardA);
        var o = Ids(b.BoardB);
        foreach (var id in a) if (!o.Contains(id)) Add(stats, id, b.Result.Winner == BattleOutcome.SideAWins);
        foreach (var id in o) if (!a.Contains(id)) Add(stats, id, b.Result.Winner == BattleOutcome.SideBWins);
    }

    private static HashSet<string> Ids(UnitInstance[] board)
    {
        var set = new HashSet<string>();
        foreach (var u in board) if (u != null) set.Add(u.Def.Id);
        return set;
    }

    private static void Add(Dictionary<string, int[]> stats, string id, bool won)
    {
        if (!stats.TryGetValue(id, out var s)) stats[id] = s = new int[2];
        s[0]++;
        if (won) s[1]++;
    }

    private static void Count(Dictionary<string, int> fielded, UnitRecord[] board)
    {
        foreach (var u in board) fielded[u.Id] = fielded.TryGetValue(u.Id, out var n) ? n + 1 : 1;
    }
}

/// <summary>Tạo agent theo tên: heuristic (BotPlayer), heuristic0 (không reroll), search (SearchAgent, cần kho bóng), rl:&lt;model.onnx&gt;.</summary>
public static class AgentFactory
{
    public static bool NeedsGhosts(IEnumerable<string> agents) => agents.Any(a => a.StartsWith("search"));

    public static IAgent Create(string name, MatchPlayer player, GhostPool ghosts) =>
        name.StartsWith("rl:") ? new Rl.RlAgent(name[3..])                       // policy RL đã xuất ONNX (B8), chọn tất định
        : name.StartsWith("rls:") ? new Rl.RlAgent(name[4..]) { Sample = true }  // lấy mẫu theo softmax (đa dạng hơn)
        : name switch
    {
        "heuristic" => player.Bot,
        "random" => new RandomAgent(),
        "heuristic0" => new BotPlayer(player.Shop) { MaxRerollsPerTurn = 0 },
        "search" => new SearchAgent(ghosts),
        "search8" => new SearchAgent(ghosts) { Samples = 8 },
        _ => throw new ArgumentException($"Agent không hỗ trợ: {name}"),
    };
}

/// <summary>Mốc trình độ thấp nhất: mua quân ngẫu nhiên vào ô trống hoặc gộp, không reroll, không xếp.</summary>
public sealed class RandomAgent : IAgent
{
    public void Act(ShopLogic shop)
    {
        var st = shop.State;
        for (int guard = 0; guard < 20; guard++)
        {
            var options = new List<(int s, int b)>();
            for (int s = 0; s < GameRules.ShopSize; s++)
                for (int b = 0; b < GameRules.BoardSize; b++)
                    if (shop.CheckBuy(s, b) == ShopResult.Ok) options.Add((s, b));
            if (options.Count == 0) return;
            var (si, bi) = options[shop.Random.Next(options.Count)];
            shop.Buy(si, bi);
        }
    }
}

public sealed class MatchRecord
{
    public int Seed { get; set; }
    public int Rounds { get; set; }
    public int BattleCount { get; set; }
    public int Draws { get; set; }
    public List<PlayerRecord> Players { get; set; } = new();
    public List<BattleRecord> Battles { get; set; }
    /// <summary>Theo quân: số trận chỉ một bên có quân đó (không hoà) và số trận bên đó thắng. Không ghi ra jsonl.</summary>
    [JsonIgnore] public Dictionary<string, int[]> UnitBattles { get; } = new();
    /// <summary>Quân hai bên của mỗi trận không hoà + bên A thắng không (chỉ khi collectPairs, cho hồi quy).</summary>
    [JsonIgnore] public List<(string[] A, string[] B, bool AWins)> Pairs { get; } = new();
    /// <summary>Đội mang vào trận theo vòng (chỉ khi gom bóng).</summary>
    [JsonIgnore] public List<(int Round, UnitInstance[] Board)> Boards { get; } = new();
}

public sealed class PlayerRecord
{
    public string Id { get; set; }
    public string Agent { get; set; }
    public int Placement { get; set; }
    public int Hp { get; set; }
    public int Wins { get; set; }
    public UnitRecord[] FinalBoard { get; set; }
    /// <summary>Số vòng mỗi loại quân có mặt trên bàn khi vào trận.</summary>
    public Dictionary<string, int> Fielded { get; set; }
}

public sealed class BattleRecord
{
    public int Round { get; set; }
    public string A { get; set; }
    public string B { get; set; }
    public bool Ghost { get; set; }
    public int Winner { get; set; }
    public int Turns { get; set; }
    public UnitRecord[] BoardA { get; set; }
    public UnitRecord[] BoardB { get; set; }
}

public sealed class UnitRecord
{
    public string Id { get; set; }
    public int Lvl { get; set; }
    public int Atk { get; set; }
    public int Hp { get; set; }
}
