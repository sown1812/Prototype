using Game.Net;
using UnityEngine;
using UnityEngine.UI;

namespace Game.View
{
    /// <summary>Server-provided names, stats and flags; no ranking or game rules are calculated here.</summary>
    public sealed class PlayerTableView : MonoBehaviour
    {
        private readonly Text[] _names = new Text[4];
        private readonly Text[] _stats = new Text[4];
        private readonly Text[] _status = new Text[4];
        private readonly Image[] _cards = new Image[4];
        private PlayerSummaryDto[] _players;
        private string _selfId;
        private bool _ranking;

        public static PlayerTableView Create(RectTransform parent, bool vertical = false)
        {
            var root = Ui.Rect(vertical ? "Standings" : "Players", parent);
            root.Place(0.5f, 1, new Vector2(0, -160), new Vector2(vertical ? 1000 : 1856, vertical ? 336 : 68));
            var view = root.gameObject.AddComponent<PlayerTableView>();
            for (int i = 0; i < 4; i++)
            {
                var card = Ui.Surface("Player" + i, root, Ui.Paper);
                card.rectTransform.Place(0, 1, new Vector2(vertical ? 0 : i * 468, vertical ? -i * 84 : 0), new Vector2(vertical ? 1000 : 452, 68));
                view._cards[i] = card;
                view._names[i] = Ui.Text("PlayerName", card.transform, "", 22, Ui.Dark, TextAnchor.MiddleLeft);
                view._names[i].rectTransform.Place(0, 1, new Vector2(16, -4), new Vector2(vertical ? 730 : 262, 30));
                view._names[i].resizeTextForBestFit = true;
                view._names[i].resizeTextMinSize = 16;
                view._names[i].resizeTextMaxSize = 22;
                Ui.Emphasize(view._names[i]);
                view._stats[i] = Ui.Text("PlayerStats", card.transform, "", 18, Ui.Dark, TextAnchor.MiddleRight);
                view._stats[i].rectTransform.Place(1, 1, new Vector2(-16, -4), new Vector2(164, 30));
                view._status[i] = Ui.Text("PlayerStatus", card.transform, "", 16, Ui.Muted, TextAnchor.MiddleLeft);
                view._status[i].rectTransform.Place(0, 0, new Vector2(16, 4), new Vector2(vertical ? 968 : 420, 26));
            }
            view.Refresh();
            return view;
        }

        public void SetPlayers(PlayerSummaryDto[] players, string selfId, bool ranking = false)
        {
            _players = players;
            _selfId = selfId;
            _ranking = ranking;
            Refresh();
        }

        private void OnEnable() => Localization.Changed += Refresh;
        private void OnDisable() => Localization.Changed -= Refresh;
        private void Refresh()
        {
            if (_names[0] == null) return;
            for (int i = 0; i < 4; i++)
            {
                var player = _players != null && i < _players.Length ? _players[i] : null;
                bool self = player != null && player.id == _selfId;
                _cards[i].color = self ? new Color(0.82f, 0.94f, 0.87f) : Ui.Paper;
                _names[i].text = player == null ? Localization.Get("seat_empty") :
                    (_ranking && player.placement > 0 ? "#" + player.placement + "  " : "") + player.name + (self ? " · " + Localization.Get("self_short") : "");
                _stats[i].text = player == null ? "" : Localization.Format("player_stats", player.hp, player.wins);
                if (player == null) { _status[i].text = Localization.Get("seat_waiting"); continue; }
                var flags = new System.Collections.Generic.List<string>();
                if (player.isBot) flags.Add(Localization.Get("bot"));
                if (player.eliminated) flags.Add(Localization.Get("eliminated"));
                else if (player.ready) flags.Add(Localization.Get("ready"));
                else flags.Add(Localization.Get("playing"));
                if (!player.connected && !player.isBot) flags.Add(Localization.Get("connection_lost"));
                _status[i].text = string.Join(" · ", flags);
            }
        }
    }
}
