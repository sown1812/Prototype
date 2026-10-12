using System.Net.WebSockets;
using System.Text;
using System.Text.Json;
using Game.Logic;
using Game.Net;
using Game.Server;

// Client giả lập: N người chơi kết nối, thao tác ngẫu nhiên, mô phỏng lại mọi trận và so với kết quả server.
// Chạy: dotnet run --project Server/TestClient -- [ws://localhost:5080/ws] [số người] [thư mục Units]
string url = args.Length > 0 ? args[0] : "ws://localhost:5080/ws";
int humans = args.Length > 1 ? int.Parse(args[1]) : 2;
string unitsDir = args.Length > 2 ? args[2] : Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../../../Assets/_Game/Data/Units"));

var defs = UnitDataLoader.Load(unitsDir);
var defsById = NetUtil.DefsById(defs);
var hash = NetUtil.DefsHash(defs);
var abilities = AbilityRegistry.CreateDefault();
var json = new JsonSerializerOptions { IncludeFields = true };
int mismatches = 0, battles = 0;

var tasks = Enumerable.Range(0, humans).Select(i => Task.Run(() => Play(i))).ToArray();
var placements = await Task.WhenAll(tasks);
Console.WriteLine($"DONE battles={battles} mismatches={mismatches} placements=[{string.Join(",", placements)}]");
return mismatches == 0 && placements.All(p => p >= 1) ? 0 : 1;

async Task<int> Play(int index)
{
    var rng = new Random(index * 31 + 7);
    using var ws = new ClientWebSocket();
    await ws.ConnectAsync(new Uri(url), CancellationToken.None);
    async Task Send(NetMessage m) =>
        await ws.SendAsync(Encoding.UTF8.GetBytes(JsonSerializer.Serialize(m, json)), WebSocketMessageType.Text, true, CancellationToken.None);

    await Send(new NetMessage { type = MsgType.Hello, name = "Tester" + index });
    await Send(NetMessage.Of(MsgType.QuickMatch));
    int lastRoundPlayed = 0;
    var buffer = new byte[256 * 1024];

    while (ws.State == WebSocketState.Open)
    {
        int len = 0;
        WebSocketReceiveResult r;
        do
        {
            r = await ws.ReceiveAsync(new ArraySegment<byte>(buffer, len, buffer.Length - len), CancellationToken.None);
            len += r.Count;
        } while (!r.EndOfMessage);
        if (r.MessageType == WebSocketMessageType.Close) break;
        var msg = JsonSerializer.Deserialize<NetMessage>(buffer.AsSpan(0, len), json);

        switch (msg.type)
        {
            case MsgType.Welcome:
                if (msg.defsHash != hash) Console.WriteLine($"[{index}] DEFS HASH MISMATCH {msg.defsHash} vs {hash}");
                break;
            case MsgType.Lobby:
                Console.WriteLine($"[{index}] lobby {msg.lobby.roomId} players={msg.lobby.players.Length} startsIn={msg.lobby.startsIn:F0}s");
                break;
            case MsgType.State:
                var s = msg.state;
                if (s.phase == nameof(MatchPhase.Prep) && s.round != lastRoundPlayed && s.lastResult == "")
                {
                    lastRoundPlayed = s.round;
                    // Vài thao tác ngẫu nhiên rồi sẵn sàng.
                    for (int k = 0; k < 6; k++)
                    {
                        switch (rng.Next(4))
                        {
                            case 0: await Send(NetMessage.Action(MsgType.Buy, rng.Next(5), rng.Next(5))); break;
                            case 1: await Send(NetMessage.Action(MsgType.Move, rng.Next(5), rng.Next(5))); break;
                            case 2: await Send(NetMessage.Action(MsgType.BuyFood, rng.Next(2), rng.Next(5))); break;
                            default: await Send(NetMessage.Of(MsgType.Reroll)); break;
                        }
                    }
                    await Send(NetMessage.Of(MsgType.Ready));
                }
                break;
            case MsgType.Battle:
                var b = msg.battle;
                var result = NetUtil.Resimulate(b, defsById, abilities);
                string local = result.Winner == BattleOutcome.Draw ? "draw" : (result.Winner == BattleOutcome.SideAWins) == b.selfIsA ? "win" : "loss";
                Interlocked.Increment(ref battles);
                if (local != b.outcome)
                {
                    Interlocked.Increment(ref mismatches);
                    Console.WriteLine($"[{index}] MISMATCH round {b.round}: server={b.outcome} local={local}");
                }
                Console.WriteLine($"[{index}] round {b.round} vs {b.opponentName}{(b.ghost ? " (ghost)" : "")}: {b.outcome} -{b.hpLoss}hp, events={result.Events.Count}");
                await Send(NetMessage.Of(MsgType.BattleDone));
                break;
            case MsgType.GameOver:
                Console.WriteLine($"[{index}] GAME OVER placement #{msg.result.placement}");
                try { await ws.CloseAsync(WebSocketCloseStatus.NormalClosure, "done", CancellationToken.None); } catch (WebSocketException) { }
                return msg.result.placement;
            case MsgType.Error:
                Console.WriteLine($"[{index}] error: {msg.message}");
                break;
        }
    }
    return 0;
}
