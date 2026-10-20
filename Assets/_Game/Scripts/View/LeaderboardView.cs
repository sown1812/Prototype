using System;
using Game.Data;
using Game.Net;
using UnityEngine;
using UnityEngine.UI;

namespace Game.View
{
    public sealed class LeaderboardView : MonoBehaviour
    {
        public const int Rows = 10;
        public const int RecentRows = 4;
        public event Action BackRequested;
        public event Action RetryRequested;
        public event Action FindRequested;
        private Text _profile, _profileName, _stats, _message, _recentEmpty;
        private Image _profileBadge;
        private BusyIndicator _busy;
        private GameObject _columns;
        private Button _retry, _back, _play;
        private readonly Image[] _cards = new Image[Rows];
        private readonly Text[] _rows = new Text[Rows];
        private readonly Text[] _places = new Text[Rows];
        private readonly Text[] _ratings = new Text[Rows];
        private readonly Text[] _tiers = new Text[Rows];
        private readonly Text[] _games = new Text[Rows];
        private readonly Image[] _recentCards = new Image[RecentRows];
        private readonly Text[] _recent = new Text[RecentRows];
        private ProfileDto _profileDto;
        private LeaderboardEntryDto[] _entries;
        private string _error;
        private float _deadline;

        public static LeaderboardView Create(RectTransform parent, UiSkin skin)
        {
            var dim = Ui.Image("Leaderboard", parent, new Color(0.04f, 0.10f, 0.12f, 0.82f));
            dim.rectTransform.Stretch();
            FullBleed.Apply(dim.rectTransform);
            var v = dim.gameObject.AddComponent<LeaderboardView>();
            var panel = Ui.ParchmentPanel("Panel", dim.transform);
            Ui.Elevate(panel, 8);
            panel.rectTransform.Place(0.5f, 0.5f, new Vector2(0, ScreenLayout.Compact ? -36 : -28), new Vector2(1380, 864));
            FitInParent.Apply(panel.rectTransform);
            var title = Ui.LocalizedText("Title", panel.transform, "leaderboard_title", 42, Ui.Dark);
            title.rectTransform.Place(0.5f, 1, new Vector2(0, -22), new Vector2(1280, 64));
            Ui.Emphasize(title);
            var subtitle = Ui.LocalizedText("RankingHint", panel.transform, "ranked_only", 20, Ui.Muted);
            subtitle.rectTransform.Place(0.5f, 1, new Vector2(0, -88), new Vector2(1240, 34));
            var profile = Ui.Surface("ProfileCard", panel.transform, new Color(0.87f, 0.94f, 0.89f));
            profile.rectTransform.Place(0.5f, 1, new Vector2(0, -134), new Vector2(1300, 118));
            profile.raycastTarget = false;
            v._profileBadge = Ui.Surface("RankBadge", profile.transform, Ui.Accent);
            v._profileBadge.rectTransform.Place(0, 0.5f, new Vector2(22, 0), new Vector2(76, 76));
            v._profileBadge.raycastTarget = false;
            if (skin != null && skin.iconTrophy != null)
            {
                var trophy = Ui.Image("RankIcon", v._profileBadge.transform, Color.white, skin.iconTrophy);
                trophy.rectTransform.Place(0.5f, 0.5f, Vector2.zero, new Vector2(52, 52));
                trophy.raycastTarget = false;
            }
            v._profileName = Ui.Text("ProfileName", profile.transform, "", 18, Ui.Muted, TextAnchor.MiddleLeft);
            v._profileName.rectTransform.Place(0, 1, new Vector2(120, -10), new Vector2(1130, 28));
            v._profile = Ui.Text("Profile", profile.transform, "", 27, Ui.Dark, TextAnchor.MiddleLeft);
            v._profile.rectTransform.Place(0, 1, new Vector2(120, -38), new Vector2(1130, 42));
            Ui.Emphasize(v._profile);
            v._stats = Ui.Text("ProfileStats", profile.transform, "", 20, Ui.Muted, TextAnchor.MiddleLeft);
            v._stats.rectTransform.Place(0, 1, new Vector2(120, -82), new Vector2(1130, 30));
            var table = Ui.Surface("RankingTable", panel.transform, Color.white);
            table.raycastTarget = false;
            table.rectTransform.Place(0, 1, new Vector2(40, -268), new Vector2(832, 482));
            var tableTitle = Ui.LocalizedText("RankingListTitle", table.transform, "ranking_list", 24, Ui.Dark, TextAnchor.MiddleLeft);
            tableTitle.rectTransform.Place(0, 1, new Vector2(18, -10), new Vector2(780, 36));
            Ui.Emphasize(tableTitle);
            var columns = Ui.Rect("TableColumns", table.transform);
            columns.Place(0, 1, new Vector2(18, -50), new Vector2(796, 32));
            v._columns = columns.gameObject;
            Column(columns, "player_column", 62, 286);
            Column(columns, "rating", 356, 124);
            Column(columns, "rank_tier", 490, 164);
            Column(columns, "games_played", 664, 112);
            for (int i = 0; i < Rows; i++)
            {
                var card = Ui.Surface("Entry" + i, table.transform, Color.white);
                card.raycastTarget = false;
                card.rectTransform.Place(0, 1, new Vector2(12, -86 - i * 38), new Vector2(808, 36));
                v._cards[i] = card;
                v._places[i] = Cell(card.transform, "Place" + i, 12, 46, 21);
                v._rows[i] = Cell(card.transform, "Row" + i, 68, 286, 20);
                v._ratings[i] = Cell(card.transform, "EntryRating" + i, 362, 124, 21);
                v._tiers[i] = Cell(card.transform, "EntryTier" + i, 496, 164, 18);
                v._games[i] = Cell(card.transform, "EntryGames" + i, 670, 112, 19);
                Ui.Emphasize(v._places[i]);
                Ui.Emphasize(v._ratings[i]);
                v._rows[i].resizeTextForBestFit = true;
                v._rows[i].verticalOverflow = VerticalWrapMode.Truncate; // Best Fit chỉ co chữ khi bị cắt
                v._rows[i].resizeTextMinSize = 16;
                v._rows[i].resizeTextMaxSize = 20;
            }
            v._message = Ui.Text("Message", table.transform, "", 24, Ui.Muted);
            v._message.rectTransform.Place(0.5f, 0.5f, new Vector2(0, -4), new Vector2(700, 104));
            v._busy = BusyIndicator.Create(table.transform);
            ((RectTransform)v._busy.transform).Place(0.5f, 0.5f, new Vector2(0, 70), new Vector2(100, 28));
            var history = Ui.Surface("HistoryPanel", panel.transform, Color.white);
            history.raycastTarget = false;
            history.rectTransform.Place(1, 1, new Vector2(-40, -268), new Vector2(440, 482));
            var recentTitle = Ui.LocalizedText("RecentTitle", history.transform, "recent_title", 24, Ui.Dark, TextAnchor.MiddleLeft);
            recentTitle.rectTransform.Place(0, 1, new Vector2(20, -10), new Vector2(400, 36));
            Ui.Emphasize(recentTitle);
            for (int i = 0; i < RecentRows; i++)
            {
                var card = Ui.Surface("HistoryCard" + i, history.transform, new Color(0.95f, 0.96f, 0.93f));
                card.raycastTarget = false;
                card.rectTransform.Place(0, 1, new Vector2(16, -64 - i * 98), new Vector2(408, 84));
                v._recentCards[i] = card;
                v._recent[i] = Ui.Text("Recent" + i, card.transform, "", 20, Ui.Dark, TextAnchor.MiddleLeft);
                v._recent[i].rectTransform.Stretch();
                v._recent[i].rectTransform.offsetMin = new Vector2(18, 10);
                v._recent[i].rectTransform.offsetMax = new Vector2(-18, -10);
            }
            v._recentEmpty = Ui.LocalizedText("HistoryEmpty", history.transform, "recent_none", 23, Ui.Muted);
            v._recentEmpty.rectTransform.Place(0.5f, 0.5f, Vector2.zero, new Vector2(364, 120));
            v._back = Ui.Button("CloseLeaderboard", panel.transform, "", Ui.Secondary, () => v.BackRequested?.Invoke(), skin != null ? skin.button : null);
            Ui.Localize(v._back, () => Localization.Get("back"));
            ((RectTransform)v._back.transform).Place(0.5f, 0, new Vector2(0, 28), new Vector2(340, 68));
            v._retry = Ui.Button("RetryLeaderboard", panel.transform, "", Ui.Accent, () => v.RetryRequested?.Invoke(), skin != null ? skin.button : null);
            Ui.Localize(v._retry, () => Localization.Get("retry"));
            ((RectTransform)v._retry.transform).Place(0.5f, 0, new Vector2(184, 28), new Vector2(340, 68));
            v._play = Ui.Button("RankingPlay", panel.transform, "", Ui.Accent, () => v.FindRequested?.Invoke(), skin != null ? skin.button : null);
            Ui.Localize(v._play, () => Localization.Get("find_match"));
            ((RectTransform)v._play.transform).Place(0.5f, 0, new Vector2(184, 28), new Vector2(340, 68));
            UiEntrance.Apply(dim.gameObject, () => v.BackRequested?.Invoke());
            v.Hide();
            return v;
        }
        private static Text Cell(Transform parent, string name, float x, float width, int size)
        {
            var text = Ui.Text(name, parent, "", size, Ui.Dark, TextAnchor.MiddleLeft);
            text.rectTransform.Place(0, 0.5f, new Vector2(x, 0), new Vector2(width, 34));
            return text;
        }
        private static void Column(Transform parent, string key, float x, float width)
        {
            var text = Ui.LocalizedText(key, parent, key, 17, Ui.Muted, TextAnchor.MiddleLeft);
            text.rectTransform.Place(0, 0.5f, new Vector2(x, 0), new Vector2(width, 30));
        }
        public void ShowLoading()
        {
            _profileDto = null; _entries = null; _error = null;
            _deadline = Time.unscaledTime + 12;
            gameObject.SetActive(true); transform.SetAsLastSibling(); Refresh();
        }
        public void ShowError(string key = "leaderboard_failed") { _error = key; Refresh(); }
        public void SetProfile(ProfileDto profile) { _profileDto = profile; Refresh(); }
        public void SetEntries(LeaderboardEntryDto[] entries) { _entries = entries ?? Array.Empty<LeaderboardEntryDto>(); _error = null; Refresh(); }
        public void Hide() => gameObject.SetActive(false);
        public static string TierName(string tierId) => string.IsNullOrEmpty(tierId) ? "—" : Localization.Get("rank_" + tierId);
        public static Color TierColor(string tierId)
        {
            switch (tierId)
            {
                case "bronze": return new Color(0.61f, 0.38f, 0.24f);
                case "silver": return new Color(0.42f, 0.51f, 0.59f);
                case "gold": return new Color(0.65f, 0.49f, 0.14f);
                case "platinum": return Ui.Accent;
                case "diamond": return new Color(0.24f, 0.49f, 0.69f);
                case "master": return new Color(0.55f, 0.35f, 0.68f);
                default: return Ui.Muted;
            }
        }
        private void OnEnable() => Localization.Changed += Refresh;
        private void OnDisable() => Localization.Changed -= Refresh;
        private void Update()
        {
            if (_error == null && (_entries == null || _profileDto == null) && Time.unscaledTime >= _deadline) ShowError();
        }
        private void Refresh()
        {
            if (_profile == null) return;
            var p = _profileDto;
            _profileName.text = string.IsNullOrWhiteSpace(p?.name) ? Localization.Get("your_profile") : p.name;
            _profile.text = p == null ? Localization.Get("profile_loading") : Localization.Format("profile_line", p.rating, TierName(p.tier),
                p.rank > 0 ? Localization.Format("profile_rank", p.rank) : Localization.Get("profile_unranked"));
            _profileBadge.color = TierColor(p?.tier);
            _stats.text = p == null ? "" : Localization.Format("profile_stats", p.games, p.firsts, p.topTwo);
            bool loading = _entries == null && _error == null;
            bool hasEntries = _entries != null && _entries.Length > 0 && _error == null;
            _columns.SetActive(hasEntries); _busy.gameObject.SetActive(loading);
            _message.text = _error != null ? Localization.Get(_error) : loading ? Localization.Get("leaderboard_loading")
                : !hasEntries ? Localization.Get("leaderboard_empty") : "";
            _message.color = _error != null ? new Color(0.67f, 0.23f, 0.23f) : Ui.Muted;
            _retry.gameObject.SetActive(_error != null);
            bool canPlay = _error == null && _entries != null && p != null && (_entries.Length == 0 || p.rank == 0);
            _play.gameObject.SetActive(canPlay);
            ((RectTransform)_back.transform).anchoredPosition = new Vector2(_error != null || canPlay ? -184 : 0, 28);
            for (int i = 0; i < Rows; i++)
            {
                var e = hasEntries && i < _entries.Length ? _entries[i] : null;
                _cards[i].gameObject.SetActive(e != null);
                if (e == null) continue;
                bool self = p != null && e.id == p.id;
                _cards[i].color = self ? new Color(0.84f, 0.94f, 0.88f) : i % 2 == 0 ? new Color(0.96f, 0.97f, 0.94f) : Color.white;
                _places[i].text = "#" + e.rank; _places[i].color = e.rank == 1 ? TierColor("gold") : Ui.Muted;
                _rows[i].text = e.name + (self ? " · " + Localization.Get("self_short") : "");
                _rows[i].color = self ? Ui.Accent : Ui.Dark;
                _ratings[i].text = e.rating.ToString(); _tiers[i].text = TierName(e.tier);
                _tiers[i].color = TierColor(e.tier); _games[i].text = e.games.ToString();
            }
            var recent = p?.recent ?? Array.Empty<MatchHistoryDto>();
            _recentEmpty.gameObject.SetActive(p != null && recent.Length == 0);
            for (int i = 0; i < RecentRows; i++)
            {
                var m = i < recent.Length ? recent[i] : null;
                _recentCards[i].gameObject.SetActive(m != null);
                if (m == null) continue;
                _recentCards[i].color = m.placement == 1 ? new Color(0.98f, 0.93f, 0.76f) : new Color(0.95f, 0.96f, 0.93f);
                _recent[i].text = Localization.Format("recent_row", m.placement, m.ratingBefore, m.ratingAfter, m.rounds);
            }
        }
    }
}
