using System;
using Game.Data;
using Game.Net;
using Game.Online;
using UnityEngine;
using UnityEngine.UI;

namespace Game.View
{
    public sealed class OnlineMenuView : MonoBehaviour
    {
        public const string NamePreference = "Game.PlayerName";
        public const string ServerPreference = "Game.ServerUrl";
        public event Action BotsRequested;
        public event Action FindRequested;
        public event Action CreateRequested;
        public event Action JoinRequested;
        public event Action StartRequested;
        public event Action CancelRequested;
        public event Action LeaderboardRequested;
        public event Action HelpRequested;
        public InputField NameInput { get; private set; }
        public InputField ServerInput { get; private set; }
        public InputField RoomInput { get; private set; }
        private GameObject _form;
        private PlayerTableView _seats;
        private Text _title;
        private Text _message;
        private Text _room;
        private Text _countdown;
        private Image _panel, _messageSurface;
        private GameObject _activity;
        private Text _activityHint, _copyFeedback;
        private float _copyTime;
        private Button _bots;
        private Button _find;
        private Button _create;
        private Button _ranking;
        private Button _join;
        private Button _start;
        private Button _copy;
        private Button _cancel;
        private string _titleKey = "online_title";
        private string _messageKey = "online_hint";
        private string _roomId;
        private float _lobbyDeadline;
        private bool _lobby;
        private bool _waitingForHost;
        private int _lastTick = -1;

