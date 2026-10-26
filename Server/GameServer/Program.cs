using Game.Logic;
using Game.Logic.Tft;
using Game.Net;
using Game.Server;

// Server: /ws = phòng 4 người kiểu SAP (giao thức v1), /tft = phòng TFT 8 người (giao thức v2, TftProtocol.cs).
// Chạy: dotnet run --project Server/GameServer -- [--port 5080] [--units <thư mục UnitData>] [--lobby 15] [--prep 30] [--data <thư mục rank/lịch sử>]
//   [--balance <config cân bằng .json>] [--balance-b <nhánh B> --ab 0.5] [--no-telemetry]
//   TFT: [--tft-lobby 15] [--tft-prep 30] [--tft-brain rule|utility|rl] [--tft-bots easy|normal|hard] [--rl-model <combat-l2.json>]
//   Biến môi trường tương ứng: PORT, DATA_DIR, BALANCE_FILE, BALANCE_B_FILE, AB_RATIO, TELEMETRY=0, ADMIN_TOKEN (bật POST /admin/balance/reload).
var argList = args.ToList();
string Arg(string name, string fallback)
{
    int i = argList.IndexOf(name);
    return i >= 0 && i + 1 < argList.Count ? argList[i + 1] : fallback;
}

int port = int.Parse(Arg("--port", Environment.GetEnvironmentVariable("PORT") ?? "5080"));
string unitsDir = Arg("--units", FindUnitsDir());
string dataDir = Arg("--data", Environment.GetEnvironmentVariable("DATA_DIR") ?? Path.Combine(Directory.GetCurrentDirectory(), "data"));
// Biến môi trường rỗng (docker compose truyền "${X:-}") = chưa đặt.
string Env(string name) => Environment.GetEnvironmentVariable(name) is { Length: > 0 } v ? v : null;
string balanceA = Arg("--balance", Env("BALANCE_FILE") ?? FindBalanceFile());
string balanceB = Arg("--balance-b", Env("BALANCE_B_FILE") ?? "");
double abRatio = double.Parse(Arg("--ab", Env("AB_RATIO") ?? "0.5"), System.Globalization.CultureInfo.InvariantCulture);
bool telemetry = !argList.Contains("--no-telemetry") && Environment.GetEnvironmentVariable("TELEMETRY") != "0";
string adminToken = Environment.GetEnvironmentVariable("ADMIN_TOKEN") ?? "";
var config = new ServerConfig
{
    LobbyWaitSeconds = float.Parse(Arg("--lobby", "15"), System.Globalization.CultureInfo.InvariantCulture),
    PrepSeconds = float.Parse(Arg("--prep", "30"), System.Globalization.CultureInfo.InvariantCulture),
};

string rlModel = Arg("--rl-model", Env("RL_MODEL") ?? FindRlModel());
var tftConfig = new TftServerConfig
{
    LobbyWaitSeconds = float.Parse(Arg("--tft-lobby", "15"), System.Globalization.CultureInfo.InvariantCulture),
    PrepSeconds = float.Parse(Arg("--tft-prep", (TftRules.PrepMs / 1000).ToString()), System.Globalization.CultureInfo.InvariantCulture),
    Brain = Enum.Parse<BrainKind>(Arg("--tft-brain", Env("TFT_BRAIN") ?? "utility"), ignoreCase: true),
    BotDifficulty = Enum.Parse<BotDifficulty>(Arg("--tft-bots", "normal"), ignoreCase: true),
    RlPolicy = File.Exists(rlModel) ? RlPolicy.FromJson(File.ReadAllText(rlModel)) : null,
};

