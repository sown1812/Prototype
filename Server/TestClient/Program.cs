using System.Net.WebSockets;
using System.Text;
using System.Text.Json;
using Game.Logic;
using Game.Net;
using Game.Server;

// Client giả lập kiểm tra server.
// dotnet run --project Server/TestClient -- <kịch bản> [ws://localhost:5080/ws] [số người]
//   quick     : N người tìm trận nhanh, chơi hết ván, so kết quả mô phỏng lại (mặc định)
//   rooms     : người 0 tạo phòng riêng, người khác vào bằng mã, chủ phòng bắt đầu; đếm trận xem (spectate)
//   reconnect : 2 người, người 1 rớt mạng giữa ván rồi vào lại bằng token
//   spam      : gửi 300 tin liên tục, server phải còn sống
//   rank      : 2 người có khoá hồ sơ chơi phòng nhanh, kiểm tra điểm rank, hồ sơ, bảng xếp hạng, /leaderboard
//   tft*      : phòng TFT 8 người ở /tft – xem TftScenarios.cs (tft, tft-load, tft-reconnect, tft-private)
string scenario = args.Length > 0 ? args[0] : "quick";
if (scenario.StartsWith("tft"))
    return await TftScenarios.Run(scenario, args.Length > 1 ? args[1] : "ws://localhost:5080/tft", args.Length > 2 ? int.Parse(args[2]) : 0);
string url = args.Length > 1 ? args[1] : "ws://localhost:5080/ws";
int humans = args.Length > 2 ? int.Parse(args[2]) : scenario == "rooms" ? 3 : 2;
string unitsDir = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../../../Assets/_Game/Data/Units"));
if (!Directory.Exists(unitsDir)) unitsDir = Path.GetFullPath("Assets/_Game/Data/Units");

var defs = UnitDataLoader.Load(unitsDir);
var defsById = NetUtil.DefsById(defs);
var abilities = AbilityRegistry.CreateDefault();
var json = new JsonSerializerOptions { IncludeFields = true };
var stats = new Stats();

int exit = scenario switch
{
    "rooms" => await Rooms(),
    "reconnect" => await ReconnectTest(),
    "spam" => await Spam(),
    "rank" => await RankTest(),
    _ => await Quick(),
};
Console.WriteLine($"DONE scenario={scenario} battles={stats.Battles} spectated={stats.Spectated} mismatches={stats.Mismatches} rejoins={stats.Rejoins} balanceMsgs={stats.BalanceMsgs} exit={exit}");
return exit;

async Task<int> Quick()
{
    var players = Enumerable.Range(0, humans).Select(i => new Bot(i, url, json, defsById, abilities, stats)).ToArray();
    var results = await Task.WhenAll(players.Select(p => p.RunAsync(b => b.Send(NetMessage.Of(MsgType.QuickMatch)))));
    return stats.Mismatches == 0 && results.All(r => r >= 1) ? 0 : 1;
}

async Task<int> Rooms()
{
    var host = new Bot(0, url, json, defsById, abilities, stats);
    var codeReady = new TaskCompletionSource<string>();
    host.OnLobby = l =>
    {
        codeReady.TrySetResult(l.roomId);
        // Chủ phòng bắt đầu khi đủ người thật.
        if (l.players.Length >= humans) host.Send(NetMessage.Of(MsgType.StartRoom));
    };
    var hostTask = host.RunAsync(b => b.Send(NetMessage.Of(MsgType.CreateRoom)));
    string code = await codeReady.Task.WaitAsync(TimeSpan.FromSeconds(10));
    Console.WriteLine("room code: " + code);
    var guests = Enumerable.Range(1, humans - 1).Select(i => new Bot(i, url, json, defsById, abilities, stats)).ToArray();
    var guestTasks = guests.Select(g => g.RunAsync(b => b.Send(new NetMessage { type = MsgType.JoinRoom, roomCode = code.ToLowerInvariant() })));
    var results = await Task.WhenAll(guestTasks.Prepend(hostTask));
    bool sameRoom = guests.All(g => g.RoomSeen == code) && host.RoomSeen == code;
    Console.WriteLine($"same room: {sameRoom}, placements [{string.Join(",", results)}]");
    return stats.Mismatches == 0 && sameRoom && results.All(r => r >= 1) ? 0 : 1;
}

