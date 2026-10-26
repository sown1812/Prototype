using Game.Logic;
using Game.Logic.Tft;
using Game.Net;
using ShopError = Game.Logic.Tft.ShopError;
using ShopResult = Game.Logic.Tft.ShopResult;

namespace Game.Server;

public sealed class TftServerConfig
{
    public float LobbyWaitSeconds { get; set; } = 15f;
    public float PrepSeconds { get; set; } = TftRules.PrepMs / 1000f;
    /// <summary>Thêm sau thời lượng trận dài nhất cho băng-rôn kết quả trước khi tự sang vòng.</summary>
    public float CombatGraceSeconds { get; set; } = 5f;
    public float MaxCombatSeconds { get; set; } = 60f;
    public float PrivateFullStartSeconds { get; set; } = 3f;
    public float PrivateLobbyMinutes { get; set; } = 20f;
    public BotDifficulty BotDifficulty { get; set; } = BotDifficulty.Normal;
    /// <summary>Brain điều khiển tướng của mọi người trong phòng (công bằng: ai cũng như nhau).</summary>
    public BrainKind Brain { get; set; } = BrainKind.Utility;
    /// <summary>Model L2, cần khi Brain = Rl (null thì Rl lùi về UtilityBrain).</summary>
    public RlPolicy RlPolicy { get; set; }
}

/// <summary>
/// Phòng TFT 8 người (giao thức v2). Mọi thay đổi trạng thái nằm trong lock(_sync).
/// Lobby (đủ 8 người thật / hết giờ chờ / chủ phòng riêng bấm bắt đầu) → thêm bot → Prep (hết giờ hoặc mọi người thật sẵn sàng)
/// → <see cref="TftMatch.EndPrep"/>: server mô phỏng, gửi nhật ký trận cho từng người → Combat (mọi người phát xong hoặc hết giờ)
/// → <see cref="TftMatch.FinishRound"/> → Prep … → Ended. Người rớt mạng giữ chỗ (coi như sẵn sàng, sân tự điền) và vào lại bằng token;
/// người bị loại ở lại xem trận của người khác tới hết ván.
/// </summary>
public sealed class TftRoom
{
    private static readonly string[] BotNames = { "Bot Hiệp Sĩ", "Bot Tiên", "Bot Phù Thuỷ", "Bot Rồng", "Bot Thú", "Bot Lùn", "Bot Thuyền Trưởng", "Bot Tử Linh" };
    private const string CodeChars = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789";

    private sealed class Seat
    {
        public string Id = "";
        public string Name = "";
        public string ProfileId = "";
        public int Rating;
        public bool IsBot;
        public bool Ready;
        public Connection Conn;
        /// <summary>Id người chơi trong TftMatch (−1 khi còn ở sảnh).</summary>
        public int Index = -1;
        public bool Connected => Conn is { IsOpen: true };
    }

    private readonly object _sync = new();
    private readonly List<Seat> _seats = new();
    private readonly HashSet<string> _combatDone = new();
    private readonly Dictionary<string, int> _spectate = new();
    /// <summary>Đội hình cuối của từng ghế, chụp trước mỗi FinishRound (người bị loại bị trả tướng về kho ngay khi loại).</summary>
    private readonly Dictionary<int, TftSeatRecord> _finalBoards = new();
    private readonly TftServerConfig _config;
    private readonly ILogger _log;
    private readonly ProfileStore _profiles;
    private readonly TelemetryWriter _telemetry;
    private readonly int _seed;
    private DateTime _deadline;
    private bool _startRequested;
    private TftMatch _match;

    public string Id { get; }
    public bool IsPrivate { get; }
    public string HostId { get; private set; } = "";
    public bool IsClosed { get; private set; }
    public bool Started => _match != null;

    public TftRoom(TftServerConfig config, ILogger log, bool isPrivate, Func<string, bool> codeTaken,
        ProfileStore profiles = null, TelemetryWriter telemetry = null)
    {
        _config = config;
        _log = log;
        _profiles = profiles;
        _telemetry = telemetry;
        IsPrivate = isPrivate;
        var rng = new Random();
        string code;
        do code = new string(Enumerable.Range(0, 6).Select(_ => CodeChars[rng.Next(CodeChars.Length)]).ToArray());
        while (codeTaken(code));
        Id = code;
        _seed = rng.Next();
        _deadline = isPrivate ? DateTime.UtcNow.AddMinutes(config.PrivateLobbyMinutes) : DateTime.UtcNow.AddSeconds(config.LobbyWaitSeconds);
    }

