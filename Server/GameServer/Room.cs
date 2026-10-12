using Game.Logic;
using Game.Net;

namespace Game.Server;

public sealed class ServerConfig
{
    public float LobbyWaitSeconds { get; set; } = 15f;
    public float PrepSeconds { get; set; } = 30f;
    /// <summary>Thời gian tối đa chờ client phát lại trận.</summary>
    public float MaxBattleSeconds { get; set; } = 30f;
}

/// <summary>
/// Một phòng 4 người. Mọi thay đổi trạng thái đều nằm trong lock(_sync); gửi tin qua hàng đợi của Connection.
/// Lobby: đủ 4 người hoặc hết LobbyWaitSeconds → thêm bot cho đủ → Prep.
/// Prep: hết giờ hoặc mọi người bấm Sẵn sàng → ResolveRound → gửi trận → Battle.
/// Battle: mọi người báo battle_done hoặc hết MaxBattleSeconds → NextRound → Prep / Finished.
/// </summary>
public sealed class Room
{
    private static readonly string[] BotNames = { "Bot Tý", "Bot Sửu", "Bot Dần", "Bot Mão", "Bot Thìn", "Bot Tỵ" };

    private readonly object _sync = new();
    private readonly Dictionary<string, Connection> _conns = new();
    private readonly HashSet<string> _battleDone = new();
    private readonly ServerConfig _config;
    private readonly ILogger _log;
    private DateTime _deadline;

    public string Id { get; } = Guid.NewGuid().ToString("N")[..6].ToUpperInvariant();
    public Match Match { get; }
    public bool IsClosed { get; private set; }

    public Room(IReadOnlyList<UnitDef> defs, AbilityRegistry abilities, ServerConfig config, ILogger log)
    {
        _config = config;
        _log = log;
        Match = new Match(defs, new SeededRandom(Environment.TickCount ^ Id.GetHashCode()), abilities);
        _deadline = DateTime.UtcNow.AddSeconds(config.LobbyWaitSeconds);
    }

    public bool CanJoin
    {
        get { lock (_sync) return !IsClosed && Match.Phase == MatchPhase.Lobby && Match.Players.Count < Match.MaxPlayers; }
    }

    private float TimeLeft => Math.Max(0f, (float)(_deadline - DateTime.UtcNow).TotalSeconds);
    private bool IsConnected(string id) => _conns.TryGetValue(id, out var c) && c.IsOpen;

    public bool Join(Connection conn)
    {
        lock (_sync)
        {
            if (Match.AddPlayer(conn.PlayerId, conn.Name, false) == null) return false;
            _conns[conn.PlayerId] = conn;
            conn.Room = this;
            _log.LogInformation("Room {Room}: {Name} joined ({Count}/4)", Id, conn.Name, Match.Players.Count);
            if (Match.Players.Count >= Match.MaxPlayers) _deadline = DateTime.UtcNow;
            BroadcastLobby();
            return true;
        }
    }

    public void Disconnect(Connection conn)
    {
        lock (_sync)
        {
            if (Match.Phase == MatchPhase.Lobby)
            {
                Match.RemovePlayer(conn.PlayerId);
                _conns.Remove(conn.PlayerId);
                BroadcastLobby();
            }
            // Đang chơi: giữ chỗ, đội hình vẫn đánh; người chơi coi như luôn sẵn sàng.
            var p = Match.Find(conn.PlayerId);
            if (p != null) p.Ready = true;
            _log.LogInformation("Room {Room}: {Name} disconnected", Id, conn.Name);
        }
    }

    public void Handle(Connection conn, NetMessage msg)
    {
        lock (_sync)
        {
            var p = Match.Find(conn.PlayerId);
            if (p == null) return;

            if (msg.type == MsgType.BattleDone)
            {
                if (Match.Phase == MatchPhase.Battle) _battleDone.Add(p.Id);
                return;
            }
            if (Match.Phase != MatchPhase.Prep || p.Eliminated) return;

            var shop = p.Shop;
            ShopResult result;
            switch (msg.type)
            {
                case MsgType.Buy: result = shop.Buy(msg.a, msg.b); break;
                case MsgType.BuyFood: result = shop.BuyFood(msg.a, msg.b); break;
                case MsgType.Sell: result = shop.Sell(msg.a); break;
                case MsgType.Move: result = shop.MoveOrMerge(msg.a, msg.b); break;
                case MsgType.Reroll: result = shop.Reroll(); break;
                case MsgType.Freeze: result = shop.ToggleFreeze(msg.a); break;
                case MsgType.FreezeFood: result = shop.ToggleFoodFreeze(msg.a); break;
                case MsgType.Ready:
                    p.Ready = !p.Ready;
                    result = ShopResult.Ok;
                    break;
                default:
                    conn.Send(new NetMessage { type = MsgType.Error, message = "Lệnh không hợp lệ: " + msg.type });
                    return;
            }
            SendState(p, result.ToString());
        }
    }