async Task<int> ReconnectTest()
{
    var stayer = new Bot(0, url, json, defsById, abilities, stats);
    var dropper = new Bot(1, url, json, defsById, abilities, stats) { DropAtRound = 2 };
    var results = await Task.WhenAll(stayer.RunAsync(b => b.Send(NetMessage.Of(MsgType.QuickMatch))),
                                     dropper.RunAsync(b => b.Send(NetMessage.Of(MsgType.QuickMatch))));
    Console.WriteLine($"placements [{string.Join(",", results)}], dropper rejoined={dropper.Rejoined}");
    return stats.Mismatches == 0 && dropper.Rejoined && results.All(r => r >= 1) ? 0 : 1;
}

async Task<int> Spam()
{
    using var ws = new ClientWebSocket();
    await ws.ConnectAsync(new Uri(url), CancellationToken.None);
    var bytes = Encoding.UTF8.GetBytes(JsonSerializer.Serialize(NetMessage.Of(MsgType.Reroll), json));
    int sent = 0;
    try
    {
        for (; sent < 300; sent++) await ws.SendAsync(bytes, WebSocketMessageType.Text, true, CancellationToken.None);
    }
    catch (WebSocketException) { }
    // Server phải vẫn trả lời /health.
    using var http = new HttpClient();
    var health = await http.GetStringAsync(url.Replace("ws://", "http://").Replace("/ws", "/health"));
    Console.WriteLine($"sent {sent}, health: {health}");
    return health.Contains("\"ok\":true") ? 0 : 1;
}

async Task<int> RankTest()
{
    string run = Guid.NewGuid().ToString("N")[..6];
    var players = Enumerable.Range(0, 2).Select(i => new Bot(i, url, json, defsById, abilities, stats) { Profile = "test-" + run + "-" + i }).ToArray();
    var placements = await Task.WhenAll(players.Select(p => p.RunAsync(b => b.Send(NetMessage.Of(MsgType.QuickMatch)))));
    bool ok = placements.All(r => r >= 1);
    foreach (var p in players)
    {
        var (profile, board) = await Query(p.Profile);
        bool expected = profile.games >= 1 && profile.rating == p.RatingAfter && p.RatingBefore > 0
            && (p.Placement == 1 ? p.RatingAfter > p.RatingBefore : true) && profile.recent.Length >= 1
            && profile.recent[0].placement == p.Placement && board.Any(e => e.id == profile.id);
        Console.WriteLine($"[{p.Profile}] #{p.Placement} rating {p.RatingBefore}->{p.RatingAfter} tier={p.Tier} profile games={profile.games} rank={profile.rank} ok={expected}");
        ok &= expected;
    }
    using var http = new HttpClient();
    string lb = await http.GetStringAsync(url.Replace("ws://", "http://").Replace("/ws", "/leaderboard"));
    ok &= lb.Contains("\"rating\"");
    return stats.Mismatches == 0 && ok ? 0 : 1;
}

