using System;
using Game.Data;
using Game.Logic;
using Game.Net;
using UnityEngine;
using UnityEngine.UI;

namespace Game.View
{
    /// <summary>Server events choose screens; the UI never advances a round or computes a result.</summary>
    public sealed class OnlineGameController : MonoBehaviour
    {
        public OnlineMenuView Menu { get; private set; }
        public PrepController Prep { get; private set; }
        public BattleView Battle { get; private set; }
        public PlayerTableView Players { get; private set; }
        public GameOverView Result { get; private set; }
        public LeaderboardView Leaderboard { get; private set; }
        public IOnlineGameSession Session => _session;
        public HudView Hud => _hud;
        public TutorialView Tutorial { get; private set; }
        private Func<IOnlineGameSession> _factory;
        private Func<IOnlineGameSession> _botFactory;
        private IOnlineGameSession _session;
        private UnitDatabase _db;
        private UiSkin _skin;
        private HudView _hud;
        private RectTransform _root;
        private GameObject _warning;
        private GameObject _battleWait;
        private GameObject _reconnectOverlay;
        private Text _reconnectMessage;
        private int _reconnectAttempt;
        private bool _reconnecting;
        private bool _matchStarted;
        private int _lastTick = -1;
        private enum ConnectionRequest { QuickMatch, CreateRoom, JoinRoom, Leaderboard, Bots }
        private ConnectionRequest _request;
        private string _joinCode;
        private StateDto _state;
        private float _prepDeadline;
        private int _lastPlayedRound = -1;
        private string _lastBattleKey;
        private int _shownRound = -1;
        private bool _replaying;
        private bool _disposed;

        public static OnlineGameController Create(RectTransform parent, UnitDatabase db, UiSkin skin, Func<IOnlineGameSession> factory = null, Func<IOnlineGameSession> botFactory = null, string balanceJson = null)
        {
            var root = Ui.Rect("OnlineGame", parent).Stretch();
            var c = root.gameObject.AddComponent<OnlineGameController>();
            c._root = root; c._db = db; c._skin = skin;
            c._factory = factory ?? (() => new OnlineSessionAdapter(db));
            c._botFactory = botFactory ?? (() => LocalMatchSession.Create(db, 0, balanceJson));
            c.Battle = BattleView.Create(root, db, AbilityRegistry.CreateDefault(), skin);
            c.Battle.Finished += c.OnBattleFinished;
            c._hud = HudView.Create(root, skin);
            c.Players = PlayerTableView.Create(root);
            c.Players.SpectateRequested += id => { if (!c._reconnecting && c.SelfEliminated()) c._session?.Spectate(id); };
            c.Menu = OnlineMenuView.Create(root, skin, db);
            c.Result = GameOverView.Create(root, skin);
            c.Result.RestartRequested += () => { if (c._request == ConnectionRequest.Bots) c.PlayBots(); else c.FindMatch(); };
            c.Result.MenuRequested += () => c.ReturnToStart("online_hint");
            c.Menu.BotsRequested += c.PlayBots;
            c.Menu.FindRequested += c.FindMatch;
            c.Menu.CreateRequested += c.CreateRoom;
            c.Menu.JoinRequested += c.JoinRoom;
            c.Menu.StartRequested += () => { if (c._session != null && c._session.IsHost) c._session.StartRoom(); };
            c.Menu.CancelRequested += () => c.ReturnToStart("online_hint");
            c.Menu.LeaderboardRequested += c.OpenLeaderboard;
            c.Leaderboard = LeaderboardView.Create(root, skin);
            c.Leaderboard.BackRequested += () => c.ReturnToStart("online_hint");
            c.Leaderboard.RetryRequested += c.RetryLeaderboard;
            c.Leaderboard.FindRequested += c.FindMatch;
            var warning = Ui.Surface("VersionWarning", root, new Color(0.98f, 0.80f, 0.34f));
            warning.rectTransform.Place(0.5f, 0, Vector2.zero, new Vector2(ScreenLayout.Portrait ? 880 : ScreenLayout.Compact ? 1200 : 1600, 28));
            var label = Ui.LocalizedText("WarningText", warning.transform, "data_mismatch", 16, Ui.Dark);
            label.rectTransform.Stretch();
            c._warning = warning.gameObject;
            var wait = Ui.Surface("BattleWait", root, Ui.Paper);
            if (ScreenLayout.Portrait) wait.rectTransform.Place(0.5f, 0.5f, new Vector2(0, -560), new Vector2(860, 64));
            else wait.rectTransform.Place(0.5f, 0.5f, new Vector2(0, -250), new Vector2(1260, 64));
            var waitText = Ui.LocalizedText("WaitingText", wait.transform, "waiting_opponents", 25, Ui.Dark);
            waitText.rectTransform.Stretch();
            c._battleWait = wait.gameObject;
            var reconnect = StatusView.Create(root, "ReconnectOverlay", "ReconnectMessage", "reconnect_hint", "CancelReconnect", () => c.ReturnToStart("disconnected"), skin);
            var reconnectText = reconnect.Message;
            c._reconnectMessage = reconnectText;
            LocalizedLabel.Bind(reconnectText, () => Localization.Format("reconnecting", c._reconnectAttempt));
            c._reconnectOverlay = reconnect.gameObject;
            c.Tutorial = TutorialView.Create(root, c, skin);
            c.ReturnToStart("online_hint");
            return c;
        }

