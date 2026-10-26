using System.Diagnostics;
using System.Net.WebSockets;
using System.Text;
using System.Text.Json;
using Game.Logic.Tft;
using Game.Net;

/// <summary>
/// Kịch bản kiểm tra phòng TFT 8 người (giao thức v2, endpoint /tft):
///   tft           : N người giả (mặc định 8) tìm trận nhanh, chơi hết ván
///   tft-load      : N phòng × 8 người chơi song song (mặc định 4), đo CPU server qua /health
///   tft-reconnect : 8 người, người 1 rớt mạng ở vòng 4 rồi vào lại bằng token
///   tft-private   : người 0 tạo phòng riêng, N−1 người vào bằng mã, chủ phòng bắt đầu (bot lấp chỗ)
/// Mỗi trận nhận được đều giải mã và kiểm tra (End khớp phe thắng, Uid trong nhật ký có trong đội hình).
/// </summary>
static class TftScenarios
{
    public static readonly JsonSerializerOptions Json = new() { IncludeFields = true };

    public static async Task<int> Run(string scenario, string url, int count)
    {
        var stats = new TftStats();
        var sw = Stopwatch.StartNew();
        long cpuBefore = await ServerCpuMs(url);
        int exit = scenario switch
        {
            "tft-load" => await Load(url, count > 0 ? count : 4, stats),
            "tft-reconnect" => await Reconnect(url, stats),
            "tft-private" => await Private(url, count > 0 ? count : 3, stats),
            _ => await Quick(url, count > 0 ? count : 8, stats),
        };
        long cpuAfter = await ServerCpuMs(url);
        double wall = sw.Elapsed.TotalSeconds;
        if (cpuBefore >= 0 && cpuAfter >= 0)
            Console.WriteLine($"server CPU {(cpuAfter - cpuBefore) / 1000.0:F1}s over {wall:F1}s wall = {(cpuAfter - cpuBefore) / 10.0 / wall:F1}% of one core");
        bool clean = stats.ServerErrors == 0 && stats.BadCombats == 0;
        Console.WriteLine($"DONE scenario={scenario} games={stats.Games} combats={stats.Combats} spectated={stats.Spectated} " +
                          $"avgCombatKB={stats.AvgCombatKb:F1} maxCombatKB={stats.MaxCombatBytes / 1024.0:F1} actions={stats.Actions} " +
                          $"rejected={stats.Rejected} serverErrors={stats.ServerErrors} badCombats={stats.BadCombats} rejoins={stats.Rejoins} " +
                          $"wall={wall:F1}s exit={(clean ? exit : 1)}");
        return clean ? exit : 1;
    }

    private static async Task<int> Quick(string url, int n, TftStats stats)
    {
        var players = Enumerable.Range(0, n).Select(i => new TftFakePlayer(i, url, stats)).ToArray();
        var placements = await Task.WhenAll(players.Select(p => p.RunAsync(b => b.Send(TftMessage.Of(TftMsgType.QuickMatch)))));
        Console.WriteLine($"placements [{string.Join(",", placements)}]");
        return placements.All(r => r >= 1 && r <= 8) ? 0 : 1;
    }

    private static async Task<int> Load(string url, int rooms, TftStats stats)
    {
        var players = Enumerable.Range(0, rooms * 8).Select(i => new TftFakePlayer(i, url, stats)).ToArray();
        var placements = await Task.WhenAll(players.Select(p => p.RunAsync(b => b.Send(TftMessage.Of(TftMsgType.QuickMatch)))));
        int roomsSeen = players.Select(p => p.RoomSeen).Distinct().Count();
        Console.WriteLine($"rooms {roomsSeen}, games finished {placements.Count(r => r >= 1)}/{players.Length}");
        return roomsSeen == rooms && placements.All(r => r >= 1 && r <= 8) ? 0 : 1;
    }

    private static async Task<int> Reconnect(string url, TftStats stats)
    {
        var players = Enumerable.Range(0, 8).Select(i => new TftFakePlayer(i, url, stats) { DropAtRound = i == 1 ? 4 : -1 }).ToArray();
        var placements = await Task.WhenAll(players.Select(p => p.RunAsync(b => b.Send(TftMessage.Of(TftMsgType.QuickMatch)))));
        Console.WriteLine($"placements [{string.Join(",", placements)}], dropper rejoined={players[1].Rejoined}");
        return players[1].Rejoined && placements.All(r => r >= 1) ? 0 : 1;
    }

