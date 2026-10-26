using System.Net.WebSockets;
using System.Text;
using System.Text.Json;
using System.Threading.Channels;
using Game.Net;

namespace Game.Server;

/// <summary>Một client WebSocket. Gửi tin qua hàng đợi để không bao giờ ghi song song vào socket.</summary>
public sealed class Connection
{
    public static readonly JsonSerializerOptions Json = new() { IncludeFields = true };

    private readonly WebSocket _socket;
    private readonly Channel<string> _outbox = Channel.CreateUnbounded<string>();

    /// <summary>Đổi khi kết nối lại vào chỗ cũ (Rejoin).</summary>
    public string PlayerId { get; set; } = "p_" + Guid.NewGuid().ToString("N")[..10];
    /// <summary>Bí mật để kết nối lại – chỉ gửi cho chính client này.</summary>
    public string Token { get; set; } = Guid.NewGuid().ToString("N");

    // Token bucket chống spam: 20 tin/giây, dồn tối đa 40.
    private double _tokens = 40;
    private DateTime _lastRefill = DateTime.UtcNow;
    public int Dropped { get; private set; }

    /// <summary>False nếu client gửi quá nhanh (tin bị bỏ).</summary>
    public bool AllowMessage()
    {
        var now = DateTime.UtcNow;
        _tokens = Math.Min(40, _tokens + (now - _lastRefill).TotalSeconds * 20);
        _lastRefill = now;
        if (_tokens < 1) { Dropped++; return false; }
        _tokens -= 1;
        return true;
    }
    public string Name { get; set; } = "Người chơi";
    /// <summary>Id công khai của hồ sơ rank (từ khoá client gửi trong hello). Rỗng = không tính rank.</summary>
    public string ProfileId { get; set; } = "";
    public Room Room { get; set; }
    /// <summary>Phòng TFT (giao thức v2, endpoint /tft).</summary>
    public TftRoom TftRoom { get; set; }
    public bool IsOpen => _socket.State == WebSocketState.Open;

    public Connection(WebSocket socket) => _socket = socket;

    public void Send(NetMessage msg) => SendJson(msg);

    public void Send(TftMessage msg) => SendJson(msg);

    private void SendJson<T>(T msg)
    {
        if (IsOpen) _outbox.Writer.TryWrite(JsonSerializer.Serialize(msg, Json));
    }

    public async Task RunSenderAsync(CancellationToken ct)
    {
        try
        {
            await foreach (var text in _outbox.Reader.ReadAllAsync(ct))
            {
                if (!IsOpen) break;
                await _socket.SendAsync(Encoding.UTF8.GetBytes(text), WebSocketMessageType.Text, true, ct);
            }
        }
        catch (OperationCanceledException) { }
        catch (WebSocketException) { }
    }

    /// <summary>Đọc tin tới khi đóng. Trả null khi kết nối kết thúc.</summary>
    public Task<NetMessage> ReceiveAsync(CancellationToken ct) => ReceiveAsync(ct, NetMessage.Of);

    public Task<TftMessage> ReceiveTftAsync(CancellationToken ct) => ReceiveAsync(ct, TftMessage.Of);

    private async Task<T> ReceiveAsync<T>(CancellationToken ct, Func<string, T> invalid) where T : class
    {
        var buffer = new byte[16 * 1024];
        using var ms = new MemoryStream();
        while (true)
        {
            WebSocketReceiveResult r;
            try { r = await _socket.ReceiveAsync(buffer, ct); }
            catch (Exception) { return null; }
            if (r.MessageType == WebSocketMessageType.Close) return null;
            ms.Write(buffer, 0, r.Count);
            if (ms.Length > 64 * 1024) return null;
            if (!r.EndOfMessage) continue;
            try { return JsonSerializer.Deserialize<T>(ms.ToArray(), Json) ?? invalid("invalid"); }
            catch (JsonException) { return invalid("invalid"); }
        }
    }

    public void Complete() => _outbox.Writer.TryComplete();

    public async Task CloseAsync()
    {
        Complete();
        try
        {
            if (IsOpen) await _socket.CloseAsync(WebSocketCloseStatus.NormalClosure, "bye", CancellationToken.None);
        }
        catch (Exception) { }
    }
}