    public bool CanJoin
    {
        get { lock (_sync) return !IsClosed && !Started && _seats.Count < TftRules.MaxPlayers; }
    }

    public bool CanQuickJoin => !IsPrivate && CanJoin;

    public bool HasHuman(string playerId)
    {
        lock (_sync) return _seats.Any(s => s.Id == playerId && !s.IsBot);
    }

    private int TimeLeftMs => Math.Max(0, (int)(_deadline - DateTime.UtcNow).TotalMilliseconds);

    // ---------------- Vào / ra ----------------

    public bool Join(Connection conn)
    {
        lock (_sync)
        {
            if (IsClosed || Started || _seats.Count >= TftRules.MaxPlayers) return false;
            _seats.Add(new Seat
            {
                Id = conn.PlayerId, Name = conn.Name, ProfileId = conn.ProfileId ?? "", Conn = conn,
                Rating = _profiles != null && !string.IsNullOrEmpty(conn.ProfileId) ? _profiles.RatingOf(conn.ProfileId) : 0,
            });
            conn.TftRoom = this;
            if (HostId.Length == 0) HostId = conn.PlayerId;
            _log.LogInformation("TFT room {Room}{Private}: {Name} joined ({Count}/8)", Id, IsPrivate ? " (private)" : "", conn.Name, _seats.Count);
            if (_seats.Count >= TftRules.MaxPlayers)
            {
                _startRequested = true;
                _deadline = IsPrivate ? DateTime.UtcNow.AddSeconds(_config.PrivateFullStartSeconds) : DateTime.UtcNow;
            }
            BroadcastLobby();
            return true;
        }
    }

    /// <summary>Gắn kết nối mới vào ghế cũ, gửi lại toàn bộ trạng thái (và trận đang phát nếu đang Combat).</summary>
    public bool Rejoin(Connection conn, string playerId)
    {
        lock (_sync)
        {
            var seat = _seats.FirstOrDefault(s => s.Id == playerId && !s.IsBot);
            if (IsClosed || seat == null) return false;
            if (seat.Conn != null && seat.Conn != conn && seat.Conn.IsOpen) seat.Conn.Complete();
            conn.PlayerId = playerId;
            conn.Name = seat.Name;
            conn.TftRoom = this;
            seat.Conn = conn;
            conn.Send(new TftMessage { type = TftMsgType.Rejoined, playerId = playerId, roomCode = Id });
            _log.LogInformation("TFT room {Room}: {Name} rejoined", Id, seat.Name);
            if (!Started) BroadcastLobby();
            else
            {
                if (_match.Phase == TftPhase.Prep) seat.Ready = false;
                SendState(seat, null, "");
                if (_match.Phase == TftPhase.Combat) SendCombat(seat);
            }
            return true;
        }
    }

    public void Disconnect(Connection conn)
    {
        lock (_sync)
        {
            var seat = _seats.FirstOrDefault(s => s.Conn == conn);
            if (seat == null) return; // đã có kết nối mới thay chỗ
            if (!Started)
            {
                _seats.Remove(seat);
                if (HostId == seat.Id) HostId = _seats.FirstOrDefault()?.Id ?? "";
                BroadcastLobby();
            }
            _log.LogInformation("TFT room {Room}: {Name} disconnected", Id, seat.Name);
        }
    }

    // ---------------- Thao tác ----------------