        /// <summary>Chơi với máy: không cần server, ba bot lấp các ghế còn lại.</summary>
        public void PlayBots() => Connect(ConnectionRequest.Bots);
        public void FindMatch() => Connect(ConnectionRequest.QuickMatch);
        public void CreateRoom() => Connect(ConnectionRequest.CreateRoom);
        public void OpenLeaderboard() => Connect(ConnectionRequest.Leaderboard);
        private void RetryLeaderboard()
        {
            if (_session == null) { OpenLeaderboard(); return; }
            Leaderboard.ShowLoading();
            _session.RequestProfile(); _session.RequestLeaderboard();
        }
        public void JoinRoom()
        {
            string code = Menu.RoomInput.text.Trim().ToUpperInvariant();
            if (code.Length != 6) { Menu.ShowStart("invalid_room"); return; }
            foreach (char ch in code)
                if (!(ch >= 'A' && ch <= 'Z') && !(ch >= '0' && ch <= '9')) { Menu.ShowStart("invalid_room"); return; }
            _joinCode = code;
            Connect(ConnectionRequest.JoinRoom);
        }

        private void Connect(ConnectionRequest request)
        {
            bool bots = request == ConnectionRequest.Bots;
            string url = Menu.ServerInput.text.Trim();
            if (!bots && (!Uri.TryCreate(url, UriKind.Absolute, out var address) || (address.Scheme != "ws" && address.Scheme != "wss") || string.IsNullOrEmpty(address.Host)))
            { Menu.ShowStart("invalid_server"); return; }
            string name = Menu.NameInput.text.Trim();
            if (name.Length == 0) name = Localization.Get("default_player");
            PlayerPrefs.SetString(OnlineMenuView.NamePreference, name);
            if (!bots) PlayerPrefs.SetString(OnlineMenuView.ServerPreference, url);
            PlayerPrefs.Save();
            DisconnectSession();
            _request = request;
            _state = null; _lastPlayedRound = _shownRound = -1; _lastBattleKey = null; _replaying = _reconnecting = _matchStarted = false; _lastTick = -1;
            _reconnectOverlay.SetActive(false);
            Battle.Hide(); Result.Hide(); Leaderboard.Hide(); Players.gameObject.SetActive(false); _hud.gameObject.SetActive(false); _battleWait.SetActive(false);
            if (Prep != null) { Prep.Hide(); Destroy(Prep.gameObject); Prep = null; }
            Menu.ShowStart(); Menu.SetBusy(true);
            try
            {
                _session = bots ? _botFactory() : _factory();
                Prep = PrepController.Create(_root, _session.Shop, _db, _session.Abilities ?? AbilityRegistry.CreateDefault(), _hud, _skin);
                Prep.ReadyRequested += OnReady;
                Prep.Hide();
                // HUD and player strip sit above prep; menu and result remain overlays.
                _hud.transform.SetAsLastSibling(); Players.transform.SetAsLastSibling();
                Menu.transform.SetAsLastSibling(); Result.transform.SetAsLastSibling(); _battleWait.transform.SetAsLastSibling(); _warning.transform.SetAsLastSibling();
                _reconnectOverlay.transform.SetAsLastSibling();
                // Hướng dẫn chỉ chạy ở ván với máy – ván online có đồng hồ server không dừng được.
                if (bots) Tutorial.Begin(); else Tutorial.Stop();
                if (request == ConnectionRequest.Leaderboard) Leaderboard.ShowLoading();
                Subscribe(_session, true);
                _session.Connect(url, name);
            }
            catch (Exception) { ReturnToStart("connect_failed"); }
        }