var defs = UnitDataLoader.Load(unitsDir);
var builder = WebApplication.CreateBuilder();
builder.WebHost.UseUrls($"http://0.0.0.0:{port}");
builder.Services.AddSingleton(config);
builder.Services.AddSingleton<IReadOnlyList<UnitDef>>(defs);
builder.Services.AddSingleton(sp => new ProfileStore(dataDir, sp.GetRequiredService<ILogger<ProfileStore>>()));
builder.Services.AddSingleton(sp => new BalanceStore(defs, balanceA, balanceB, abRatio, sp.GetRequiredService<ILogger<BalanceStore>>()));
builder.Services.AddSingleton(sp => new TelemetryWriter(dataDir, telemetry, sp.GetRequiredService<ILogger<TelemetryWriter>>()));
builder.Services.AddSingleton(sp => new TftRoomManager(tftConfig, sp.GetRequiredService<ILogger<TftRoomManager>>(),
    // Rank TFT tách khỏi rank SAP: thư mục con riêng.
    new ProfileStore(Path.Combine(dataDir, "tft"), sp.GetRequiredService<ILogger<ProfileStore>>()), sp.GetRequiredService<TelemetryWriter>()));
builder.Services.AddSingleton(sp => new RoomManager(defs, sp.GetRequiredService<BalanceStore>(), config,
    sp.GetRequiredService<ILogger<RoomManager>>(), sp.GetRequiredService<ProfileStore>(), sp.GetRequiredService<TelemetryWriter>()));
var app = builder.Build();

var rooms = app.Services.GetRequiredService<RoomManager>();
var profiles = app.Services.GetRequiredService<ProfileStore>();
var balance = app.Services.GetRequiredService<BalanceStore>();
app.Logger.LogInformation("Loaded {Count} units from {Dir}, defs hash {Hash}", defs.Count, unitsDir, rooms.DefsHash);
var tftRooms = app.Services.GetRequiredService<TftRoomManager>();
app.Logger.LogInformation("TFT: brain {Brain}{Rl}, catalog hash {Hash}", tftConfig.Brain,
    tftConfig.Brain == BrainKind.Rl ? tftConfig.RlPolicy != null ? " (" + rlModel + ")" : " (no model → Utility)" : "", tftRooms.CatalogHash);
_ = rooms.RunAsync(app.Lifetime.ApplicationStopping);
_ = tftRooms.RunAsync(app.Lifetime.ApplicationStopping);