    public void Handle(Connection conn, TftMessage msg)
    {
        lock (_sync)
        {
            var seat = _seats.FirstOrDefault(s => s.Conn == conn);
            if (seat == null) return;
            switch (msg.type)
            {
                case TftMsgType.StartRoom:
                    if (IsPrivate && !Started && seat.Id == HostId)
                    {
                        _startRequested = true;
                        _deadline = DateTime.UtcNow;
                    }
                    else Error(conn, "Chỉ chủ phòng riêng mới bắt đầu được");
                    return;
                case TftMsgType.CombatDone:
                    if (Started && _match.Phase == TftPhase.Combat) _combatDone.Add(seat.Id);
                    return;
                case TftMsgType.Spectate:
                    var target = _seats.FirstOrDefault(s => s.Id == msg.targetId);
                    if (target != null) _spectate[seat.Id] = target.Index;
                    return;
            }
            if (!Started)
            {
                Error(conn, "Ván chưa bắt đầu");
                return;
            }

            var shop = _match.ShopFor(seat.Index);
            ShopResult result;
            switch (msg.type)
            {
                case TftMsgType.Buy: result = shop.Buy(msg.a); break;
                case TftMsgType.Sell:
                    result = TftNet.TryDecodeLoc(msg.from, out var sellFrom) ? shop.Sell(sellFrom) : ShopResult.Fail(ShopError.InvalidSlot);
                    break;
                case TftMsgType.Move:
                    result = TftNet.TryDecodeLoc(msg.from, out var from) && TftNet.TryDecodeLoc(msg.to, out var to)
                        ? shop.Move(from, to) : ShopResult.Fail(ShopError.InvalidSlot);
                    break;
                case TftMsgType.Reroll: result = shop.Reroll(); break;
                case TftMsgType.BuyXp: result = shop.BuyXp(); break;
                case TftMsgType.Lock: result = shop.ToggleLock(); break;
                case TftMsgType.Equip:
                    result = TftNet.TryDecodeLoc(msg.to, out var equipTo) ? shop.Equip(msg.a, equipTo) : ShopResult.Fail(ShopError.InvalidSlot);
                    break;
                case TftMsgType.Ready:
                    if (_match.Phase != TftPhase.Prep || !shop.Player.IsAlive) result = ShopResult.Fail(ShopError.NotPrepPhase);
                    else
                    {
                        seat.Ready = !seat.Ready;
                        result = ShopResult.Success();
                    }
                    break;
                default:
                    Error(conn, "Lệnh không hợp lệ: " + msg.type);
                    return;
            }
            SendState(seat, result, msg.type);
        }
    }

    private static void Error(Connection conn, string message) => conn.Send(new TftMessage { type = TftMsgType.Error, message = message });

    // ---------------- Vòng đời phòng ----------------

    /// <summary>Gọi định kỳ (~5 lần/giây).</summary>
    public void Tick()
    {
        lock (_sync)
        {
            if (IsClosed) return;
            var now = DateTime.UtcNow;
            if (!Started)
            {
                if (_seats.Count == 0) { IsClosed = true; return; }
                if (now < _deadline) return;
                if (IsPrivate && !_startRequested)
                {
                    CloseWithError("Phòng hết hạn chờ");
                    return;
                }
                Start();
                return;
            }

            // Không còn ai kết nối: chạy nhanh tới hết ván để vẫn ghi hạng/rank.
            bool anyone = _seats.Any(s => !s.IsBot && s.Connected);
            switch (_match.Phase)
            {
                case TftPhase.Prep:
                    bool allReady = _seats.All(s => s.IsBot || s.Ready || !s.Connected || !_match.PlayerById(s.Index).IsAlive);
                    if (anyone && now < _deadline && !allReady) return;
                    EndPrep(now);
                    break;
                case TftPhase.Combat:
                    bool allDone = _seats.All(s => s.IsBot || !s.Connected || _combatDone.Contains(s.Id) || CombatFor(s) == null);
                    if (anyone && now < _deadline && !allDone) return;
                    FinishRound(now);
                    break;
            }
        }
    }