    private static async Task<int> Private(string url, int humans, TftStats stats)
    {
        var host = new TftFakePlayer(0, url, stats);
        var code = new TaskCompletionSource<string>();
        host.OnLobby = l =>
        {
            code.TrySetResult(l.roomId);
            if (l.players.Length >= humans) host.Send(TftMessage.Of(TftMsgType.StartRoom));
        };
        var hostTask = host.RunAsync(b => b.Send(TftMessage.Of(TftMsgType.CreateRoom)));
        string roomCode = await code.Task.WaitAsync(TimeSpan.FromSeconds(10));
        Console.WriteLine("room code: " + roomCode);
        var guests = Enumerable.Range(1, humans - 1).Select(i => new TftFakePlayer(i, url, stats)).ToArray();
        var tasks = guests.Select(g => g.RunAsync(b => b.Send(new TftMessage { type = TftMsgType.JoinRoom, roomCode = roomCode.ToLowerInvariant() })));
        var placements = await Task.WhenAll(tasks.Prepend(hostTask));
        bool sameRoom = guests.All(g => g.RoomSeen == roomCode) && host.RoomSeen == roomCode;
        Console.WriteLine($"same room: {sameRoom}, placements [{string.Join(",", placements)}]");
        return sameRoom && placements.All(r => r >= 1) ? 0 : 1;
    }

    /// <summary>Thời gian CPU của server (ms) từ /health, −1 nếu không đọc được.</summary>
    private static async Task<long> ServerCpuMs(string wsUrl)
    {
        try
        {
            var uri = new UriBuilder(wsUrl) { Scheme = wsUrl.StartsWith("wss") ? "https" : "http", Path = "/health" }.Uri;
            using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(5) };
            using var doc = JsonDocument.Parse(await http.GetStringAsync(uri));
            return doc.RootElement.GetProperty("cpuMs").GetInt64();
        }
        catch (Exception)
        {
            return -1;
        }
    }
}

sealed class TftStats
{
    public int Games, Combats, Spectated, Actions, Rejected, ServerErrors, BadCombats, Rejoins;
    public long CombatBytes, MaxCombatBytes;
    public double AvgCombatKb => Combats == 0 ? 0 : CombatBytes / 1024.0 / Combats;
}

/// <summary>
/// Người chơi giả: mua tướng hợp túi tiền, đưa lên sân cho đủ cấp, lắp đồ, mua EXP khi dư vàng, rồi Sẵn sàng.
/// Mỗi lần chỉ một thao tác đang chờ trả lời; giãn 60 ms giữa hai tin để không chạm giới hạn chống spam (20 tin/giây).
/// </summary>
sealed class TftFakePlayer
{
    private const int MaxActionsPerRound = 12;
    private readonly int _index;
    private readonly string _url;
    private readonly TftStats _stats;
    private readonly SemaphoreSlim _sendLock = new(1, 1);
    private ClientWebSocket _ws;
    private string _token = "";
    private bool _pending, _readySent;
    private int _round = -1, _actionsThisRound, _placement;
    private bool _rerolledThisRound;

    public int DropAtRound { get; init; } = -1;
    public bool Rejoined { get; private set; }
    public string RoomSeen { get; private set; } = "";
    public Action<TftLobbyDto> OnLobby { get; set; }

    public TftFakePlayer(int index, string url, TftStats stats)
    {
        _index = index;
        _url = url;
        _stats = stats;
    }

    public void Send(TftMessage msg) => _ = SendAsync(msg);

    private async Task SendAsync(TftMessage msg)
    {
        var bytes = Encoding.UTF8.GetBytes(JsonSerializer.Serialize(msg, TftScenarios.Json));
        await _sendLock.WaitAsync();
        try
        {
            await Task.Delay(60);
            if (_ws.State == WebSocketState.Open)
                await _ws.SendAsync(bytes, WebSocketMessageType.Text, true, CancellationToken.None);
        }
        catch (WebSocketException) { }
        finally { _sendLock.Release(); }
    }