    /// <summary>Gọi định kỳ (~5 lần/giây).</summary>
    public void Tick()
    {
        lock (_sync)
        {
            if (IsClosed) return;
            var now = DateTime.UtcNow;
            switch (Match.Phase)
            {
                case MatchPhase.Lobby:
                    if (Match.Players.Count == 0) { IsClosed = true; return; }
                    if (now < _deadline) return;
                    for (int i = 0; Match.Players.Count < Match.MaxPlayers; i++)
                        Match.AddPlayer("bot_" + Id + "_" + i, BotNames[i % BotNames.Length], true);
                    Match.Start();
                    _deadline = now.AddSeconds(_config.PrepSeconds);
                    _log.LogInformation("Room {Room}: started", Id);
                    BroadcastState();
                    break;

                case MatchPhase.Prep:
                    if (now < _deadline && !Match.AllHumansReady()) return;
                    var battles = Match.ResolveRound();
                    _battleDone.Clear();
                    foreach (var p in Match.Players)
                    {
                        if (p.IsBot || !_conns.TryGetValue(p.Id, out var c)) continue;
                        var mb = battles.FirstOrDefault(b => b.PlayerAId == p.Id || (b.PlayerBId == p.Id && !b.BIsGhost));
                        if (mb != null) c.Send(new NetMessage { type = MsgType.Battle, battle = NetUtil.Battle(Match, mb, p.Id) });
                    }
                    _deadline = now.AddSeconds(_config.MaxBattleSeconds);
                    BroadcastState();
                    break;

                case MatchPhase.Battle:
                    bool allDone = Match.Players.All(p => p.IsBot || !IsConnected(p.Id) || !HadBattle(p) || _battleDone.Contains(p.Id));
                    if (now < _deadline && !allDone) return;
                    if (Match.NextRound())
                    {
                        _deadline = now.AddSeconds(_config.PrepSeconds);
                        BroadcastState();
                    }
                    else
                    {
                        Finish();
                    }
                    break;
            }
        }
    }

    private bool HadBattle(MatchPlayer p) => Match.LastBattles.Any(b => b.PlayerAId == p.Id || (b.PlayerBId == p.Id && !b.BIsGhost));

    private void Finish()
    {
        var standings = Match.Players.OrderBy(p => p.Placement).Select(p => NetUtil.Summary(p, IsConnected(p.Id), true)).ToArray();
        foreach (var (id, c) in _conns)
        {
            var p = Match.Find(id);
            c.Send(new NetMessage { type = MsgType.GameOver, result = new ResultDto { placement = p?.Placement ?? 0, standings = standings } });
            c.Room = null;
        }
        _log.LogInformation("Room {Room}: finished, winner {Winner}", Id, standings.FirstOrDefault()?.name);
        IsClosed = true;
    }

    private void SendState(MatchPlayer p, string lastResult)
    {
        if (_conns.TryGetValue(p.Id, out var c))
            c.Send(new NetMessage { type = MsgType.State, state = NetUtil.State(Match, p, Id, TimeLeft, lastResult, IsConnected) });
    }

    private void BroadcastState()
    {
        foreach (var p in Match.Players) if (!p.IsBot) SendState(p, "");
    }

    private void BroadcastLobby()
    {
        var lobby = new LobbyDto
        {
            roomId = Id,
            startsIn = TimeLeft,
            players = Match.Players.Select(p => NetUtil.Summary(p, IsConnected(p.Id), false)).ToArray(),
        };
        foreach (var c in _conns.Values) c.Send(new NetMessage { type = MsgType.Lobby, lobby = lobby });
    }
}

public sealed class RoomManager
{
    private readonly object _sync = new();
    private readonly List<Room> _rooms = new();
    private readonly IReadOnlyList<UnitDef> _defs;
    private readonly AbilityRegistry _abilities = AbilityRegistry.CreateDefault();
    private readonly ServerConfig _config;
    private readonly ILogger<RoomManager> _log;

    public string DefsHash { get; }

    public RoomManager(IReadOnlyList<UnitDef> defs, ServerConfig config, ILogger<RoomManager> log)
    {
        _defs = defs;
        _config = config;
        _log = log;
        DefsHash = NetUtil.DefsHash(defs);
    }

    public Room QuickMatch(Connection conn)
    {
        lock (_sync)
        {
            var room = _rooms.FirstOrDefault(r => r.CanJoin);
            if (room == null)
            {
                room = new Room(_defs, _abilities, _config, _log);
                _rooms.Add(room);
            }
            return room.Join(conn) ? room : null;
        }
    }

    public async Task RunAsync(CancellationToken ct)
    {
        while (!ct.IsCancellationRequested)
        {
            Room[] snapshot;
            lock (_sync)
            {
                _rooms.RemoveAll(r => r.IsClosed);
                snapshot = _rooms.ToArray();
            }
            foreach (var r in snapshot)
            {
                try { r.Tick(); }
                catch (Exception e) { _log.LogError(e, "Room {Room} tick failed", r.Id); }
            }
            await Task.Delay(200, ct);
        }
    }
}