    private void Start()
    {
        var players = new List<TftPlayer>();
        for (int i = 0; i < TftRules.MaxPlayers; i++)
        {
            if (i < _seats.Count)
            {
                players.Add(new TftPlayer(i, _seats[i].Name));
                _seats[i].Index = i;
            }
            else
            {
                var bot = new Seat { Id = "bot_" + Id + "_" + i, Name = BotNames[i % BotNames.Length], IsBot = true, Index = i };
                _seats.Add(bot);
                players.Add(new TftPlayer(i, bot.Name, isBot: true));
            }
        }
        // Người xem (đã bị loại) cần nhật ký của mọi trận, kể cả bot với bot.
        _match = new TftMatch(players, _seed) { RecordAllEvents = true };
        var brains = new TftMatchSettings { RlPolicy = _config.RlPolicy };
        foreach (var p in players)
        {
            _match.SetBrain(p.Id, brains.CreateBrain(_config.Brain));
            if (p.IsBot) _match.SetAgent(p.Id, new TftBot(_config.BotDifficulty, new SeededRandom(_seed * 31 + p.Id)));
        }
        StartPrep(DateTime.UtcNow);
        _log.LogInformation("TFT room {Room}: started with {Humans} players, brain {Brain}", Id, _seats.Count(s => !s.IsBot), _config.Brain);
    }

    private void StartPrep(DateTime now)
    {
        _deadline = now.AddSeconds(_config.PrepSeconds);
        _match.PrepEndsAtMs = new DateTimeOffset(_deadline).ToUnixTimeMilliseconds();
        foreach (var s in _seats) s.Ready = false;
        BroadcastState();
    }

    private void EndPrep(DateTime now)
    {
        _match.EndPrep();
        _combatDone.Clear();
        int longest = 0;
        foreach (var s in _seats)
        {
            if (s.IsBot) continue;
            var c = CombatFor(s);
            if (c != null) longest = Math.Max(longest, c.Value.Record.Result.DurationMs);
        }
        _deadline = now.AddSeconds(Math.Min(_config.MaxCombatSeconds, longest / 1000f + _config.CombatGraceSeconds));
        BroadcastState();
        foreach (var s in _seats) if (!s.IsBot) SendCombat(s);
    }

    private void FinishRound(DateTime now)
    {
        foreach (var p in _match.Players)
            if (p.IsAlive) _finalBoards[p.Id] = TftSeatRecord.Snapshot(p);
        var report = _match.FinishRound();
        foreach (int id in report.Eliminated)
            _log.LogInformation("TFT room {Room}: {Name} eliminated, place {Place}", Id, _seats[id].Name, _match.PlayerById(id).Placement);
        if (_match.Phase == TftPhase.Ended) Finish();
        else StartPrep(now);
    }

    /// <summary>Trận người chơi xem vòng này: trận của mình, hoặc (đã bị loại) trận của người đã chọn / người nhiều máu nhất.</summary>
    private (CombatRecord Record, int Subject)? CombatFor(Seat seat)
    {
        var report = _match.LastReport;
        if (report == null || _match.Phase != TftPhase.Combat) return null;
        var own = report.CombatOf(seat.Index);
        if (own != null) return (own, seat.Index);
        int subject = _spectate.TryGetValue(seat.Id, out var t) ? t : -1;
        if (subject < 0 || report.CombatOf(subject) == null)
            subject = _match.Players.Where(p => p.IsAlive && report.CombatOf(p.Id) != null)
                .OrderByDescending(p => p.Hp).Select(p => p.Id).DefaultIfEmpty(-1).First();
        return subject < 0 ? null : (report.CombatOf(subject), subject);
    }

    private void SendCombat(Seat seat)
    {
        if (seat.Conn == null || CombatFor(seat) is not { } watch) return;
        var (c, subject) = watch;
        var dto = TftNet.Combat(c, c.SideOf(subject));
        dto.round = _match.Round;
        int opponent = c.SideOf(subject) == 1 ? c.PlayerA : c.IsGhost ? c.GhostOf : c.PlayerB;
        dto.opponentId = opponent >= 0 ? _seats[opponent].Id : "";
        dto.opponentName = opponent >= 0 ? _seats[opponent].Name : "";
        dto.loot = _match.LastReport.Loot.Where(l => l.PlayerId == subject)
            .Select(l => new TftLootDto { item = l.Item?.Id ?? "", gold = l.Gold }).ToArray();
        if (subject != seat.Index)
        {
            dto.spectating = true;
            dto.subjectId = _seats[subject].Id;
            dto.subjectName = _seats[subject].Name;
        }
        seat.Conn.Send(new TftMessage { type = TftMsgType.Combat, combat = dto });
    }