app.UseWebSockets(new WebSocketOptions { KeepAliveInterval = TimeSpan.FromSeconds(20) });
app.MapGet("/health", () => Results.Ok(new
{
    ok = true, units = defs.Count, hash = rooms.DefsHash, balance = balance.A.Dto.version,
    tftHash = tftRooms.CatalogHash, tftRooms = tftRooms.RoomCount,
    // Để TestClient đo CPU server: chênh cpuMs / chênh thời gian thực.
    cpuMs = (long)System.Diagnostics.Process.GetCurrentProcess().TotalProcessorTime.TotalMilliseconds,
}));
app.MapGet("/balance", () => Results.Json(balance.Describe()));
// Nạp lại file cân bằng không cần khởi động lại: phòng mới dùng bản mới. Tắt nếu không đặt ADMIN_TOKEN.
app.MapPost("/admin/balance/reload", (HttpRequest req) =>
{
    if (adminToken.Length == 0) return Results.NotFound();
    if (!System.Security.Cryptography.CryptographicOperations.FixedTimeEquals(
            System.Text.Encoding.UTF8.GetBytes(req.Headers["X-Admin-Token"].ToString()), System.Text.Encoding.UTF8.GetBytes(adminToken)))
        return Results.Unauthorized();
    try
    {
        balance.Reload();
        return Results.Json(balance.Describe());
    }
    catch (Exception e)
    {
        return Results.BadRequest(new { error = e.Message });
    }
});
app.MapGet("/leaderboard", (int? top) => Results.Json(profiles.Leaderboard(top ?? 50), Connection.Json));
app.MapGet("/history", (int? limit) => Results.Json(profiles.History(limit ?? 20), Connection.Json));
app.Map("/ws", async context =>
{
    if (!context.WebSockets.IsWebSocketRequest)
    {
        context.Response.StatusCode = 400;
        return;
    }
    using var socket = await context.WebSockets.AcceptWebSocketAsync();
    var conn = new Connection(socket);
    using var cts = CancellationTokenSource.CreateLinkedTokenSource(context.RequestAborted);
    var sender = conn.RunSenderAsync(cts.Token);
    conn.Send(new NetMessage { type = MsgType.Welcome, playerId = conn.PlayerId, defsHash = rooms.DefsHash, token = conn.Token });

    while (true)
    {
        var msg = await conn.ReceiveAsync(cts.Token);
        if (msg == null || msg.type == MsgType.Leave) break;
        if (!conn.AllowMessage())
        {
            if (conn.Dropped > 200) break; // spam liên tục → ngắt
            continue;
        }
        switch (msg.type)
        {
            case MsgType.Hello:
                if (!string.IsNullOrWhiteSpace(msg.name)) conn.Name = msg.name.Trim()[..Math.Min(16, msg.name.Trim().Length)];
                if (!string.IsNullOrWhiteSpace(msg.profile) && msg.profile.Length <= 128) conn.ProfileId = ProfileStore.PublicId(msg.profile);
                // Có token của trận đang chơi → vào lại chỗ cũ.
                if (conn.Room == null && rooms.TryRejoin(conn, msg.token) != null) break;
                break;
            case MsgType.GetProfile:
                conn.Send(new NetMessage { type = MsgType.Profile, profileInfo = profiles.Profile(conn.ProfileId, conn.Name) });
                break;
            case MsgType.GetLeaderboard:
                conn.Send(new NetMessage { type = MsgType.Leaderboard, leaderboard = profiles.Leaderboard(20) });
                break;
            case MsgType.QuickMatch:
                if (conn.Room == null && rooms.QuickMatch(conn) == null)
                    conn.Send(new NetMessage { type = MsgType.Error, message = "Không tìm được phòng" });
                break;
            case MsgType.CreateRoom:
                if (conn.Room == null && rooms.CreatePrivate(conn) == null)
                    conn.Send(new NetMessage { type = MsgType.Error, message = "Không tạo được phòng" });
                break;
            case MsgType.JoinRoom:
                if (conn.Room == null && rooms.JoinByCode(conn, msg.roomCode) == null)
                    conn.Send(new NetMessage { type = MsgType.Error, message = "Mã phòng không đúng, phòng đã đầy hoặc đã bắt đầu" });
                break;
            default:
                if (conn.Room != null) conn.Room.Handle(conn, msg);
                else conn.Send(new NetMessage { type = MsgType.Error, message = "Chưa vào phòng" });
                break;
        }
    }

    conn.Room?.Disconnect(conn);
    await conn.CloseAsync();
    cts.Cancel();
    try { await sender; } catch (OperationCanceledException) { }
});

