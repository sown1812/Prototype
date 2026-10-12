using System;
using System.Collections.Generic;
using Game.Data;
using Game.Logic;
using Game.Net;
using UnityEngine;

namespace Game.Online
{
    /// <summary>
    /// Phiên online cho View: kết nối, tìm trận, nhận trạng thái/trận/kết quả (sự kiện bắn trên luồng chính).
    /// View đọc <see cref="Shop"/> (IShopActions + PlayerState) giống chơi offline.
    /// </summary>
    public sealed class OnlineSession : MonoBehaviour
    {
        public const string DefaultUrl = "ws://localhost:5080/ws";

        private readonly NetClient _client = new NetClient();
        private bool _wasConnected;

        /// <summary>Đã kết nối và chào server – có thể gọi QuickMatch().</summary>
        public event Action Connected;
        public event Action<LobbyDto> LobbyChanged;
        /// <summary>Trạng thái mới đã áp vào Shop.State.</summary>
        public event Action<StateDto> StateChanged;
        /// <summary>Trận của mình: dto (đối thủ, selfIsA, outcome, hpLoss) + kết quả mô phỏng lại để BattleView phát.</summary>
        public event Action<BattleDto, BattleResult> BattleReceived;
        public event Action<ResultDto> GameOver;
        public event Action<string> Error;
        public event Action Disconnected;

        public AbilityRegistry Abilities { get; private set; }
        public IDictionary<string, UnitDef> Defs { get; private set; }
        public OnlineShop Shop { get; private set; }
        public string PlayerId { get; private set; } = "";
        public string PlayerName { get; private set; } = "";
        /// <summary>False nếu dữ liệu quân của client khác server (trận mô phỏng lại có thể sai) – View nên cảnh báo.</summary>
        public bool DefsMatch { get; private set; } = true;
        public bool IsConnected => _client.IsConnected;
        public LobbyDto Lobby { get; private set; }
        public StateDto LastState { get; private set; }
        public BattleDto LastBattle { get; private set; }

        public static OnlineSession Create(UnitDatabase database, AbilityRegistry abilities = null)
        {
            var go = new GameObject("OnlineSession");
            DontDestroyOnLoad(go);
            var s = go.AddComponent<OnlineSession>();
            s.Abilities = abilities ?? AbilityRegistry.CreateDefault();
            s.Defs = NetUtil.DefsById(database.ToDefs());
            s.Shop = new OnlineShop(s.Defs, s.Abilities, s._client.Send);
            return s;
        }

        private void Awake() => Application.runInBackground = true;

        public async void Connect(string url, string playerName)
        {
            PlayerName = string.IsNullOrWhiteSpace(playerName) ? "Người chơi" : playerName.Trim();
            try
            {
                await _client.ConnectAsync(string.IsNullOrWhiteSpace(url) ? DefaultUrl : url.Trim());
                _wasConnected = true;
                _client.Send(new NetMessage { type = MsgType.Hello, name = PlayerName });
                Connected?.Invoke();
            }
            catch (Exception e)
            {
                Error?.Invoke("Không kết nối được server: " + e.Message);
            }
        }

        public void QuickMatch() => _client.Send(NetMessage.Of(MsgType.QuickMatch));
        /// <summary>Bật/tắt Sẵn sàng (kết thúc lượt sớm).</summary>
        public void ToggleReady() => _client.Send(NetMessage.Of(MsgType.Ready));
        /// <summary>Gọi khi BattleView phát xong trận để server sang vòng sớm.</summary>
        public void BattleDone() => _client.Send(NetMessage.Of(MsgType.BattleDone));

        public void Leave()
        {
            _client.Send(NetMessage.Of(MsgType.Leave));
            _client.Dispose();
            _wasConnected = false;
        }

        private void Update()
        {
            while (_client.TryDequeue(out var msg)) Dispatch(msg);
            if (_wasConnected && _client.Dropped)
            {
                _wasConnected = false;
                Disconnected?.Invoke();
            }
        }

        private void Dispatch(NetMessage msg)
        {
            switch (msg.type)
            {
                case MsgType.Welcome:
                    PlayerId = msg.playerId;
                    DefsMatch = msg.defsHash == NetUtil.DefsHash(Defs.Values);
                    if (!DefsMatch) Debug.LogWarning("[Net] Dữ liệu quân khác server: " + msg.defsHash);
                    break;
                case MsgType.Lobby:
                    Lobby = msg.lobby;
                    LobbyChanged?.Invoke(msg.lobby);
                    break;
                case MsgType.State:
                    LastState = msg.state;
                    if (Shop.Apply(msg.state)) StateChanged?.Invoke(msg.state);
                    break;
                case MsgType.Battle:
                    LastBattle = msg.battle;
                    BattleReceived?.Invoke(msg.battle, NetUtil.Resimulate(msg.battle, Defs, Abilities));
                    break;
                case MsgType.GameOver:
                    GameOver?.Invoke(msg.result);
                    break;
                case MsgType.Error:
                    Error?.Invoke(msg.message);
                    break;
            }
        }

        private void OnDestroy() => _client.Dispose();
    }
}
