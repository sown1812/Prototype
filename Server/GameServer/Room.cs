using Game.Logic;
using Game.Net;

namespace Game.Server;

public sealed class ServerConfig
{
    public float LobbyWaitSeconds { get; set; } = 15f;
    public float PrepSeconds { get; set; } = 30f;
    /// <summary>Thời gian tối đa chờ client phát lại trận.</summary>
    public float MaxBattleSeconds { get; set; } = 30f;
    /// <summary>Phòng riêng đủ người thì tự bắt đầu sau ngần này giây.</summary>
    public float PrivateFullStartSeconds { get; set; } = 3f;
    /// <summary>Phòng riêng bị huỷ nếu chưa bắt đầu sau ngần này phút.</summary>
    public float PrivateLobbyMinutes { get; set; } = 20f;
}

/// <summary>
/// Một phòng 4 người. Mọi thay đổi trạng thái nằm trong lock(_sync); gửi tin qua hàng đợi của Connection.
/// Lobby: phòng nhanh – đủ 4 người hoặc hết LobbyWaitSeconds; phòng riêng – chủ phòng bấm bắt đầu hoặc đủ 4 người.
/// → thêm bot cho đủ → Prep → (hết giờ / mọi người sẵn sàng) → Battle → (xem xong / hết giờ) → Prep … → Finished.
/// Người rớt mạng giữ chỗ (coi như luôn sẵn sàng) và có thể vào lại bằng token.
/// Người bị loại được xem trận của người khác (mặc định: người nhiều máu nhất).
/// </summary>
public sealed class Room
{
    private static readonly string[] BotNames = { "Bot Tý", "Bot Sửu", "Bot Dần", "Bot Mão", "Bot Thìn", "Bot Tỵ" };
    private const string CodeChars = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789";

    private readonly object _sync = new();
    private readonly Dictionary<string, Connection> _conns = new();
    private readonly Dictionary<string, string> _spectateTarget = new();
    private readonly HashSet<string> _battleDone = new();
    /// <summary>playerId → id hồ sơ rank (rỗng nếu client không gửi khoá hồ sơ).</summary>
    private readonly Dictionary<string, string> _profileIds = new();
    private readonly ProfileStore _profiles;
    private readonly TelemetryWriter _telemetry;
    private readonly GameRecorder _recorder = new();
    private readonly int _seed;
    private readonly ServerConfig _config;
    private readonly ILogger _log;
    private DateTime _deadline;
    /// <summary>Phòng riêng: chủ phòng đã bấm bắt đầu hoặc phòng đã đủ người.</summary>
    private bool _startRequested;

    public string Id { get; }
    public bool IsPrivate { get; }
    public string HostId { get; private set; } = "";
    public Match Match { get; }
    /// <summary>Bản cân bằng của phòng (nhánh A/B) – gửi cho client khi vào phòng.</summary>
    public BalanceVariant Balance { get; }
    public bool IsClosed { get; private set; }

    public Room(BalanceVariant balance, ServerConfig config, ILogger log, bool isPrivate, Func<string, bool> codeTaken,
        ProfileStore profiles = null, TelemetryWriter telemetry = null)
    {
        _profiles = profiles;
        _telemetry = telemetry;
        Balance = balance;
        _config = config;
        _log = log;
        IsPrivate = isPrivate;
        var rng = new Random();
        string code;
        do code = new string(Enumerable.Range(0, 6).Select(_ => CodeChars[rng.Next(CodeChars.Length)]).ToArray());
        while (codeTaken(code));
        Id = code;
        _seed = rng.Next();
        Match = new Match(balance.Defs, new SeededRandom(_seed), balance.Abilities) { Economy = balance.CreateEconomy() };
        _deadline = isPrivate ? DateTime.UtcNow.AddMinutes(config.PrivateLobbyMinutes) : DateTime.UtcNow.AddSeconds(config.LobbyWaitSeconds);
    }

    public bool CanJoin
    {
        get { lock (_sync) return !IsClosed && Match.Phase == MatchPhase.Lobby && Match.Players.Count < Match.MaxPlayers; }
    }

    public bool CanQuickJoin => !IsPrivate && CanJoin;

    private void SendBalance(Connection conn) =>
        conn.Send(new NetMessage { type = MsgType.Balance, balance = Balance.Dto, defsHash = Balance.DefsHash });