app.Map("/tft", async context =>
{
    if (!context.WebSockets.IsWebSocketRequest)
    {
        context.Response.StatusCode = 400;
        return;
    }
    using var socket = await context.WebSockets.AcceptWebSocketAsync();
    var conn = new Connection(socket);
    using var cts = CancellationTokenSource.CreateLinkedTokenSource(context.RequestAborted);
    var sender = conn.RunSenderAsync(cts.Token);
    conn.Send(new TftMessage { type = TftMsgType.Welcome, playerId = conn.PlayerId, token = conn.Token, catalogHash = tftRooms.CatalogHash });

    while (true)
    {
        var msg = await conn.ReceiveTftAsync(cts.Token);
        if (msg == null || msg.type == TftMsgType.Leave) break;
        if (!conn.AllowMessage())
        {
            if (conn.Dropped > 200) break; // spam liên tục → ngắt
            continue;
        }
        switch (msg.type)
        {
            case TftMsgType.Hello:
                if (!string.IsNullOrWhiteSpace(msg.name)) conn.Name = msg.name.Trim()[..Math.Min(16, msg.name.Trim().Length)];
                if (!string.IsNullOrWhiteSpace(msg.profile) && msg.profile.Length <= 128) conn.ProfileId = ProfileStore.PublicId(msg.profile);
                if (conn.TftRoom == null) tftRooms.TryRejoin(conn, msg.token);
                break;
            case TftMsgType.GetProfile:
                conn.Send(new TftMessage { type = TftMsgType.Profile, profileInfo = tftRooms.Profiles.Profile(conn.ProfileId, conn.Name) });
                break;
            case TftMsgType.GetLeaderboard:
                conn.Send(new TftMessage { type = TftMsgType.Leaderboard, leaderboard = tftRooms.Profiles.Leaderboard(20) });
                break;
            case TftMsgType.QuickMatch:
                if (conn.TftRoom == null && tftRooms.QuickMatch(conn) == null)
                    conn.Send(new TftMessage { type = TftMsgType.Error, message = "Không tìm được phòng" });
                break;
            case TftMsgType.CreateRoom:
                if (conn.TftRoom == null && tftRooms.CreatePrivate(conn) == null)
                    conn.Send(new TftMessage { type = TftMsgType.Error, message = "Không tạo được phòng" });
                break;
            case TftMsgType.JoinRoom:
                if (conn.TftRoom == null && tftRooms.JoinByCode(conn, msg.roomCode) == null)
                    conn.Send(new TftMessage { type = TftMsgType.Error, message = "Mã phòng không đúng, phòng đã đầy hoặc đã bắt đầu" });
                break;
            default:
                if (conn.TftRoom != null) conn.TftRoom.Handle(conn, msg);
                else conn.Send(new TftMessage { type = TftMsgType.Error, message = "Chưa vào phòng" });
                break;
        }
    }

    conn.TftRoom?.Disconnect(conn);
    await conn.CloseAsync();
    cts.Cancel();
    try { await sender; } catch (OperationCanceledException) { }
});
app.MapGet("/tft/leaderboard", (int? top) => Results.Json(tftRooms.Profiles.Leaderboard(top ?? 50), Connection.Json));

app.Run();

static string FindRlModel()
{
    // Assets/_Game/Data/Tft/combat-l2.json (dev) hoặc ./Tft/combat-l2.json (bản deploy).
    var dir = new DirectoryInfo(AppContext.BaseDirectory);
    while (dir != null)
    {
        var candidate = Path.Combine(dir.FullName, "Assets", "_Game", "Data", "Tft", "combat-l2.json");
        if (File.Exists(candidate)) return candidate;
        dir = dir.Parent;
    }
    return Path.Combine(AppContext.BaseDirectory, "Tft", "combat-l2.json");
}

static string FindBalanceFile()
{
    // Assets/_Game/Data/Balance/balance.json (dev, B1 xuất từ Unity) hoặc ./Balance/balance.json (bản deploy). Không có = dữ liệu gốc.
    var dir = new DirectoryInfo(AppContext.BaseDirectory);
    while (dir != null)
    {
        var candidate = Path.Combine(dir.FullName, "Assets", "_Game", "Data", "Balance", "balance.json");
        if (File.Exists(candidate)) return candidate;
        dir = dir.Parent;
    }
    var deployed = Path.Combine(AppContext.BaseDirectory, "Balance", "balance.json");
    return File.Exists(deployed) ? deployed : "";
}

static string FindUnitsDir()
{
    // Tìm Assets/_Game/Data/Units đi ngược lên từ thư mục chạy (dev), hoặc ./Units (bản deploy).
    var dir = new DirectoryInfo(AppContext.BaseDirectory);
    while (dir != null)
    {
        var candidate = Path.Combine(dir.FullName, "Assets", "_Game", "Data", "Units");
        if (Directory.Exists(candidate)) return candidate;
        dir = dir.Parent;
    }
    return Path.Combine(AppContext.BaseDirectory, "Units");
}