    private void Finish()
    {
        var results = _seats.Select(s => new SeatResult(s.Id, s.IsBot ? "" : s.ProfileId, s.Name, s.IsBot,
            _match.PlayerById(s.Index).Placement, Array.Empty<UnitDto>(), FinalBoard(s.Index).Champions)).ToList();
        var changes = _profiles?.RecordMatch(results, Id, !IsPrivate, _match.Round) ?? new Dictionary<string, RatingChange>();
        _telemetry?.WriteTft(TftGameRecord.From(_match, _seed, Id, IsPrivate, _config.Brain, _seats.Count(s => !s.IsBot), FinalBoard));

        var standings = _seats.Select(s =>
        {
            var dto = PlayerDto(s);
            if (changes.TryGetValue(s.Id, out var ch)) dto.rating = ch.After;
            return dto;
        }).OrderBy(d => d.placement).ToArray();
        foreach (var s in _seats)
        {
            if (s.IsBot || s.Conn == null) continue;
            var result = new TftResultDto { placement = _match.PlayerById(s.Index).Placement, rounds = _match.Round, standings = standings };
            if (changes.TryGetValue(s.Id, out var change))
            {
                result.ratingBefore = change.Before;
                result.ratingAfter = change.After;
                result.tier = Rating.TierFor(change.After).Id;
            }
            s.Conn.Send(new TftMessage { type = TftMsgType.GameOver, result = result });
            if (s.Conn.TftRoom == this) s.Conn.TftRoom = null;
        }
        _log.LogInformation("TFT room {Room}: finished after {Rounds} rounds, winner {Winner}", Id, _match.Round, _match.Winner?.Name);
        IsClosed = true;
    }

    private TftSeatRecord FinalBoard(int seat)
    {
        var rec = _finalBoards.TryGetValue(seat, out var r) ? r : TftSeatRecord.Snapshot(_match.PlayerById(seat));
        rec.Placement = _match.PlayerById(seat).Placement;
        return rec;
    }

    private void CloseWithError(string message)
    {
        foreach (var s in _seats)
        {
            if (s.Conn == null) continue;
            Error(s.Conn, message);
            if (s.Conn.TftRoom == this) s.Conn.TftRoom = null;
        }
        IsClosed = true;
    }

    // ---------------- Gửi trạng thái ----------------

    private TftPlayerDto PlayerDto(Seat s)
    {
        if (!Started)
            return new TftPlayerDto { id = s.Id, name = s.Name, isBot = s.IsBot, connected = s.Connected, rating = s.Rating, hp = TftRules.StartHp, level = 1 };
        return TftNet.Player(_match.PlayerById(s.Index), s.Id, s.IsBot || s.Connected, s.Ready, s.Rating);
    }

    private void SendState(Seat seat, ShopResult result, string action)
    {
        if (seat.Conn == null) return;
        var dto = TftNet.State(_match, _match.PlayerById(seat.Index), result, action);
        dto.roomId = Id;
        dto.timeLeftMs = TimeLeftMs;
        dto.ready = seat.Ready;
        dto.players = _seats.Select(PlayerDto).ToArray();
        seat.Conn.Send(new TftMessage { type = TftMsgType.State, state = dto });
    }

    private void BroadcastState()
    {
        foreach (var s in _seats) if (!s.IsBot) SendState(s, null, "");
    }

    private void BroadcastLobby()
    {
        var lobby = new TftLobbyDto
        {
            roomId = Id,
            startsIn = IsPrivate && !_startRequested ? -1f : TimeLeftMs / 1000f,
            isPrivate = IsPrivate,
            hostId = HostId,
            players = _seats.Select(PlayerDto).ToArray(),
        };
        foreach (var s in _seats) s.Conn?.Send(new TftMessage { type = TftMsgType.Lobby, lobby = lobby });
    }
}

public sealed class TftRoomManager
{
    private readonly object _sync = new();
    private readonly List<TftRoom> _rooms = new();
    /// <summary>token → (phòng, playerId) để kết nối lại.</summary>
    private readonly Dictionary<string, (TftRoom room, string playerId)> _seats = new();
    private readonly TftServerConfig _config;
    private readonly ILogger<TftRoomManager> _log;
    private readonly ProfileStore _profiles;
    private readonly TelemetryWriter _telemetry;