    /// <summary>Chơi tới hết ván; trả hạng (0 nếu không nhận được game_over).</summary>
    public async Task<int> RunAsync(Action<TftFakePlayer> join)
    {
        bool reconnecting = false;
        var deadline = DateTime.UtcNow.AddMinutes(10);
        while (DateTime.UtcNow < deadline)
        {
            _ws = new ClientWebSocket();
            await _ws.ConnectAsync(new Uri(_url), CancellationToken.None);
            var outcome = await SessionAsync(join, reconnecting);
            if (outcome != "drop") break;
            reconnecting = true;
            await Task.Delay(1000);
        }
        return _placement;
    }

    private async Task<string> SessionAsync(Action<TftFakePlayer> join, bool reconnecting)
    {
        var buffer = new byte[64 * 1024];
        using var ms = new MemoryStream();
        while (_ws.State == WebSocketState.Open)
        {
            ms.SetLength(0);
            WebSocketReceiveResult r;
            do
            {
                try { r = await _ws.ReceiveAsync(buffer, CancellationToken.None); }
                catch (WebSocketException) { return "closed"; }
                if (r.MessageType == WebSocketMessageType.Close) return "closed";
                ms.Write(buffer, 0, r.Count);
            } while (!r.EndOfMessage);

            var msg = JsonSerializer.Deserialize<TftMessage>(ms.ToArray(), TftScenarios.Json);
            switch (msg.type)
            {
                case TftMsgType.Welcome:
                    Send(new TftMessage { type = TftMsgType.Hello, name = "Test " + _index, token = reconnecting ? _token : "", profile = "tft-test-" + _index });
                    if (!reconnecting)
                    {
                        _token = msg.token;
                        join(this);
                    }
                    break;
                case TftMsgType.Rejoined:
                    Rejoined = true;
                    Interlocked.Increment(ref _stats.Rejoins);
                    _pending = false;
                    break;
                case TftMsgType.Lobby:
                    RoomSeen = msg.lobby.roomId;
                    OnLobby?.Invoke(msg.lobby);
                    break;
                case TftMsgType.State:
                    RoomSeen = msg.state.roomId;
                    if (DropAtRound > 0 && !Rejoined && msg.state.round >= DropAtRound)
                    {
                        _ws.Abort();
                        return "drop";
                    }
                    OnState(msg.state);
                    break;
                case TftMsgType.Combat:
                    CheckCombat(msg.combat, ms.Length);
                    Send(TftMessage.Of(TftMsgType.CombatDone));
                    break;
                case TftMsgType.GameOver:
                    _placement = msg.result.placement;
                    Interlocked.Increment(ref _stats.Games);
                    try { await _ws.CloseAsync(WebSocketCloseStatus.NormalClosure, "done", CancellationToken.None); }
                    catch (WebSocketException) { }
                    return "over";
                case TftMsgType.Error:
                    Interlocked.Increment(ref _stats.ServerErrors);
                    Console.WriteLine($"[{_index}] server error: {msg.message}");
                    break;
            }
        }
        return "closed";
    }

    private void OnState(TftStateDto s)
    {
        if (s.lastAction.Length > 0)
        {
            _pending = false;
            if (s.lastResult != nameof(ShopError.None))
            {
                Interlocked.Increment(ref _stats.Rejected);
                Console.WriteLine($"[{_index}] round {s.round}: {s.lastAction} rejected ({s.lastResult})");
            }
        }
        if (s.round != _round)
        {
            _round = s.round;
            _readySent = false;
            _rerolledThisRound = false;
            _actionsThisRound = 0;
        }
        if (s.phase != nameof(TftPhase.Prep) || s.placement > 0 || _pending || _readySent) return;

        var action = _actionsThisRound < MaxActionsPerRound ? Decide(TftNet.ToPlayer(s, "me")) : null;
        if (action == null)
        {
            _readySent = true;
            action = TftMessage.Of(TftMsgType.Ready);
        }
        else
        {
            _actionsThisRound++;
            Interlocked.Increment(ref _stats.Actions);
        }
        _pending = true;
        Send(action);
    }

