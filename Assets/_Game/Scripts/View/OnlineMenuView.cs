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
        public event Action FindRequested;
        public event Action CancelRequested;
        public InputField NameInput { get; private set; }
        public InputField ServerInput { get; private set; }
        private GameObject _form;
        private PlayerTableView _seats;
        private Text _title;
        private Text _message;
        private Text _room;
        private Text _countdown;
        private Button _find;
        private Button _cancel;
        private string _titleKey = "online_title";
        private string _messageKey = "online_hint";
        private string _roomId;
        private float _lobbyDeadline;
        private bool _lobby;

        public static OnlineMenuView Create(RectTransform parent, UiSkin skin)
        {
            var bg = Ui.Image("OnlineMenu", parent, skin != null && skin.prepBackground != null ? Color.white : Ui.Accent, skin != null ? skin.prepBackground : null);
            bg.rectTransform.Stretch(); bg.preserveAspect = false;
            var v = bg.gameObject.AddComponent<OnlineMenuView>();
            var panel = Ui.Surface("MenuPanel", bg.transform, Ui.Paper);
            panel.rectTransform.Place(0.5f, 0.5f, new Vector2(0, -30), new Vector2(1160, 756));
            v._title = Ui.Text("MenuTitle", panel.transform, "", 48, Ui.Dark);
            v._title.rectTransform.Place(0.5f, 1, new Vector2(0, -38), new Vector2(1080, 84));
            Ui.Emphasize(v._title);
            v._message = Ui.Text("MenuMessage", panel.transform, "", 23, Ui.Muted);
            v._message.rectTransform.Place(0.5f, 1, new Vector2(0, -122), new Vector2(1060, 80));
            v._form = Ui.Rect("ConnectionForm", panel.transform).gameObject;
            ((RectTransform)v._form.transform).Stretch();
            var nameLabel = Ui.LocalizedText("NameCaption", v._form.transform, "player_name", 24, Ui.Dark, TextAnchor.MiddleLeft);
            nameLabel.rectTransform.Place(0.5f, 0.5f, new Vector2(-12, 130), new Vector2(880, 38));
            v.NameInput = Input("PlayerNameInput", v._form.transform, "player_name_hint", 16);
            ((RectTransform)v.NameInput.transform).Place(0.5f, 0.5f, new Vector2(0, 66), new Vector2(900, 74));
            var serverLabel = Ui.LocalizedText("ServerCaption", v._form.transform, "server_address", 24, Ui.Dark, TextAnchor.MiddleLeft);
            serverLabel.rectTransform.Place(0.5f, 0.5f, new Vector2(-12, -10), new Vector2(880, 38));
            v.ServerInput = Input("ServerInput", v._form.transform, "server_hint", 256);
            ((RectTransform)v.ServerInput.transform).Place(0.5f, 0.5f, new Vector2(0, -74), new Vector2(900, 74));
            v.NameInput.text = PlayerPrefs.GetString(NamePreference, "");
            v.ServerInput.text = PlayerPrefs.GetString(ServerPreference, OnlineSession.DefaultUrl);
            v._find = Ui.Button("FindMatch", v._form.transform, "", Ui.Accent, () => v.FindRequested?.Invoke(), skin != null ? skin.button : null);
            Ui.Localize(v._find, () => Localization.Get("find_match"));
            ((RectTransform)v._find.transform).Place(0.5f, 0, new Vector2(0, 54), new Vector2(400, 84));
            v._seats = PlayerTableView.Create(panel.rectTransform, true);
            ((RectTransform)v._seats.transform).Place(0.5f, 0.5f, new Vector2(0, 20), new Vector2(1000, 336));
            v._room = Ui.Text("RoomCode", panel.transform, "", 27, Ui.Dark);
            v._room.rectTransform.Place(0.5f, 0, new Vector2(0, 192), new Vector2(1000, 44));
            v._countdown = Ui.Text("LobbyCountdown", panel.transform, "", 24, Ui.Muted);
            v._countdown.rectTransform.Place(0.5f, 0, new Vector2(0, 142), new Vector2(1000, 40));
            v._cancel = Ui.Button("CancelMatch", panel.transform, "", Ui.Secondary, () => v.CancelRequested?.Invoke(), skin != null ? skin.button : null);
            Ui.Localize(v._cancel, () => Localization.Get("back"));
            ((RectTransform)v._cancel.transform).Place(0.5f, 0, new Vector2(0, 46), new Vector2(340, 78));
            v.ShowStart();
            return v;
        }

        private static InputField Input(string name, Transform parent, string placeholder, int limit)
        {
            var surface = Ui.Surface(name, parent, Color.white);
            var field = surface.gameObject.AddComponent<InputField>();
            field.characterLimit = limit;
            field.lineType = InputField.LineType.SingleLine;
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
            _form.SetActive(true); _seats.gameObject.SetActive(false); _room.gameObject.SetActive(false); _countdown.gameObject.SetActive(false); _cancel.gameObject.SetActive(false);
            SetBusy(false); RefreshLanguage();
        }
        public void SetBusy(bool busy)
        {
            _find.interactable = !busy; NameInput.interactable = !busy; ServerInput.interactable = !busy;
            _cancel.gameObject.SetActive(busy);
            if (busy) { _find.gameObject.SetActive(false); _messageKey = "connecting"; }
            else _find.gameObject.SetActive(true);
            RefreshLanguage();
        }
        public void ShowLobby(LobbyDto lobby, string selfId)
        {
            gameObject.SetActive(true); _form.SetActive(false); _seats.gameObject.SetActive(true); _room.gameObject.SetActive(true); _countdown.gameObject.SetActive(true); _cancel.gameObject.SetActive(true);
            _lobby = true; _roomId = lobby.roomId; _lobbyDeadline = Time.unscaledTime + Mathf.Max(0, lobby.startsIn);
            _titleKey = "lobby_title"; _messageKey = "lobby_hint";
            _seats.SetPlayers(lobby.players, selfId); RefreshLanguage();
        }
        public void ShowWaiting(bool eliminated)
        {
            gameObject.SetActive(true); _form.SetActive(false); _seats.gameObject.SetActive(false); _room.gameObject.SetActive(false); _countdown.gameObject.SetActive(false); _cancel.gameObject.SetActive(true);
            _lobby = false; _titleKey = eliminated ? "eliminated_title" : "waiting_title"; _messageKey = eliminated ? "eliminated_hint" : "waiting_hint";
            RefreshLanguage();
        }
        public void Hide() => gameObject.SetActive(false);
        private void Update() { if (_lobby) _countdown.text = Localization.Format("lobby_countdown", Mathf.CeilToInt(Mathf.Max(0, _lobbyDeadline - Time.unscaledTime))); }
        private void OnEnable() => Localization.Changed += RefreshLanguage;
        private void OnDisable() => Localization.Changed -= RefreshLanguage;
        private void RefreshLanguage()
        {
            if (_title == null) return;
            _title.text = Localization.Get(_titleKey); _message.text = Localization.Get(_messageKey);
            if (_room != null) _room.text = Localization.Format("room_code", _roomId ?? "");
            if (_lobby) _countdown.text = Localization.Format("lobby_countdown", Mathf.CeilToInt(Mathf.Max(0, _lobbyDeadline - Time.unscaledTime)));
        }
    }
}