        public static OnlineMenuView Create(RectTransform parent, UiSkin skin)
        {
            var bg = Ui.Background("OnlineMenu", parent, skin != null ? skin.prepBackground : null, Ui.Accent);
            // The screen owns the input block; decorative scenery does not intercept card input.
            bg.raycastTarget = true;
            FullBleed.Apply(bg.rectTransform);
            var v = bg.gameObject.AddComponent<OnlineMenuView>();
            var shade = Ui.Image("MenuShade", bg.transform, new Color(0.04f, 0.12f, 0.12f, 0.32f));
            shade.rectTransform.Stretch();
            shade.raycastTarget = false;
            var panel = Ui.Surface("MenuPanel", bg.transform, Ui.Paper);
            v._panel = panel;
            Ui.Elevate(panel, 8f);
            panel.rectTransform.Place(0.5f, 0.5f, new Vector2(0, ScreenLayout.Compact ? -36 : -30), new Vector2(1160, 820));
            FitInParent.Apply(panel.rectTransform);
            v._title = Ui.Text("MenuTitle", panel.transform, "", 48, Ui.Dark);
            v._title.rectTransform.Place(0.5f, 1, new Vector2(0, -38), new Vector2(1080, 84));
            Ui.Emphasize(v._title);
            var genre = Ui.LocalizedText("ArenaCaption", panel.transform, "arena_caption", 15, Ui.Accent);
            genre.rectTransform.Place(0.5f, 1, new Vector2(0, -12), new Vector2(1060, 28));
            Ui.Emphasize(genre);
            v._messageSurface = Ui.Surface("MessageSurface", panel.transform, Color.clear);
            v._messageSurface.rectTransform.Place(0.5f, 1, new Vector2(0, -122), new Vector2(1060, 80));
            v._messageSurface.raycastTarget = false;
            v._message = Ui.Text("MenuMessage", panel.transform, "", 23, Ui.Muted);
            v._message.rectTransform.Place(0.5f, 1, new Vector2(0, -122), new Vector2(1060, 80));
            v._form = Ui.Rect("ConnectionForm", panel.transform).gameObject;
            ((RectTransform)v._form.transform).Stretch();
            var nameLabel = Ui.LocalizedText("NameCaption", v._form.transform, "player_name", 24, Ui.Dark, TextAnchor.MiddleLeft);
            nameLabel.rectTransform.Place(0.5f, 0.5f, new Vector2(-12, 158), new Vector2(880, 38));
            v.NameInput = Input("PlayerNameInput", v._form.transform, "player_name_hint", 16);
            ((RectTransform)v.NameInput.transform).Place(0.5f, 0.5f, new Vector2(0, 98), new Vector2(900, 64));
            var serverLabel = Ui.LocalizedText("ServerCaption", v._form.transform, "server_address", 24, Ui.Dark, TextAnchor.MiddleLeft);
            serverLabel.rectTransform.Place(0.5f, 0.5f, new Vector2(-12, 34), new Vector2(880, 38));
            v.ServerInput = Input("ServerInput", v._form.transform, "server_hint", 256);
            ((RectTransform)v.ServerInput.transform).Place(0.5f, 0.5f, new Vector2(0, -26), new Vector2(900, 64));
            v.NameInput.text = PlayerPrefs.GetString(NamePreference, "");
            v.ServerInput.text = PlayerPrefs.GetString(ServerPreference, OnlineSession.DefaultUrl);
            // Hai chế độ song song: chơi với máy (không cần server) và các lựa chọn online.
            v._bots = Ui.Button("PlayBots", v._form.transform, "", Ui.Accent, () => v.BotsRequested?.Invoke(), skin != null ? skin.button : null);
            Ui.Localize(v._bots, () => Localization.Get("play_bots"));
            ((RectTransform)v._bots.transform).Place(0.5f, 0.5f, new Vector2(-378, -132), new Vector2(240, 76));
            v._find = Ui.Button("FindMatch", v._form.transform, "", Ui.Accent, () => v.FindRequested?.Invoke(), skin != null ? skin.button : null);
            Ui.Localize(v._find, () => Localization.Get("find_match"));
            ((RectTransform)v._find.transform).Place(0.5f, 0.5f, new Vector2(-126, -132), new Vector2(240, 76));
            v._create = Ui.Button("CreateRoom", v._form.transform, "", Ui.Secondary, () => v.CreateRequested?.Invoke(), skin != null ? skin.button : null);
            Ui.Localize(v._create, () => Localization.Get("create_room"));
            ((RectTransform)v._create.transform).Place(0.5f, 0.5f, new Vector2(126, -132), new Vector2(240, 76));
            v._ranking = Ui.Button("OpenLeaderboard", v._form.transform, "", Ui.Secondary, () => v.LeaderboardRequested?.Invoke(), skin != null ? skin.button : null);
            Ui.Localize(v._ranking, () => Localization.Get("leaderboard"));
            ((RectTransform)v._ranking.transform).Place(0.5f, 0.5f, new Vector2(378, -132), new Vector2(240, 76));
            var codeLabel = Ui.LocalizedText("RoomCaption", v._form.transform, "join_code", 24, Ui.Dark, TextAnchor.MiddleLeft);
            codeLabel.rectTransform.Place(0.5f, 0.5f, new Vector2(-12, -220), new Vector2(880, 38));
            v.RoomInput = Input("RoomInput", v._form.transform, "room_hint", 6);
            ((RectTransform)v.RoomInput.transform).Place(0.5f, 0.5f, new Vector2(-150, -282), new Vector2(600, 64));
            v._join = Ui.Button("JoinRoom", v._form.transform, "", Ui.Accent, () => v.JoinRequested?.Invoke(), skin != null ? skin.button : null);
            Ui.Localize(v._join, () => Localization.Get("join_room"));
            ((RectTransform)v._join.transform).Place(0.5f, 0.5f, new Vector2(310, -282), new Vector2(280, 64));
            var help = Ui.Button("HowToPlay", v._form.transform, "", Ui.Secondary, () => v.HelpRequested?.Invoke(), skin != null ? skin.button : null);
            Ui.Localize(help, () => Localization.Get("how_to_play"));
            ((RectTransform)help.transform).Place(0.5f, 0, new Vector2(0, 18), new Vector2(200, 52));
            var activity = Ui.Rect("MenuActivity", panel.transform).Place(0.5f, 0.5f, Vector2.zero, new Vector2(880, 240));
            v._activity = activity.gameObject;
            var emblem = Ui.Surface("WaitingEmblem", activity, new Color(0.88f, 0.94f, 0.87f));
            emblem.rectTransform.Place(0.5f, 0.5f, new Vector2(0, 64), new Vector2(88, 88));
            emblem.raycastTarget = false;
            var waitingIcon = Ui.Image("WaitingIcon", emblem.transform, Color.white, skin != null ? skin.iconTimer : null);
            waitingIcon.rectTransform.Place(0.5f, 0.5f, Vector2.zero, new Vector2(58, 58));
            waitingIcon.raycastTarget = false;
            var dots = BusyIndicator.Create(activity);
            ((RectTransform)dots.transform).Place(0.5f, 0.5f, new Vector2(0, -8), new Vector2(100, 28));
            v._activityHint = Ui.LocalizedText("WaitingHint", activity, "waiting_safely", 22, Ui.Muted);
            v._activityHint.rectTransform.Place(0.5f, 0.5f, new Vector2(0, -84), new Vector2(840, 64));
            v._seats = PlayerTableView.Create(panel.rectTransform, true);
            ((RectTransform)v._seats.transform).Place(0.5f, 0.5f, new Vector2(0, 20), new Vector2(1000, 336));
            v._room = Ui.Text("RoomCode", panel.transform, "", 36, Ui.Dark);
            v._room.rectTransform.Place(0.5f, 0, new Vector2(-125, 204), new Vector2(730, 52));
            Ui.Emphasize(v._room);
            v._copy = Ui.Button("CopyRoom", panel.transform, "", Ui.Secondary, v.CopyCode, skin != null ? skin.button : null);
            Ui.Localize(v._copy, () => Localization.Get("copy_code"));
            ((RectTransform)v._copy.transform).Place(0.5f, 0, new Vector2(375, 204), new Vector2(240, 52));
            v._copyFeedback = Ui.Text("CopyFeedback", panel.transform, "", 17, Ui.Accent);
            v._copyFeedback.rectTransform.Place(0.5f, 0, new Vector2(375, 170), new Vector2(240, 30));
            LocalizedLabel.Bind(v._copyFeedback, () => v._copyTime > 0 ? Localization.Get("code_copied") : "");
            v._countdown = Ui.Text("LobbyCountdown", panel.transform, "", 24, Ui.Muted);
            v._countdown.rectTransform.Place(0.5f, 0, new Vector2(0, 142), new Vector2(1000, 40));
            v._cancel = Ui.Button("CancelMatch", panel.transform, "", Ui.Secondary, () => v.CancelRequested?.Invoke(), skin != null ? skin.button : null);
            Ui.Localize(v._cancel, () => Localization.Get("back"));
            ((RectTransform)v._cancel.transform).Place(0.5f, 0, new Vector2(-195, 46), new Vector2(340, 78));
            v._start = Ui.Button("StartRoom", panel.transform, "", Ui.Accent, () => v.StartRequested?.Invoke(), skin != null ? skin.button : null);
            Ui.Localize(v._start, () => Localization.Get("start_room"));
            ((RectTransform)v._start.transform).Place(0.5f, 0, new Vector2(195, 46), new Vector2(340, 78));
            v.ShowStart();
            return v;
        }

