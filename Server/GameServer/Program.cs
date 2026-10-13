using Game.Logic;
using Game.Net;
using Game.Server;

// Server phòng 4 người. Chạy: dotnet run --project Server/GameServer -- [--port 5080] [--units <thư mục UnitData>] [--lobby 15] [--prep 30] [--data <thư mục rank/lịch sử>]
var argList = args.ToList();
string Arg(string name, string fallback)
{
    int i = argList.IndexOf(name);
    return i >= 0 && i + 1 < argList.Count ? argList[i + 1] : fallback;
}

int port = int.Parse(Arg("--port", Environment.GetEnvironmentVariable("PORT") ?? "5080"));
string unitsDir = Arg("--units", FindUnitsDir());
string dataDir = Arg("--data", Environment.GetEnvironmentVariable("DATA_DIR") ?? Path.Combine(Directory.GetCurrentDirectory(), "data"));
var config = new ServerConfig
{
    LobbyWaitSeconds = float.Parse(Arg("--lobby", "15"), System.Globalization.CultureInfo.InvariantCulture),
    PrepSeconds = float.Parse(Arg("--prep", "30"), System.Globalization.CultureInfo.InvariantCulture),
};

var defs = UnitDataLoader.Load(unitsDir);
var builder = WebApplication.CreateBuilder();
builder.WebHost.UseUrls($"http://0.0.0.0:{port}");
builder.Services.AddSingleton(config);
builder.Services.AddSingleton<IReadOnlyList<UnitDef>>(defs);
builder.Services.AddSingleton(sp => new ProfileStore(dataDir, sp.GetRequiredService<ILogger<ProfileStore>>()));
builder.Services.AddSingleton<RoomManager>();
var app = builder.Build();

var rooms = app.Services.GetRequiredService<RoomManager>();
var profiles = app.Services.GetRequiredService<ProfileStore>();
app.Logger.LogInformation("Loaded {Count} units from {Dir}, defs hash {Hash}", defs.Count, unitsDir, rooms.DefsHash);
_ = rooms.RunAsync(app.Lifetime.ApplicationStopping);

app.UseWebSockets(new WebSocketOptions { KeepAliveInterval = TimeSpan.FromSeconds(20) });
app.MapGet("/health", () => Results.Ok(new { ok = true, units = defs.Count, hash = rooms.DefsHash }));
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

app.Run();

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
