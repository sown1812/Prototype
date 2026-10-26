using System.Text.Json;
using System.Text.Json.Serialization;
using Game.Logic;

namespace Game.Server;

/// <summary>
/// Ghi mỗi ván đã xong thành một dòng JSON ở <c>&lt;data&gt;/telemetry/games-YYYYMMDD.jsonl</c>, cùng schema với
/// <c>games.jsonl</c> của BalanceSim (thêm room/variant/balanceVersion/humans) → phân tích bằng chính công cụ B3/B6
/// (<c>python -m balance.telemetry collect</c>). Không ghi tên hay khoá hồ sơ – chỉ id ghế trong phòng.
/// </summary>
public sealed class TelemetryWriter
{
    private static readonly JsonSerializerOptions Json = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
    };

    private readonly string _dir;
    private readonly ILogger<TelemetryWriter> _log;
    private readonly object _sync = new();

    public bool Enabled { get; }

    public TelemetryWriter(string dataDir, bool enabled, ILogger<TelemetryWriter> log)
    {
        _dir = Path.Combine(dataDir, "telemetry");
        _log = log;
        Enabled = enabled;
        if (enabled) Directory.CreateDirectory(_dir);
    }

    public void Write(GameRecord record) => Append(record, "games");

    /// <summary>Ván TFT ghi riêng vào <c>tft-games-YYYYMMDD.jsonl</c>.</summary>
    public void WriteTft(TftGameRecord record) => Append(record, "tft-games");

    private void Append<T>(T record, string prefix)
    {
        if (!Enabled) return;
        try
        {
            string line = JsonSerializer.Serialize(record, Json);
            string path = Path.Combine(_dir, $"{prefix}-{DateTime.UtcNow:yyyyMMdd}.jsonl");
            lock (_sync) File.AppendAllText(path, line + "\n");
        }
        catch (Exception e)
        {
            _log.LogError(e, "Không ghi được telemetry");
        }
    }
}

/// <summary>Gom dữ liệu một ván trong Room (gọi trong lock của Room).</summary>
public sealed class GameRecorder
{
    private readonly Dictionary<string, Dictionary<string, int>> _fielded = new();
    private readonly Dictionary<string, UnitRecord[]> _lastBoard = new();
    private readonly List<BattleRecord> _battles = new();
    private int _draws;

    public void AddRound(Match match)
    {
        foreach (var b in match.LastBattles)
        {
            if (b.Result.Winner == BattleOutcome.Draw) _draws++;
            var a = Units(b.BoardA);
            var o = Units(b.BoardB);
            Field(b.PlayerAId, a);
            if (!b.BIsGhost) Field(b.PlayerBId, o);
            _battles.Add(new BattleRecord
            {
                Round = match.Round, A = b.PlayerAId, B = b.PlayerBId, Ghost = b.BIsGhost,
                Winner = (int)b.Result.Winner, Turns = b.Result.Turns, BoardA = a, BoardB = o,
            });
        }
    }

    public GameRecord Build(Match match, int seed, string roomId, bool isPrivate, BalanceVariant variant)
    {
        // Id ghế p0..p3 thay cho id kết nối – nhất quán giữa danh sách người chơi và từng trận.
        var seat = new Dictionary<string, string>();
        for (int i = 0; i < match.Players.Count; i++) seat[match.Players[i].Id] = "p" + i;
        string S(string id) => id != null && seat.TryGetValue(id, out var s) ? s : "";
        foreach (var b in _battles)
        {
            b.A = S(b.A);
            b.B = S(b.B);
        }
        return new GameRecord
        {
            Seed = seed,
            Rounds = match.Round,
            BattleCount = _battles.Count,
            Draws = _draws,
            Room = roomId,
            Private = isPrivate,
            Variant = variant.Name,
            BalanceVersion = variant.Dto.version,
            BalanceHash = variant.Dto.Hash(),
            EndedAt = DateTime.UtcNow,
            Humans = match.Players.Count(p => !p.IsBot),
            Players = match.Players.Select(p => new PlayerRecord
            {
                Id = S(p.Id),
                Agent = p.IsBot ? "bot" : "human",
                Placement = p.Placement,
                Hp = p.State.Hp,
                Wins = p.State.Wins,
                FinalBoard = _lastBoard.TryGetValue(p.Id, out var fb) ? fb : Array.Empty<UnitRecord>(),
                Fielded = _fielded.TryGetValue(p.Id, out var f) ? f : new Dictionary<string, int>(),
            }).ToList(),
            Battles = _battles,
        };
    }

    private void Field(string playerId, UnitRecord[] board)
    {
        _lastBoard[playerId] = board;
        if (!_fielded.TryGetValue(playerId, out var f)) _fielded[playerId] = f = new Dictionary<string, int>();
        foreach (var u in board) f[u.Id] = f.TryGetValue(u.Id, out var n) ? n + 1 : 1;
    }

    private static UnitRecord[] Units(UnitInstance[] board) =>
        board.Where(u => u != null).Select(u => new UnitRecord { Id = u.Def.Id, Lvl = u.Level, Atk = u.Attack, Hp = u.Health }).ToArray();
}

public sealed class GameRecord
{
    public int Seed { get; set; }
    public int Rounds { get; set; }
    public int BattleCount { get; set; }
    public int Draws { get; set; }
    public string Room { get; set; }
    public bool Private { get; set; }
    public string Variant { get; set; }
    public string BalanceVersion { get; set; }
    public string BalanceHash { get; set; }
    public DateTime EndedAt { get; set; }
    public int Humans { get; set; }
    public List<PlayerRecord> Players { get; set; }
    public List<BattleRecord> Battles { get; set; }
}

public sealed class PlayerRecord
{
    public string Id { get; set; }
    public string Agent { get; set; }
    public int Placement { get; set; }
    public int Hp { get; set; }
    public int Wins { get; set; }
    public UnitRecord[] FinalBoard { get; set; }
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