        private static InputField Input(string name, Transform parent, string placeholder, int limit)
        {
            var surface = Ui.Surface(name, parent, Color.white);
            var edge = surface.gameObject.AddComponent<Outline>();
            edge.effectColor = new Color(0.65f, 0.73f, 0.69f, 0.5f);
            edge.effectDistance = new Vector2(1, -1);
            var field = surface.gameObject.AddComponent<InputField>();
            field.characterLimit = limit;
            field.lineType = InputField.LineType.SingleLine;
            field.caretColor = Ui.Accent;
            field.selectionColor = new Color(0.55f, 0.80f, 0.67f, 0.45f);
            surface.gameObject.AddComponent<RectMask2D>();
            field.textComponent = Ui.Text("InputText", surface.transform, "", 26, Ui.Dark, TextAnchor.MiddleLeft);
            field.textComponent.rectTransform.Stretch();
            field.textComponent.rectTransform.offsetMin = new Vector2(20, 10);
            field.textComponent.rectTransform.offsetMax = new Vector2(-20, -10);
            var hint = Ui.LocalizedText("Placeholder", surface.transform, placeholder, 23, Ui.Muted, TextAnchor.MiddleLeft);
            hint.rectTransform.Stretch(); hint.rectTransform.offsetMin = new Vector2(20, 10); hint.rectTransform.offsetMax = new Vector2(-20, -10);
            field.placeholder = hint;
            field.targetGraphic = surface;
            return field;
        }