    private float TimeLeft => Math.Max(0f, (float)(_deadline - DateTime.UtcNow).TotalSeconds);
    private bool IsConnected(string id) => _conns.TryGetValue(id, out var c) && c.IsOpen;

    public bool Join(Connection conn)
    {
        lock (_sync)
        {
            if (Match.AddPlayer(conn.PlayerId, conn.Name, false) == null) return false;
            _conns[conn.PlayerId] = conn;
            _profileIds[conn.PlayerId] = conn.ProfileId ?? "";
            conn.Room = this;
            SendBalance(conn);
            if (string.IsNullOrEmpty(HostId)) HostId = conn.PlayerId;
            _log.LogInformation("Room {Room}{Private}: {Name} joined ({Count}/4)", Id, IsPrivate ? " (private)" : "", conn.Name, Match.Players.Count);
            if (Match.Players.Count >= Match.MaxPlayers)
            {
                _startRequested = true;
                _deadline = IsPrivate ? DateTime.UtcNow.AddSeconds(_config.PrivateFullStartSeconds) : DateTime.UtcNow;
            }
            BroadcastLobby();
            return true;
        }
    }

    /// <summary>Gắn kết nối mới vào chỗ cũ của playerId (đã rớt mạng). Gửi lại toàn bộ trạng thái.</summary>
    public bool Rejoin(Connection conn, string playerId)
    {
        lock (_sync)
        {
            if (IsClosed) return false;
            var p = Match.Find(playerId);
            if (p == null || p.IsBot) return false;
            if (_conns.TryGetValue(playerId, out var old) && old != conn && old.IsOpen) old.Complete();
            conn.PlayerId = playerId;
            conn.Name = p.Name;
            conn.Room = this;
            _conns[playerId] = conn;
            if (Match.Phase == MatchPhase.Prep) p.Ready = false;
            conn.Send(new NetMessage { type = MsgType.Rejoined, playerId = playerId, roomCode = Id });
            SendBalance(conn);
            _log.LogInformation("Room {Room}: {Name} rejoined", Id, p.Name);

            if (Match.Phase == MatchPhase.Lobby) BroadcastLobby();
            else
            {
                SendState(p, "");
                if (Match.Phase == MatchPhase.Battle) SendBattleTo(p);
            }
            return true;
        }
    }

    public void Disconnect(Connection conn)
    {
        lock (_sync)
        {
            // Kết nối cũ bị thay bởi kết nối mới (Rejoin) – không làm gì.
            if (!_conns.TryGetValue(conn.PlayerId, out var current) || current != conn) return;
            if (Match.Phase == MatchPhase.Lobby)
            {
                Match.RemovePlayer(conn.PlayerId);
                _conns.Remove(conn.PlayerId);
                _profileIds.Remove(conn.PlayerId);
                if (HostId == conn.PlayerId) HostId = Match.Players.FirstOrDefault(p => !p.IsBot)?.Id ?? "";
                BroadcastLobby();
            }
            else
            {
                // Đang chơi: giữ chỗ, đội hình vẫn đánh; coi như luôn sẵn sàng tới khi vào lại.
                var p = Match.Find(conn.PlayerId);
                if (p != null) p.Ready = true;
            }
            _log.LogInformation("Room {Room}: {Name} disconnected", Id, conn.Name);
        }
    }