    public string CatalogHash { get; } = TftNet.CatalogHash();
    /// <summary>Rank/lịch sử TFT (tách khỏi rank SAP).</summary>
    public ProfileStore Profiles => _profiles;

    public TftRoomManager(TftServerConfig config, ILogger<TftRoomManager> log, ProfileStore profiles = null, TelemetryWriter telemetry = null)
    {
        _config = config;
        _log = log;
        _profiles = profiles;
        _telemetry = telemetry;
    }

    public int RoomCount
    {
        get { lock (_sync) return _rooms.Count; }
    }

    private TftRoom NewRoom(bool isPrivate)
    {
        var room = new TftRoom(_config, _log, isPrivate, code => _rooms.Any(r => r.Id == code), _profiles, _telemetry);
        _rooms.Add(room);
        return room;
    }

    private TftRoom Seat(Connection conn, TftRoom room)
    {
        if (room == null || !room.Join(conn)) return null;
        _seats[conn.Token] = (room, conn.PlayerId);
        return room;
    }

    public TftRoom QuickMatch(Connection conn)
    {
        lock (_sync) return Seat(conn, _rooms.FirstOrDefault(r => r.CanQuickJoin) ?? NewRoom(false));
    }

    public TftRoom CreatePrivate(Connection conn)
    {
        lock (_sync) return Seat(conn, NewRoom(true));
    }

    public TftRoom JoinByCode(Connection conn, string code)
    {
        if (string.IsNullOrWhiteSpace(code)) return null;
        code = code.Trim().ToUpperInvariant();
        lock (_sync) return Seat(conn, _rooms.FirstOrDefault(r => r.Id == code && r.CanJoin));
    }

    public TftRoom TryRejoin(Connection conn, string token)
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
            TftRoom[] snapshot;
            lock (_sync)
            {
                _rooms.RemoveAll(r => r.IsClosed);
                foreach (var key in _seats.Where(kv => kv.Value.room.IsClosed).Select(kv => kv.Key).ToList()) _seats.Remove(key);
                snapshot = _rooms.ToArray();
            }
            foreach (var r in snapshot)
            {
                try { r.Tick(); }
                catch (Exception e) { _log.LogError(e, "TFT room {Room} tick failed", r.Id); }
            }
            await Task.Delay(200, ct);
        }
    }
}

/// <summary>Một dòng telemetry ván TFT – so tỉ lệ top-4 thực tế với BalanceSim (M10). Không ghi tên/khoá hồ sơ.</summary>
public sealed class TftGameRecord
{
    public string Room { get; set; } = "";
    public bool IsPrivate { get; set; }
    public int Seed { get; set; }
    public int Rounds { get; set; }
    public string Brain { get; set; } = "";
    public int Humans { get; set; }
    public DateTime FinishedUtc { get; set; }
    public List<TftSeatRecord> Players { get; set; } = new();

    public static TftGameRecord From(TftMatch match, int seed, string room, bool isPrivate, BrainKind brain, int humans,
        Func<int, TftSeatRecord> finalBoard)
    {
        var rec = new TftGameRecord
        {
            Room = room, IsPrivate = isPrivate, Seed = seed, Rounds = match.Round, Brain = brain.ToString(),
            Humans = humans, FinishedUtc = DateTime.UtcNow,
        };
        foreach (var p in match.Players) rec.Players.Add(finalBoard(p.Id));
        return rec;
    }
}

public sealed class TftSeatRecord
{
    public int Seat { get; set; }
    public bool IsBot { get; set; }
    public int Placement { get; set; }
    public int Level { get; set; }
    public string[] Champions { get; set; } = Array.Empty<string>();
    public string[] Traits { get; set; } = Array.Empty<string>();

    public static TftSeatRecord Snapshot(TftPlayer p) => new()
    {
        Seat = p.Id,
        IsBot = p.IsBot,
        Placement = p.Placement,
        Level = p.Level,
        Champions = p.Board.Values.Select(c => c.Def.Id + "*" + c.Star).OrderBy(x => x, StringComparer.Ordinal).ToArray(),
        Traits = TraitCounter.Count(p).Where(t => t.ActiveThreshold > 0).Select(t => t.Trait.Id + ":" + t.ActiveThreshold).ToArray(),
    };
}