    private TftMessage Decide(TftPlayer p)
    {
        // 1. Sân chưa đủ cấp → đưa tướng hàng chờ lên.
        if (p.BoardCount < p.BoardLimit)
            for (int i = 0; i < p.Bench.Length; i++)
                if (p.Bench[i] != null && TftMatch.FreeCell(p, p.Bench[i].Def.Range <= 1) is Cell cell)
                    return TftMessage.Move(Location.Bench(i), Location.Board(cell));
        // 2. Lắp đồ cho tướng trên sân còn chỗ.
        for (int i = 0; i < p.ItemBench.Length; i++)
        {
            if (p.ItemBench[i] == null) continue;
            foreach (var (where, c) in p.AllChampions())
                if (where.Kind == LocationKind.Board && !c.ItemsFull) return TftMessage.Equip(i, where);
        }
        // 3. Hàng chờ đầy → bán tướng 1★ rẻ nhất.
        if (p.FirstFreeBench() < 0)
        {
            int cheapest = -1;
            for (int i = 0; i < p.Bench.Length; i++)
                if (p.Bench[i].Star == 1 && (cheapest < 0 || p.Bench[i].Def.Cost < p.Bench[cheapest].Def.Cost)) cheapest = i;
            if (cheapest >= 0) return TftMessage.Sell(Location.Bench(cheapest));
        }
        // 4. Mua tướng hợp túi tiền (giữ lại 2 vàng cho đổi cửa hàng).
        else
            for (int i = 0; i < p.Shop.Length; i++)
                if (p.Shop[i] != null && p.Shop[i].Cost + TftRules.RerollCost <= p.Gold) return TftMessage.Action(TftMsgType.Buy, i);
        // 5. Dư vàng → EXP, rồi đổi cửa hàng một lần.
        if (p.Gold >= 30 + TftRules.XpBuyCost && p.Level < TftRules.MaxLevel) return TftMessage.Of(TftMsgType.BuyXp);
        if (p.Gold >= 20 && !_rerolledThisRound)
        {
            _rerolledThisRound = true;
            return TftMessage.Of(TftMsgType.Reroll);
        }
        return null;
    }

    /// <summary>Giải mã nhật ký như client Unity sẽ làm và kiểm tra tính nhất quán.</summary>
    private void CheckCombat(TftCombatDto dto, long bytes)
    {
        Interlocked.Increment(ref _stats.Combats);
        if (dto.spectating) Interlocked.Increment(ref _stats.Spectated);
        Interlocked.Add(ref _stats.CombatBytes, bytes);
        long max;
        while (bytes > (max = Interlocked.Read(ref _stats.MaxCombatBytes)) &&
               Interlocked.CompareExchange(ref _stats.MaxCombatBytes, bytes, max) != max) { }

        var result = TftNet.ToResult(dto);
        var uids = new HashSet<int>(TftNet.ToSetup(dto.setupA).Entries.Select(e => e.Uid).Concat(TftNet.ToSetup(dto.setupB).Entries.Select(e => e.Uid)));
        string problem = null;
        if (dto.setupA.Length != TftNet.ToSetup(dto.setupA).Entries.Count || dto.setupB.Length != TftNet.ToSetup(dto.setupB).Entries.Count)
            problem = "setup decode lost units";
        else if (result.Events.Count == 0 || result.Events[^1].Type != CombatEventType.End || result.Events[^1].Amount != dto.winner)
            problem = "missing/mismatched End event";
        else if (dto.selfSide != 0 && dto.selfSide != 1)
            problem = "bad selfSide " + dto.selfSide;
        else
            foreach (var e in result.Events)
            {
                if (e.Type == CombatEventType.End) continue;
                if (e.Source != 0 && !uids.Contains(e.Source) || e.Target != 0 && !uids.Contains(e.Target))
                {
                    problem = $"unknown uid in {e}";
                    break;
                }
            }
        if (problem == null) return;
        Interlocked.Increment(ref _stats.BadCombats);
        Console.WriteLine($"[{_index}] round {dto.round}: bad combat – {problem}");
    }
}