async Task<(ProfileDto, LeaderboardEntryDto[])> Query(string profileKey)
{
    using var ws = new ClientWebSocket();
    await ws.ConnectAsync(new Uri(url), CancellationToken.None);
    async Task Send(NetMessage m) => await ws.SendAsync(Encoding.UTF8.GetBytes(JsonSerializer.Serialize(m, json)), WebSocketMessageType.Text, true, CancellationToken.None);
    await Send(new NetMessage { type = MsgType.Hello, name = "Q", profile = profileKey });
    await Send(NetMessage.Of(MsgType.GetProfile));
    await Send(NetMessage.Of(MsgType.GetLeaderboard));
    ProfileDto profile = null;
    LeaderboardEntryDto[] board = null;
    var buffer = new byte[256 * 1024];
    while (profile == null || board == null)
    {
        int len = 0;
        WebSocketReceiveResult r;
        do { r = await ws.ReceiveAsync(new ArraySegment<byte>(buffer, len, buffer.Length - len), CancellationToken.None); len += r.Count; } while (!r.EndOfMessage);
        var msg = JsonSerializer.Deserialize<NetMessage>(buffer.AsSpan(0, len), json);
        if (msg.type == MsgType.Profile) profile = msg.profileInfo;
        if (msg.type == MsgType.Leaderboard) board = msg.leaderboard;
    }
    return (profile, board);
}

sealed class Stats
{
    public int Battles, Spectated, Mismatches, Rejoins, BalanceMsgs;
}

/// <summary>Người chơi giả: thao tác ngẫu nhiên, sẵn sàng, xem trận, mô phỏng lại để so.</summary>
sealed class Bot
{
    private readonly int _index;
    private readonly string _url;
    private readonly JsonSerializerOptions _json;
    private readonly IDictionary<string, UnitDef> _baseDefs;
    // Bản riêng của mỗi bot – áp bản cân bằng của phòng giống OnlineSession.
    private IDictionary<string, UnitDef> _defs;
    private AbilityRegistry _abilities;
    private readonly Stats _stats;
    private readonly Random _rng;
    private ClientWebSocket _ws;
    private string _token = "";
    private int _lastRound;

    public Action<LobbyDto> OnLobby;
    public int DropAtRound = -1;
    public bool Rejoined;
    public string RoomSeen = "";
    public string Profile = "";
    public int Placement, RatingBefore, RatingAfter;
    public string Tier = "";

    public Bot(int index, string url, JsonSerializerOptions json, IDictionary<string, UnitDef> defs, AbilityRegistry abilities, Stats stats)
    {
        _index = index;
        _url = url;
        _json = json;
        _baseDefs = defs;
        _defs = new Dictionary<string, UnitDef>(defs);
        _abilities = AbilityRegistry.CreateDefault();
        _stats = stats;
        _rng = new Random(index * 31 + 7);
    }

    public void Send(NetMessage m)
    {
        var bytes = Encoding.UTF8.GetBytes(JsonSerializer.Serialize(m, _json));
        lock (this) _ws.SendAsync(bytes, WebSocketMessageType.Text, true, CancellationToken.None).GetAwaiter().GetResult();
    }

    /// <summary>Chạy tới khi hết ván. Trả hạng (0 nếu lỗi).</summary>
    public async Task<int> RunAsync(Action<Bot> afterHello)
    {
        bool first = true;
        while (true)
        {
            _ws = new ClientWebSocket();
            await _ws.ConnectAsync(new Uri(_url), CancellationToken.None);
            Send(new NetMessage { type = MsgType.Hello, name = "Tester" + _index, token = first ? "" : _token, profile = Profile });
            if (first) afterHello(this);
            first = false;
            var r = await Loop();
            if (r >= 0) return r;
            Console.WriteLine($"[{_index}] reconnecting with token…");
            await Task.Delay(500);
        }
    }