        public void ShowStart(string messageKey = "online_hint")
        {
            gameObject.SetActive(true);
            _lobby = false; _titleKey = "online_title"; _messageKey = messageKey;
            _panel.rectTransform.Place(0.5f, 0.5f, new Vector2(0, ScreenLayout.Compact ? -36 : -30), new Vector2(1160, 820));
            ((RectTransform)_activity.transform).anchoredPosition = Vector2.zero;
            _copyTime = 0; _copyFeedback.text = "";
            _form.SetActive(true); _seats.gameObject.SetActive(false); _room.gameObject.SetActive(false); _countdown.gameObject.SetActive(false); _cancel.gameObject.SetActive(false); _copy.gameObject.SetActive(false); _start.gameObject.SetActive(false);
            SetBusy(false); RefreshLanguage();
        }
        public void SetBusy(bool busy)
        {
            _form.SetActive(!busy);
            _activity.SetActive(busy);
            _activityHint.gameObject.SetActive(busy);
            ((RectTransform)_cancel.transform).anchoredPosition = new Vector2(0, 46);
            _bots.interactable = !busy; _find.interactable = !busy; _create.interactable = !busy; _join.interactable = !busy; _ranking.interactable = !busy;
            NameInput.interactable = !busy; ServerInput.interactable = !busy; RoomInput.interactable = !busy;
            _cancel.gameObject.SetActive(busy);
            _bots.gameObject.SetActive(!busy); _find.gameObject.SetActive(!busy); _create.gameObject.SetActive(!busy); _join.gameObject.SetActive(!busy); _ranking.gameObject.SetActive(!busy);
            if (busy) _messageKey = "connecting";
            RefreshLanguage();
        }
        public void ShowLobby(LobbyDto lobby, string selfId, bool isHost = false)
        {
            bool newRoom = !_lobby || _roomId != lobby.roomId;
            _panel.rectTransform.Place(0.5f, 0.5f, new Vector2(0, ScreenLayout.Compact ? -36 : -30), new Vector2(1160, 820));
            _activity.SetActive(false);
            gameObject.SetActive(true); _form.SetActive(false); _seats.gameObject.SetActive(true); _room.gameObject.SetActive(true); _countdown.gameObject.SetActive(true); _cancel.gameObject.SetActive(true);
            _lobby = true; _roomId = lobby.roomId; _lobbyDeadline = Time.unscaledTime + Mathf.Max(0, lobby.startsIn);
            _waitingForHost = lobby.startsIn < 0;
            if (newRoom) _lastTick = -1;
            _copy.gameObject.SetActive(lobby.isPrivate); _start.gameObject.SetActive(lobby.isPrivate && isHost);
            ((RectTransform)_cancel.transform).anchoredPosition = new Vector2(lobby.isPrivate && isHost ? -195 : 0, 46);
            _titleKey = "lobby_title"; _messageKey = lobby.isPrivate ? "private_lobby_hint" : "lobby_hint";
            _seats.SetPlayers(lobby.players, selfId); RefreshLanguage();
        }
        public void ShowWaiting(bool eliminated)
        {
            gameObject.SetActive(true); _form.SetActive(false); _seats.gameObject.SetActive(false); _room.gameObject.SetActive(false); _countdown.gameObject.SetActive(false); _cancel.gameObject.SetActive(true);
            _copy.gameObject.SetActive(false); _start.gameObject.SetActive(false);
            _panel.rectTransform.Place(0.5f, 0.5f, new Vector2(0, ScreenLayout.Compact ? -36 : -8), new Vector2(1160, 580));
            _activity.SetActive(true); _activityHint.gameObject.SetActive(false);
            ((RectTransform)_activity.transform).anchoredPosition = new Vector2(0, -36);
            ((RectTransform)_cancel.transform).anchoredPosition = new Vector2(0, 46);
            _lobby = false; _titleKey = eliminated ? "eliminated_title" : "waiting_title"; _messageKey = eliminated ? "eliminated_hint" : "waiting_hint";
            RefreshLanguage();
        }
        public void Hide() => gameObject.SetActive(false);
        private void Update()
        {
            if (_copyTime > 0) { _copyTime -= Time.unscaledDeltaTime; if (_copyTime <= 0) _copyFeedback.text = ""; }
            if (!_lobby) return;
            RefreshCountdown();
            int seconds = Mathf.CeilToInt(Mathf.Max(0, _lobbyDeadline - Time.unscaledTime));
            if (!_waitingForHost && seconds > 0 && seconds <= 5 && seconds != _lastTick) { _lastTick = seconds; Feel.Tick(); }
        }
        private void RefreshCountdown() => _countdown.text = _waitingForHost ? Localization.Get("waiting_host") : Localization.Format("lobby_countdown", Mathf.CeilToInt(Mathf.Max(0, _lobbyDeadline - Time.unscaledTime)));
        private void OnEnable() => Localization.Changed += RefreshLanguage;
        private void OnDisable() => Localization.Changed -= RefreshLanguage;
        private void RefreshLanguage()
        {
            if (_title == null) return;
            _title.text = Localization.Get(_titleKey); _message.text = Localization.Get(_messageKey);
            bool error = _messageKey == "invalid_server" || _messageKey == "invalid_room" || _messageKey == "connect_failed"
                || _messageKey == "server_error" || _messageKey == "disconnected";
            _message.color = error ? new Color(0.66f, 0.23f, 0.24f) : Ui.Muted;
            _messageSurface.color = error ? new Color(0.98f, 0.89f, 0.86f) : Color.clear;
            if (_room != null) _room.text = Localization.Format("room_code", _roomId ?? "");
            if (_lobby) RefreshCountdown();
        }
        private void CopyCode()
        {
            GUIUtility.systemCopyBuffer = _roomId ?? "";
            _copyTime = 2;
            _copyFeedback.text = Localization.Get("code_copied");
        }
    }
}
