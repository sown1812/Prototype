using Game.Net;
using UnityEngine;
using UnityEngine.UI;

namespace Game.View
{
    /// <summary>Server-provided names, stats and flags; no ranking or game rules are calculated here.</summary>
    public sealed class PlayerTableView : MonoBehaviour
    {
        public event System.Action<string> SpectateRequested;
        private readonly Button[] _watch = new Button[4];
        private readonly Text[] _names = new Text[4];
        private readonly Text[] _stats = new Text[4];
        private readonly Text[] _status = new Text[4];
        private readonly Image[] _cards = new Image[4];
        private readonly Text[] _avatars = new Text[4];
        private PlayerSummaryDto[] _players;
        private string _selfId;
        private bool _ranking;
        private bool _canSpectate;

        public static PlayerTableView Create(RectTransform parent, bool vertical = false)
        {
            var root = Ui.Rect(vertical ? "Standings" : "Players", parent);
            // Compact (phone) strip spans the safe width right under the shorter HUD.
            // Portrait: 2×2 grid under the settings row (four cards would be too narrow for names).
            bool grid = !vertical && ScreenLayout.Portrait;
            bool strip = !vertical && (ScreenLayout.Compact || grid);
            if (grid)
            {
                root.anchorMin = new Vector2(0, 1);
                root.anchorMax = Vector2.one;
                root.pivot = new Vector2(0.5f, 1);
                root.sizeDelta = new Vector2(-16, 120);
                root.anchoredPosition = new Vector2(0, -156);
            }
            else if (strip)
            {
                root.anchorMin = new Vector2(0, 1);
                root.anchorMax = Vector2.one;
                root.pivot = new Vector2(0.5f, 1);
                root.sizeDelta = new Vector2(-16, 56);
                root.anchoredPosition = new Vector2(0, -86);
            }
            else root.Place(0.5f, 1, new Vector2(0, -160), new Vector2(vertical ? 1000 : 1856, vertical ? 336 : 68));
            var view = root.gameObject.AddComponent<PlayerTableView>();
            for (int i = 0; i < 4; i++)
            {
                var card = Ui.WoodSurface("Player" + i, root);
                Ui.Elevate(card, 3f);
                if (grid)
                {
                    int col = i % 2, row = i / 2;
                    card.rectTransform.anchorMin = new Vector2(col / 2f, row == 0 ? 0.5f : 0);
                    card.rectTransform.anchorMax = new Vector2((col + 1) / 2f, row == 0 ? 1 : 0.5f);
                    card.rectTransform.offsetMin = new Vector2(col == 0 ? 0 : 5, row == 0 ? 4 : 0);
                    card.rectTransform.offsetMax = new Vector2(col == 0 ? -5 : 0, row == 0 ? 0 : -4);
                }
                else if (strip)
                {
                    card.rectTransform.anchorMin = new Vector2(i / 4f, 0);
                    card.rectTransform.anchorMax = new Vector2((i + 1) / 4f, 1);
                    card.rectTransform.offsetMin = new Vector2(i == 0 ? 0 : 6, 0);
                    card.rectTransform.offsetMax = new Vector2(i == 3 ? 0 : -6, 0);
                }
                else card.rectTransform.Place(0, 1, new Vector2(vertical ? 0 : i * 468, vertical ? -i * 84 : 0), new Vector2(vertical ? 1000 : 452, 68));
                view._cards[i] = card;
                if (vertical)
                {
                    var avatar = Ui.Surface("Avatar", card.transform, Ui.WoodRaised);
                    avatar.rectTransform.Place(0, 0.5f, new Vector2(14, 0), new Vector2(42, 42));
                    avatar.raycastTarget = false;
                    view._avatars[i] = Ui.Text("Initial", avatar.transform, "", 22, Ui.Gold);
                    view._avatars[i].rectTransform.Stretch();
                    Ui.Emphasize(view._avatars[i]);
                }
                int seat = i;
                view._watch[i] = card.gameObject.AddComponent<Button>();
                view._watch[i].targetGraphic = card;
                // A player card remains readable when spectating is unavailable.
                var colors = view._watch[i].colors;
                colors.disabledColor = Color.white;
                colors.selectedColor = Color.white;
                view._watch[i].colors = colors;
                view._watch[i].onClick.AddListener(() => view.Watch(seat));
                view._names[i] = Ui.Text("PlayerName", card.transform, "", 22, Ui.OnWood, TextAnchor.MiddleLeft);
                if (strip)
                {
                    view._names[i].rectTransform.anchorMin = new Vector2(0, 1);
                    view._names[i].rectTransform.anchorMax = Vector2.one;
                    view._names[i].rectTransform.pivot = new Vector2(0, 1);
                    view._names[i].rectTransform.offsetMin = new Vector2(12, -30);
                    view._names[i].rectTransform.offsetMax = new Vector2(-180, -2);
                }
                else view._names[i].rectTransform.Place(0, 1, new Vector2(vertical ? 70 : 16, -4), new Vector2(vertical ? 670 : 262, 30));
                view._names[i].resizeTextForBestFit = true;
                view._names[i].verticalOverflow = VerticalWrapMode.Truncate; // Best Fit chỉ co chữ khi bị cắt
                view._names[i].resizeTextMinSize = 16;
                view._names[i].resizeTextMaxSize = 22;
                Ui.Emphasize(view._names[i]);
                view._stats[i] = Ui.Text("PlayerStats", card.transform, "", 18, Ui.Gold, TextAnchor.MiddleRight);
                view._stats[i].rectTransform.Place(1, 1, new Vector2(strip ? -12 : -16, strip ? -2 : -4), new Vector2(strip ? 168 : 164, 30));
                view._status[i] = Ui.Text("PlayerStatus", card.transform, "", 16, Ui.OnWoodMuted, TextAnchor.MiddleLeft);
                if (strip)
                {
                    view._status[i].rectTransform.anchorMin = Vector2.zero;
                    view._status[i].rectTransform.anchorMax = new Vector2(1, 0);
                    view._status[i].rectTransform.pivot = Vector2.zero;
                    view._status[i].rectTransform.offsetMin = new Vector2(12, 2);
                    view._status[i].rectTransform.offsetMax = new Vector2(-12, 26);
                }
                else view._status[i].rectTransform.Place(0, 0, new Vector2(vertical ? 70 : 16, 4), new Vector2(vertical ? 914 : 420, 26));
            }
            view.Refresh();
            return view;
        }