    /// <summary>≥ 1 = hạng khi hết ván; -1 = tự ngắt để thử kết nối lại.</summary>
    private async Task<int> Loop()
    {
        var buffer = new byte[256 * 1024];
        while (_ws.State == WebSocketState.Open)
        {
            int len = 0;
            WebSocketReceiveResult r;
            try
            {
                do
                {
                    r = await _ws.ReceiveAsync(new ArraySegment<byte>(buffer, len, buffer.Length - len), CancellationToken.None);
                    len += r.Count;
                } while (!r.EndOfMessage);
            }
            catch (WebSocketException) { return 0; }
            if (r.MessageType == WebSocketMessageType.Close) break;
            var msg = JsonSerializer.Deserialize<NetMessage>(buffer.AsSpan(0, len), _json);

            switch (msg.type)
            {
                case MsgType.Welcome:
                    if (string.IsNullOrEmpty(_token)) _token = msg.token;
                    break;
                case MsgType.Balance:
                    _defs = new Dictionary<string, UnitDef>(_baseDefs);
                    msg.balance.ApplyDefs(_defs);
                    _abilities = AbilityRegistry.CreateDefault();
                    msg.balance.ApplyAbilities(_abilities);
                    Interlocked.Increment(ref _stats.BalanceMsgs);
                    if (msg.defsHash != NetUtil.DefsHash(_defs.Values))
                    {
                        Console.WriteLine($"[{_index}] BALANCE HASH MISMATCH {msg.defsHash}");
                        Interlocked.Increment(ref _stats.Mismatches);
                    }
                    break;
                case MsgType.Rejoined:
                    Rejoined = true;
                    Interlocked.Increment(ref _stats.Rejoins);
                    Console.WriteLine($"[{_index}] REJOINED room {msg.roomCode}");
                    break;
                case MsgType.Lobby:
                    RoomSeen = msg.lobby.roomId;
                    OnLobby?.Invoke(msg.lobby);
                    break;
                case MsgType.State:
                    var s = msg.state;
                    RoomSeen = s.roomId;
                    if (s.phase == nameof(MatchPhase.Prep) && s.round != _lastRound && s.lastResult == "")
                    {
                        _lastRound = s.round;
                        if (s.round == DropAtRound)
                        {
                            DropAtRound = -1;
                            Console.WriteLine($"[{_index}] DROPPING connection at round {s.round}");
                            _ws.Abort();
                            return -1;
                        }
                        for (int k = 0; k < 6; k++)
                        {
                            switch (_rng.Next(4))
                            {
                                case 0: Send(NetMessage.Action(MsgType.Buy, _rng.Next(5), _rng.Next(5))); break;
                                case 1: Send(NetMessage.Action(MsgType.Move, _rng.Next(5), _rng.Next(5))); break;
                                case 2: Send(NetMessage.Action(MsgType.BuyFood, _rng.Next(2), _rng.Next(5))); break;
                                default: Send(NetMessage.Of(MsgType.Reroll)); break;
                            }
                        }
                        Send(NetMessage.Of(MsgType.Ready));
                    }
                    break;
                case MsgType.Battle:
                    var b = msg.battle;
                    var result = NetUtil.Resimulate(b, _defs, _abilities);
                    string local = result.Winner == BattleOutcome.Draw ? "draw" : (result.Winner == BattleOutcome.SideAWins) == b.selfIsA ? "win" : "loss";
                    Interlocked.Increment(ref _stats.Battles);
                    if (b.spectating) Interlocked.Increment(ref _stats.Spectated);
                    if (local != b.outcome)
                    {
                        Interlocked.Increment(ref _stats.Mismatches);
                        Console.WriteLine($"[{_index}] MISMATCH round {b.round}: server={b.outcome} local={local}");
                    }
                    Send(NetMessage.Of(MsgType.BattleDone));
                    break;
                case MsgType.GameOver:
                    Console.WriteLine($"[{_index}] GAME OVER #{msg.result.placement}");
                    Placement = msg.result.placement;
                    RatingBefore = msg.result.ratingBefore;
                    RatingAfter = msg.result.ratingAfter;
                    Tier = msg.result.tier;
                    try { await _ws.CloseAsync(WebSocketCloseStatus.NormalClosure, "done", CancellationToken.None); } catch (WebSocketException) { }
                    return msg.result.placement;
                case MsgType.Error:
                    Console.WriteLine($"[{_index}] error: {msg.message}");
                    break;
            }
        }
        return 0;
    }
}
