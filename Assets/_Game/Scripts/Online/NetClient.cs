using System;
using System.Collections.Concurrent;
using System.IO;
using System.Net.WebSockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Game.Net;
using UnityEngine;

namespace Game.Online
{
    /// <summary>
    /// WebSocket tới GameServer. Nhận ở luồng nền, xếp hàng; OnlineSession.Update lấy ra trên luồng chính.
    /// </summary>
    public sealed class NetClient : IDisposable
    {
        private readonly ConcurrentQueue<NetMessage> _inbox = new ConcurrentQueue<NetMessage>();
        private readonly SemaphoreSlim _sendLock = new SemaphoreSlim(1, 1);
        private ClientWebSocket _socket;
        private CancellationTokenSource _cts;

        public bool IsConnected => _socket != null && _socket.State == WebSocketState.Open;
        /// <summary>Đặt true khi kết nối rớt (luồng chính đọc rồi báo View).</summary>
        public bool Dropped { get; private set; }

        public async Task ConnectAsync(string url)
        {
            Dispose();
            Dropped = false;
            _cts = new CancellationTokenSource();
            _socket = new ClientWebSocket();
            await _socket.ConnectAsync(new Uri(url), _cts.Token);
            _ = Task.Run(() => ReceiveLoop(_socket, _cts.Token));
        }

        public bool TryDequeue(out NetMessage msg) => _inbox.TryDequeue(out msg);

        public async void Send(NetMessage msg)
        {
            if (!IsConnected) return;
            var bytes = Encoding.UTF8.GetBytes(JsonUtility.ToJson(msg));
            await _sendLock.WaitAsync();
            try
            {
                await _socket.SendAsync(new ArraySegment<byte>(bytes), WebSocketMessageType.Text, true, _cts.Token);
            }
            catch (Exception e)
            {
                Debug.LogWarning("[Net] send failed: " + e.Message);
                Dropped = true;
            }
            finally
            {
                _sendLock.Release();
            }
        }

        private async Task ReceiveLoop(ClientWebSocket socket, CancellationToken ct)
        {
            var buffer = new byte[16 * 1024];
            using (var ms = new MemoryStream())
            {
                try
                {
                    while (socket.State == WebSocketState.Open && !ct.IsCancellationRequested)
                    {
                        var r = await socket.ReceiveAsync(new ArraySegment<byte>(buffer), ct);
                        if (r.MessageType == WebSocketMessageType.Close) break;
                        ms.Write(buffer, 0, r.Count);
                        if (!r.EndOfMessage) continue;
                        var json = Encoding.UTF8.GetString(ms.ToArray());
                        ms.SetLength(0);
                        var msg = JsonUtility.FromJson<NetMessage>(json);
                        if (msg != null) _inbox.Enqueue(msg);
                    }
                }
                catch (Exception) when (ct.IsCancellationRequested) { }
                catch (Exception e)
                {
                    Debug.LogWarning("[Net] receive failed: " + e.Message);
                }
            }
            Dropped = true;
        }

        public void Dispose()
        {
            if (_socket == null) return;
            try
            {
                _cts.Cancel();
                if (_socket.State == WebSocketState.Open)
                    _socket.CloseOutputAsync(WebSocketCloseStatus.NormalClosure, "bye", CancellationToken.None);
            }
            catch (Exception) { }
            _socket.Dispose();
            _socket = null;
        }
    }
}