        public void SetPlayers(PlayerSummaryDto[] players, string selfId, bool ranking = false, bool canSpectate = false)
        {
            _players = players;
            _selfId = selfId;
            _ranking = ranking;
            _canSpectate = canSpectate;
            Refresh();
        }

        private void OnEnable() => Localization.Changed += Refresh;
        private void OnDisable() => Localization.Changed -= Refresh;
        private void Watch(int seat)
        {
            var player = _players != null && seat < _players.Length ? _players[seat] : null;
            if (!_canSpectate || _ranking || player == null || player.eliminated || player.id == _selfId) return;
            Feel.Click();
            SpectateRequested?.Invoke(player.id);
        }
        private void Refresh()
        {
            if (_names[0] == null) return;
            for (int i = 0; i < 4; i++)
            {
                var player = _players != null && i < _players.Length ? _players[i] : null;
                bool self = player != null && player.id == _selfId;
                bool watch = _canSpectate && !_ranking && player != null && !player.eliminated && !self;
                _watch[i].interactable = watch;
                _cards[i].raycastTarget = watch;
                _cards[i].color = self ? Ui.WoodRaised : Ui.Wood;
                if (_avatars[i] != null)
                    _avatars[i].text = _ranking && player != null && player.placement > 0 ? "#" + player.placement
                        : player != null && !string.IsNullOrEmpty(player.name) ? player.name.Substring(0, 1).ToUpperInvariant() : (i + 1).ToString();
                Ui.Focus(_cards[i], self);
                _cards[i].GetComponent<Outline>().effectColor = Ui.Gold;
                _status[i].color = player != null && (player.eliminated || !player.connected && !player.isBot) ? new Color(1f, 0.57f, 0.46f)
                    : player != null && player.ready ? new Color(0.66f, 0.90f, 0.62f) : Ui.OnWoodMuted;
                _names[i].text = player == null ? Localization.Get("seat_empty") :
                    (_ranking && player.placement > 0 && _avatars[i] == null ? "#" + player.placement + "  " : "") + player.name + (self ? " · " + Localization.Get("self_short") : "");
                _stats[i].text = player == null ? "" : Localization.Format("player_stats", player.hp, player.wins);
                if (player == null) { _status[i].text = Localization.Get("seat_waiting"); continue; }
                var flags = new System.Collections.Generic.List<string>();
                if (player.isBot) flags.Add(Localization.Get("bot"));
                if (player.eliminated) flags.Add(Localization.Get("eliminated"));
                else if (_ranking) flags.Add(Localization.Get("finished"));
                else if (player.ready) flags.Add(Localization.Get("ready"));
                else flags.Add(Localization.Get("playing"));
                if (!player.connected && !player.isBot) flags.Add(Localization.Get("connection_lost"));
                if (watch) flags.Add(Localization.Get("watch_player"));
                _status[i].text = string.Join(" · ", flags);
            }
        }
    }
}