    public void Handle(Connection conn, NetMessage msg)
    {
        lock (_sync)
        {
            var p = Match.Find(conn.PlayerId);
            if (p == null) return;

            switch (msg.type)
            {
                case MsgType.StartRoom:
                    if (IsPrivate && Match.Phase == MatchPhase.Lobby && conn.PlayerId == HostId)
                    {
                        _startRequested = true;
                        _deadline = DateTime.UtcNow;
                    }
                    else conn.Send(new NetMessage { type = MsgType.Error, message = "Chỉ chủ phòng riêng mới bắt đầu được" });
                    return;
                case MsgType.Spectate:
                    if (Match.Find(msg.targetId) is { } target && !target.Eliminated) _spectateTarget[p.Id] = target.Id;
                    return;
                case MsgType.BattleDone:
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
                    if (IsPrivate && !_startRequested)
                    {
                        CloseWithError("Phòng hết hạn chờ");
                        return;
                    }
                    for (int i = 0; Match.Players.Count < Match.MaxPlayers; i++)
                        Match.AddPlayer("bot_" + Id + "_" + i, BotNames[i % BotNames.Length], true);
                    Match.Start();
                    _deadline = now.AddSeconds(_config.PrepSeconds);
                    _log.LogInformation("Room {Room}: started", Id);
                    BroadcastState();
                    break;

                case MatchPhase.Prep:
                    if (now < _deadline && !Match.AllHumansReady()) return;
                    Match.ResolveRound();
                    _recorder.AddRound(Match);
                    _battleDone.Clear();
                    foreach (var p in Match.Players) if (!p.IsBot) SendBattleTo(p);
                    _deadline = now.AddSeconds(_config.MaxBattleSeconds);
                    BroadcastState();
                    break;

                case MatchPhase.Battle:
                    bool allDone = Match.Players.All(p => p.IsBot || !IsConnected(p.Id) || !HasBattleToWatch(p) || _battleDone.Contains(p.Id));
                    if (now < _deadline && !allDone) return;
                    if (Match.NextRound())
                    {
                        _deadline = now.AddSeconds(_config.PrepSeconds);
                        BroadcastState();
                    }
                    else Finish();
                    break;
            }
        }
    }

    private MatchBattle OwnBattle(MatchPlayer p) =>
        Match.LastBattles.FirstOrDefault(b => b.PlayerAId == p.Id || (b.PlayerBId == p.Id && !b.BIsGhost));

    private bool HasBattleToWatch(MatchPlayer p) => OwnBattle(p) != null || SpectateSubject(p) != null;

    /// <summary>Người bị loại (không có trận riêng) xem trận của người đã chọn, mặc định người nhiều máu nhất.</summary>
    private MatchPlayer SpectateSubject(MatchPlayer viewer)
    {
        if (OwnBattle(viewer) != null) return null;
        MatchPlayer subject = null;
        if (_spectateTarget.TryGetValue(viewer.Id, out var id)) subject = Match.Find(id);
        if (subject == null || subject.Eliminated || OwnBattle(subject) == null)
            subject = Match.Alive().Where(a => OwnBattle(a) != null).OrderByDescending(a => a.State.Hp).FirstOrDefault();
        return subject;
    }

    private void SendBattleTo(MatchPlayer p)
    {
        if (!_conns.TryGetValue(p.Id, out var c)) return;
        var own = OwnBattle(p);
        if (own != null)
        {
            c.Send(new NetMessage { type = MsgType.Battle, battle = NetUtil.Battle(Match, own, p.Id) });
            return;
        }
        var subject = SpectateSubject(p);
        if (subject == null) return;
        var dto = NetUtil.Battle(Match, OwnBattle(subject), subject.Id);
        dto.spectating = true;
        dto.subjectId = subject.Id;
        dto.subjectName = subject.Name;
        dto.hpLoss = 0;
        c.Send(new NetMessage { type = MsgType.Battle, battle = dto });
    }

    private void Finish()
    {
        // Chỉ phòng nhanh tính rank (phòng riêng dễ dàn xếp); cả hai đều ghi lịch sử.
        var changes = _profiles?.RecordMatch(Match, Id, !IsPrivate, ProfileOf) ?? new Dictionary<string, RatingChange>();
        _telemetry?.Write(_recorder.Build(Match, _seed, Id, IsPrivate, Balance));
        var standings = Match.Players.OrderBy(p => p.Placement).Select(p =>
        {
            var dto = NetUtil.Summary(p, IsConnected(p.Id), true);
            dto.rating = changes.TryGetValue(p.Id, out var ch) ? ch.After : 0;
            return dto;
        }).ToArray();
        foreach (var (id, c) in _conns)
        {
            var p = Match.Find(id);
            var result = new ResultDto { placement = p?.Placement ?? 0, standings = standings };
            if (changes.TryGetValue(id, out var change))
            {
                result.ratingBefore = change.Before;
                result.ratingAfter = change.After;
                result.tier = Rating.TierFor(change.After).Id;
            }
            c.Send(new NetMessage { type = MsgType.GameOver, result = result });
            if (c.Room == this) c.Room = null;
        }
        _log.LogInformation("Room {Room}: finished, winner {Winner}", Id, standings.FirstOrDefault()?.name);
        IsClosed = true;
    }

    private string ProfileOf(string playerId) => _profileIds.TryGetValue(playerId, out var pid) ? pid : "";

