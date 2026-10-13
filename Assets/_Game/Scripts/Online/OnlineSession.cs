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
        private const string TokenPref = "Online.Token";
        private const string ProfilePref = "Online.Profile";
        private const int MaxReconnectAttempts = 3;

        private readonly NetClient _client = new NetClient();
        private bool _wasConnected;
        private string _url = DefaultUrl;
        private bool _leaving;
        private bool _inMatch;
        private bool _reconnecting;

        /// <summary>Đã kết nối và chào server – có thể gọi QuickMatch().</summary>
        public event Action Connected;
        public event Action<LobbyDto> LobbyChanged;
        /// <summary>Trạng thái mới đã áp vào Shop.State.</summary>
        public event Action<StateDto> StateChanged;
        /// <summary>Trận của mình: dto (đối thủ, selfIsA, outcome, hpLoss) + kết quả mô phỏng lại để BattleView phát.</summary>
        public event Action<BattleDto, BattleResult> BattleReceived;
        public event Action<ResultDto> GameOver;
        public event Action<string> Error;
        /// <summary>Mất kết nối hẳn (đã thử kết nối lại không được, hoặc không ở trong trận).</summary>
        public event Action Disconnected;
        /// <summary>Đang thử kết nối lại (lần thứ n) – View hiện "Đang kết nối lại…".</summary>
        public event Action<int> Reconnecting;
        /// <summary>Đã vào lại trận cũ sau khi rớt mạng; trạng thái/trận sẽ được gửi lại ngay sau đó.</summary>
        public event Action Rejoined;
        /// <summary>Hồ sơ rank của mình (sau RequestProfile).</summary>
        public event Action<ProfileDto> ProfileReceived;
        /// <summary>Top bảng xếp hạng (sau RequestLeaderboard).</summary>
        public event Action<LeaderboardEntryDto[]> LeaderboardReceived;
        /// <summary>Đã áp bản cân bằng của phòng (server có thể đổi số mà không cần cập nhật app).</summary>
        public event Action<BalanceDto> BalanceApplied;

        public AbilityRegistry Abilities { get; private set; }
        public IDictionary<string, UnitDef> Defs { get; private set; }
        public OnlineShop Shop { get; private set; }
        public string PlayerId { get; private set; } = "";
        public string PlayerName { get; private set; } = "";
        /// <summary>Mã phòng hiện tại (phòng riêng: chia sẻ cho bạn bè).</summary>
        public string RoomCode => Lobby != null && !string.IsNullOrEmpty(Lobby.roomId) ? Lobby.roomId : LastState != null ? LastState.roomId : "";
        public bool IsHost => Lobby != null && Lobby.hostId == PlayerId;
        /// <summary>False nếu dữ liệu quân của client khác server (trận mô phỏng lại có thể sai) – View nên cảnh báo.</summary>
        public bool DefsMatch { get; private set; } = true;
        public bool IsConnected => _client.IsConnected;
        public LobbyDto Lobby { get; private set; }
        public StateDto LastState { get; private set; }
        public BattleDto LastBattle { get; private set; }
        public ProfileDto LastProfile { get; private set; }
        /// <summary>Bản cân bằng đang áp (rỗng = dữ liệu gốc trong UnitDatabase).</summary>
        public BalanceDto Balance { get; private set; } = new BalanceDto();

        private List<UnitDef> _baseDefs = new List<UnitDef>();

        public static OnlineSession Create(UnitDatabase database, AbilityRegistry abilities = null)
        {
            var go = new GameObject("OnlineSession");
            DontDestroyOnLoad(go);
            var s = go.AddComponent<OnlineSession>();
            s.Abilities = abilities ?? AbilityRegistry.CreateDefault();
            s._baseDefs = database.ToDefs();
            s.Defs = NetUtil.DefsById(s._baseDefs);
            s.Shop = new OnlineShop(s.Defs, s.Abilities, s._client.Send);
            return s;
        }

        private void Awake() => Application.runInBackground = true;

        public async void Connect(string url, string playerName)
        {
            PlayerName = string.IsNullOrWhiteSpace(playerName) ? "Người chơi" : playerName.Trim();
            _url = string.IsNullOrWhiteSpace(url) ? DefaultUrl : url.Trim();
            _leaving = false;
            try
            {
                await _client.ConnectAsync(_url);
                _wasConnected = true;
                // Gửi token cũ (nếu có): server cho vào lại trận đang chơi dở, không có thì bỏ qua.
                _client.Send(new NetMessage { type = MsgType.Hello, name = PlayerName, token = SavedToken, profile = ProfileKey });
                Connected?.Invoke();
            }
            catch (Exception e)
            {
                Error?.Invoke("Không kết nối được server: " + e.Message);
            }
        }

        public void QuickMatch() => _client.Send(NetMessage.Of(MsgType.QuickMatch));
        /// <summary>Tạo phòng riêng – mã phòng có trong LobbyChanged (lobby.roomId) / RoomCode.</summary>
        public void CreateRoom() => _client.Send(NetMessage.Of(MsgType.CreateRoom));
        public void JoinRoom(string code) => _client.Send(new NetMessage { type = MsgType.JoinRoom, roomCode = code ?? "" });
        /// <summary>Chủ phòng riêng bắt đầu ngay (bot lấp chỗ trống).</summary>
        public void StartRoom() => _client.Send(NetMessage.Of(MsgType.StartRoom));
        /// <summary>Người đã bị loại chọn xem trận của người chơi khác.</summary>
        public void Spectate(string playerId) => _client.Send(new NetMessage { type = MsgType.Spectate, targetId = playerId ?? "" });
        /// <summary>Bật/tắt Sẵn sàng (kết thúc lượt sớm).</summary>
        public void ToggleReady() => _client.Send(NetMessage.Of(MsgType.Ready));
        /// <summary>Gọi khi BattleView phát xong trận để server sang vòng sớm.</summary>
        public void BattleDone() => _client.Send(NetMessage.Of(MsgType.BattleDone));
        /// <summary>Xin hồ sơ rank + lịch sử gần đây (không cần ở trong phòng).</summary>
        public void RequestProfile() => _client.Send(NetMessage.Of(MsgType.GetProfile));
        public void RequestLeaderboard() => _client.Send(NetMessage.Of(MsgType.GetLeaderboard));

        public void Leave()
        {
            _leaving = true;
            _inMatch = false;
            SavedToken = "";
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
                if (!_leaving && _inMatch) ReconnectLoop();
                else Disconnected?.Invoke();
            }
        }

        /// <summary>Rớt mạng giữa trận: thử lại sau 1s, 2s, 4s với token cũ; hết lượt thì báo Disconnected.</summary>
        private async void ReconnectLoop()
        {
            if (_reconnecting) return;
            _reconnecting = true;
            for (int attempt = 1; attempt <= MaxReconnectAttempts && !_leaving; attempt++)
            {
                Reconnecting?.Invoke(attempt);
                await System.Threading.Tasks.Task.Delay(1000 * (1 << (attempt - 1)));
                try
                {
                    await _client.ConnectAsync(_url);
                    _wasConnected = true;
                    _client.Send(new NetMessage { type = MsgType.Hello, name = PlayerName, token = SavedToken, profile = ProfileKey });
                    _reconnecting = false;
                    return;
                }
                catch (Exception e)
                {
                    Debug.LogWarning("[Net] reconnect " + attempt + " failed: " + e.Message);
                }
            }
            _reconnecting = false;
            _inMatch = false;
            Disconnected?.Invoke();
        }

        private static string SavedToken
        {
            get { try { return PlayerPrefs.GetString(TokenPref, ""); } catch { return ""; } }
            set { try { PlayerPrefs.SetString(TokenPref, value ?? ""); PlayerPrefs.Save(); } catch { /* bỏ qua */ } }
        }

        /// <summary>Khoá hồ sơ ngẫu nhiên, tạo một lần cho mỗi thiết bị – server giữ điểm rank theo khoá này.</summary>
        public static string ProfileKey
        {
            get
            {
                try
                {
                    string key = PlayerPrefs.GetString(ProfilePref, "");
                    if (key.Length == 0)
                    {
                        key = Guid.NewGuid().ToString("N");
                        PlayerPrefs.SetString(ProfilePref, key);
                        PlayerPrefs.Save();
                    }
                    return key;
                }
                catch { return ""; }
            }
        }

        private void Dispatch(NetMessage msg)
        {
            switch (msg.type)
            {
                case MsgType.Welcome:
                    PlayerId = msg.playerId;
                    // Token mới chỉ lưu khi vào phòng (xem Lobby/State) – giữ token cũ để còn vào lại trận dở.
                    _pendingToken = msg.token;
                    DefsMatch = msg.defsHash == NetUtil.DefsHash(Defs.Values);
                    if (!DefsMatch) Debug.LogWarning("[Net] Dữ liệu quân khác server: " + msg.defsHash);
                    break;
                case MsgType.Rejoined:
                    PlayerId = msg.playerId;
                    _inMatch = true;
                    Rejoined?.Invoke();
                    break;
                case MsgType.Lobby:
                    CommitToken();
                    Lobby = msg.lobby;
                    LobbyChanged?.Invoke(msg.lobby);
                    break;
                case MsgType.State:
                    CommitToken();
                    _inMatch = msg.state.phase != "Finished";
                    LastState = msg.state;
                    if (Shop.Apply(msg.state)) StateChanged?.Invoke(msg.state);
                    break;
                case MsgType.Battle:
                    LastBattle = msg.battle;
                    BattleReceived?.Invoke(msg.battle, NetUtil.Resimulate(msg.battle, Defs, Abilities));
                    break;
                case MsgType.GameOver:
                    _inMatch = false;
                    SavedToken = "";
                    GameOver?.Invoke(msg.result);
                    break;
                case MsgType.Error:
                    Error?.Invoke(msg.message);
                    break;
                case MsgType.Profile:
                    LastProfile = msg.profileInfo;
                    ProfileReceived?.Invoke(msg.profileInfo);
                    break;
                case MsgType.Leaderboard:
                    LeaderboardReceived?.Invoke(msg.leaderboard ?? new LeaderboardEntryDto[0]);
                    break;
                case MsgType.Balance:
                    ApplyBalance(msg.balance, msg.defsHash);
                    break;
            }
        }

        /// <summary>
        /// Về dữ liệu gốc rồi áp bản cân bằng của phòng (phòng trước có thể dùng nhánh A/B khác). Sửa tại chỗ
        /// Defs/Abilities mà Shop đang giữ, để dự đoán shop và mô phỏng lại trận khớp server.
        /// </summary>
        public void ApplyBalance(BalanceDto balance, string expectedDefsHash = "")
        {
            Balance = balance ?? new BalanceDto();
            foreach (var kv in NetUtil.DefsById(_baseDefs)) Defs[kv.Key] = kv.Value;
            Balance.ApplyDefs(Defs);
            Balance.ApplyAbilities(Abilities);
            Shop.Economy = Balance.CreateEconomy();
            if (!string.IsNullOrEmpty(expectedDefsHash))
            {
                DefsMatch = expectedDefsHash == NetUtil.DefsHash(Defs.Values);
                if (!DefsMatch) Debug.LogWarning("[Net] Dữ liệu quân sau khi áp bản cân bằng vẫn khác server: " + expectedDefsHash);
            }
            BalanceApplied?.Invoke(Balance);
        }

        private string _pendingToken = "";

        /// <summary>Đã vào phòng bằng kết nối này → token của kết nối này là token cần nhớ.</summary>
        private void CommitToken()
        {
            if (string.IsNullOrEmpty(_pendingToken)) return;
            SavedToken = _pendingToken;
            _pendingToken = "";
        }

        private void OnDestroy() => _client.Dispose();
    }
}