        private void Subscribe(IOnlineGameSession session, bool add)
        {
            if (add)
            {
                session.Connected += OnConnected; session.LobbyChanged += OnLobby; session.StateChanged += OnState;
                session.BattleReceived += OnBattle; session.GameOver += OnResult; session.Error += OnError; session.Disconnected += OnDisconnected;
                session.Reconnecting += OnReconnecting; session.Rejoined += OnRejoined;
                session.ProfileReceived += Leaderboard.SetProfile; session.LeaderboardReceived += Leaderboard.SetEntries;
            }
            else
            {
                session.Connected -= OnConnected; session.LobbyChanged -= OnLobby; session.StateChanged -= OnState;
                session.BattleReceived -= OnBattle; session.GameOver -= OnResult; session.Error -= OnError; session.Disconnected -= OnDisconnected;
                session.Reconnecting -= OnReconnecting; session.Rejoined -= OnRejoined;
                session.ProfileReceived -= Leaderboard.SetProfile; session.LeaderboardReceived -= Leaderboard.SetEntries;
            }
        }
        private void OnConnected()
        {
            if (_session == null) return;
            switch (_request)
            {
                case ConnectionRequest.CreateRoom: _session.CreateRoom(); break;
                case ConnectionRequest.JoinRoom: _session.JoinRoom(_joinCode); break;
                case ConnectionRequest.Leaderboard: _session.RequestProfile(); _session.RequestLeaderboard(); break;
                case ConnectionRequest.Bots: _session.StartRoom(); break;
                default: _session.QuickMatch(); break;
            }
        }
        private void OnLobby(LobbyDto lobby)
        {
            if (_session == null || lobby == null) return;
            Menu.ShowLobby(lobby, _session.PlayerId, _session.IsHost);
            _warning.SetActive(!_session.DefsMatch);
        }
        private bool SelfEliminated()
        {
            if (_session == null || _state?.players == null) return false;
            foreach (var p in _state.players) if (p != null && p.id == _session.PlayerId) return p.eliminated;
            return false;
        }
        private void OnState(StateDto state)
        {
            if (_session == null || state == null) return;
            _state = state; _prepDeadline = Time.unscaledTime + Mathf.Max(0, state.timeLeft);
            if (!_matchStarted && (state.phase == "Prep" || state.phase == "Battle")) { _matchStarted = true; Feel.MatchFound(); }
            _warning.SetActive(!_session.DefsMatch);
            Players.SetPlayers(state.players, _session.PlayerId, canSpectate: SelfEliminated());
            Players.gameObject.SetActive(true);
            _hud.gameObject.SetActive(true);
            _hud.Refresh(_session.Shop.State, state.phase == "Prep" ? state.timeLeft : -1);
            if (state.phase == "Prep")
            {
                _replaying = false; Battle.Hide(); _battleWait.SetActive(false);
                if (SelfEliminated())
                { Prep.Hide(); Menu.ShowWaiting(true); Players.transform.SetAsLastSibling(); return; }
                Menu.Hide();
                if (!Prep.gameObject.activeSelf || _shownRound != state.round)
                { _shownRound = state.round; _lastTick = -1; Prep.Show(state.timeLeft, state.ready); }
                else Prep.SyncServer(state.timeLeft, state.ready, true);
                if (!string.IsNullOrEmpty(state.lastResult) && Enum.TryParse(state.lastResult, out ShopResult error) && error != ShopResult.Ok)
                    Prep.ShowServerError(error);
            }
            else
            {
                Prep.SyncServer(-1, state.ready, false); Prep.Hide();
                if (state.phase == "Battle" && !_replaying && !Battle.gameObject.activeSelf)
                { Menu.ShowWaiting(SelfEliminated()); Players.transform.SetAsLastSibling(); }
            }
        }
        private void OnReady() { if (!_reconnecting && _state?.phase == "Prep" && !SelfEliminated()) _session?.ToggleReady(); }
        private void OnBattle(BattleDto dto, BattleResult result)
        {
            if (_session == null || dto == null || result == null || dto.round < _lastPlayedRound) return;
            string key = dto.round + "|" + dto.spectating + "|" + dto.subjectId + "|" + dto.selfIsA + "|" + dto.opponentId;
            if (dto.round == _lastPlayedRound && (key == _lastBattleKey || !dto.spectating)) return;
            _lastPlayedRound = dto.round; _lastBattleKey = key; _replaying = true;
            Prep.Hide(); Menu.Hide(); Result.Hide(); _battleWait.SetActive(false);
            Players.gameObject.SetActive(true); _hud.gameObject.SetActive(true);
            var outcome = dto.outcome == "win" ? RoundOutcome.Win : dto.outcome == "loss" ? RoundOutcome.Loss : RoundOutcome.Draw;
            Battle.Play(result, outcome, dto.hpLoss, dto.selfIsA, dto.opponentName, dto.ghost, dto.spectating ? dto.subjectName ?? "" : null);
        }
        private void OnBattleFinished()
        {
            if (!_replaying || _session == null) return;
            _replaying = false;
            _battleWait.SetActive(true);
            _session.BattleDone();
        }
        private void OnResult(ResultDto result)
        {
            if (_session == null || result == null) return;
            _replaying = false; Battle.Hide(); Prep.Hide(); Menu.Hide(); _battleWait.SetActive(false);
            _hud.gameObject.SetActive(false); Players.gameObject.SetActive(false); Tutorial.Stop();
            Result.Show(result, _session.PlayerId, _request == ConnectionRequest.Bots);
        }
        private void OnError(string error)
        {
            string key = error != null && error.StartsWith("Không kết nối", StringComparison.Ordinal) ? "connect_failed" : "server_error";
            if (_request == ConnectionRequest.Leaderboard && Leaderboard.gameObject.activeSelf)
            { DisconnectSession(); Leaderboard.ShowError(key); return; }
            ReturnToStart(key);
        }
        private void OnDisconnected() => ReturnToStart("disconnected");
        private void OnReconnecting(int attempt)
        {
            _reconnecting = true; _reconnectAttempt = attempt; _replaying = false;
            Battle.Hide(); _battleWait.SetActive(false);
            if (Prep != null) Prep.SyncServer(-1, _state != null && _state.ready, false);
            _reconnectOverlay.SetActive(true); _reconnectOverlay.transform.SetAsLastSibling();
            _reconnectMessage.text = Localization.Format("reconnecting", _reconnectAttempt);
        }
        private void OnRejoined()
        {
            _reconnecting = false; _reconnectOverlay.SetActive(false);
            _lastPlayedRound = -1; _lastBattleKey = null;
        }
        private void Update()
        {
            if (_session == null || _reconnecting) return;
            _warning.SetActive(!_session.DefsMatch);
            bool held = Tutorial.Running && _session is LocalMatchSession;
            if (_session is LocalMatchSession local) local.HoldPrep = held;
            if (_state?.phase == "Prep" && Prep != null && Prep.gameObject.activeSelf)
            {
                if (held) { Prep.SetDisplayedTime(-1); return; }
                float remaining = Mathf.Max(0, _prepDeadline - Time.unscaledTime);
                Prep.SetDisplayedTime(remaining);
                int seconds = Mathf.CeilToInt(remaining);
                if (seconds > 0 && seconds <= 5 && seconds != _lastTick) { _lastTick = seconds; Feel.Tick(); }
            }
        }
        private void ReturnToStart(string message)
        {
            DisconnectSession(); _state = null; _replaying = _reconnecting = false; Tutorial.Stop();
            _reconnectOverlay.SetActive(false);
            if (Prep != null) Prep.Hide();
            Battle.Hide(); Result.Hide(); Leaderboard.Hide(); Players.gameObject.SetActive(false); _hud.gameObject.SetActive(false);
            _warning.SetActive(false); _battleWait.SetActive(false); Menu.ShowStart(message);
        }
        private void DisconnectSession()
        {
            var old = _session; _session = null;
            if (old == null) return;
            Subscribe(old, false); old.Dispose();
        }
        private void OnDestroy()
        {
            if (_disposed) return;
            _disposed = true; DisconnectSession();
        }
    }
}