    private void CloseWithError(string message)
    {
        foreach (var c in _conns.Values)
        {
            c.Send(new NetMessage { type = MsgType.Error, message = message });
            if (c.Room == this) c.Room = null;
        }
        IsClosed = true;
    }

    /// <summary>Danh sách (playerId, token) người thật trong phòng – RoomManager dùng để cho vào lại.</summary>
    public bool HasHuman(string playerId)
    {
        lock (_sync) return Match.Find(playerId) is { IsBot: false };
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
        bool waitingForHost = IsPrivate && !_startRequested;
        var lobby = new LobbyDto
        {
            roomId = Id,
            startsIn = waitingForHost ? -1f : TimeLeft,
            isPrivate = IsPrivate,
            hostId = HostId,
            players = Match.Players.Select(p =>
            {
                var dto = NetUtil.Summary(p, IsConnected(p.Id), false);
                string pid = ProfileOf(p.Id);
                dto.rating = p.IsBot || _profiles == null || pid.Length == 0 ? 0 : _profiles.RatingOf(pid);
                return dto;
            }).ToArray(),
        };
        foreach (var c in _conns.Values) c.Send(new NetMessage { type = MsgType.Lobby, lobby = lobby });
    }
}

public sealed class RoomManager
{
    private readonly object _sync = new();
    private readonly List<Room> _rooms = new();
    /// <summary>token → (phòng, playerId) để kết nối lại.</summary>
    private readonly Dictionary<string, (Room room, string playerId)> _seats = new();
    private readonly BalanceStore _balance;
    private readonly ServerConfig _config;
    private readonly ILogger<RoomManager> _log;
    private readonly ProfileStore _profiles;
    private readonly TelemetryWriter _telemetry;

    /// <summary>Băm dữ liệu quân GỐC (UnitData) – gửi trong welcome để client kiểm tra bản build; bản cân bằng gửi riêng khi vào phòng.</summary>
    public string DefsHash { get; }

    public RoomManager(IReadOnlyList<UnitDef> defs, BalanceStore balance, ServerConfig config, ILogger<RoomManager> log,
        ProfileStore profiles = null, TelemetryWriter telemetry = null)
    {
        _profiles = profiles;
        _telemetry = telemetry;
        _balance = balance;
        _config = config;
        _log = log;
        DefsHash = NetUtil.DefsHash(defs);
    }

    private Room NewRoom(bool isPrivate)
    {
        var room = new Room(_balance.Pick(isPrivate), _config, _log, isPrivate, code => _rooms.Any(r => r.Id == code), _profiles, _telemetry);
        _rooms.Add(room);
        return room;
    }

    private Room Seat(Connection conn, Room room)
    {
        if (room == null || !room.Join(conn)) return null;
        _seats[conn.Token] = (room, conn.PlayerId);
        return room;
    }

    public Room QuickMatch(Connection conn)
    {
        lock (_sync) return Seat(conn, _rooms.FirstOrDefault(r => r.CanQuickJoin) ?? NewRoom(false));
    }

    public Room CreatePrivate(Connection conn)
    {
        lock (_sync) return Seat(conn, NewRoom(true));
    }

    /// <summary>Vào phòng theo mã (không phân biệt hoa thường). Null nếu không có / đã đầy / đã bắt đầu.</summary>
    public Room JoinByCode(Connection conn, string code)
    {
        if (string.IsNullOrWhiteSpace(code)) return null;
        code = code.Trim().ToUpperInvariant();
        lock (_sync) return Seat(conn, _rooms.FirstOrDefault(r => r.Id == code && r.CanJoin));
    }

    /// <summary>Kết nối lại bằng token cũ. Kết nối nhận lại token cũ và playerId cũ.</summary>
    public Room TryRejoin(Connection conn, string token)
    {
        if (string.IsNullOrEmpty(token)) return null;
        lock (_sync)
        {
            if (!_seats.TryGetValue(token, out var seat) || seat.room.IsClosed || !seat.room.HasHuman(seat.playerId)) return null;
            conn.Token = token;
            return seat.room.Rejoin(conn, seat.playerId) ? seat.room : null;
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
                foreach (var key in _seats.Where(kv => kv.Value.room.IsClosed).Select(kv => kv.Key).ToList()) _seats.Remove(key);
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
