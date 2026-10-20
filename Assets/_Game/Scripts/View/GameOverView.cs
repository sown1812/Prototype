using System;
using Game.Data;
using Game.Net;
using UnityEngine;
using UnityEngine.UI;

namespace Game.View
{
    public sealed class GameOverView : MonoBehaviour
    {
        public event Action RestartRequested;
        public event Action MenuRequested;
        private Text _title;
        private Text _detail;
        private PlayerTableView _standings;
        private ResultDto _result;
        private Image _medal;
        private Button _restart;
        private bool _local;

        public static GameOverView Create(RectTransform parent, UiSkin skin)
        {
            var dim = Ui.Image("GameOver", parent, new Color(0, 0, 0, 0.78f));
            dim.rectTransform.Stretch();
            FullBleed.Apply(dim.rectTransform);
            var v = dim.gameObject.AddComponent<GameOverView>();
            var panel = Ui.Surface("Panel", dim.transform, Ui.Paper);
            Ui.Elevate(panel, 8f);
            panel.rectTransform.Place(0.5f, 0.5f, new Vector2(0, ScreenLayout.Compact ? -36 : -30), new Vector2(1160, 840));
            FitInParent.Apply(panel.rectTransform);
            var caption = Ui.LocalizedText("Caption", panel.transform, "match_complete", 24, Ui.Muted);
            caption.rectTransform.Place(0.5f, 1, new Vector2(0, -22), new Vector2(1060, 40));
            v._medal = Ui.Surface("ResultMedal", panel.transform, new Color(0.98f, 0.91f, 0.68f));
            v._medal.rectTransform.Place(0.5f, 1, new Vector2(0, -72), new Vector2(82, 82));
            v._medal.raycastTarget = false;
            if (skin != null && skin.iconTrophy != null)
            {
                var trophy = Ui.Image("Trophy", v._medal.transform, Color.white, skin.iconTrophy);
                trophy.rectTransform.Place(0.5f, 0.5f, Vector2.zero, new Vector2(58, 58));
                trophy.raycastTarget = false;
            }
            v._title = Ui.Text("Title", panel.transform, "", 54, Ui.Dark);
            v._title.rectTransform.Place(0.5f, 1, new Vector2(0, -162), new Vector2(1060, 84));
            Ui.Emphasize(v._title);
            v._detail = Ui.Text("Detail", panel.transform, "", 23, Ui.Muted);
            v._detail.rectTransform.Place(0.5f, 1, new Vector2(0, -252), new Vector2(1020, 64));
            v._standings = PlayerTableView.Create(panel.rectTransform, true);
            ((RectTransform)v._standings.transform).Place(0.5f, 1, new Vector2(0, -326), new Vector2(1000, 336));
            var button = Ui.Button("Restart", panel.transform, "", Ui.Accent, () => v.RestartRequested?.Invoke(), skin != null ? skin.button : null);
            v._restart = button;
            Ui.Localize(button, () => Localization.Get(v._local ? "restart" : "new_match"));
            ((RectTransform)button.transform).Place(0.5f, 0, new Vector2(170, 42), new Vector2(400, 82));
            var menu = Ui.Button("BackToMenu", panel.transform, "", Ui.Secondary, () => v.MenuRequested?.Invoke(), skin != null ? skin.button : null);
            Ui.Localize(menu, () => Localization.Get("back"));
            UiEntrance.Apply(dim.gameObject, () => v.MenuRequested?.Invoke());
            ((RectTransform)menu.transform).Place(0.5f, 0, new Vector2(-250, 42), new Vector2(340, 82));
            return v;
        }

        public void Show(ResultDto result, string selfId, bool local = false)
        {
            _result = result;
            _local = local;
            gameObject.SetActive(true);
            Feel.StopMusic();
            Feel.GameOver(result.placement == 1);
            _standings.SetPlayers(result.standings, selfId, true);
            RefreshLanguage();
        }
        private void OnEnable() => Localization.Changed += RefreshLanguage;
        private void OnDisable() => Localization.Changed -= RefreshLanguage;
        private void RefreshLanguage()
        {
            if (_result == null || _title == null) return;
            _title.text = Localization.Format("placement", _result.placement);
            _title.color = _result.placement == 1 ? Ui.Accent : Ui.Dark;
            _medal.color = _result.placement == 1 ? new Color(0.98f, 0.91f, 0.68f) : new Color(0.86f, 0.91f, 0.92f);
            _restart.SetLabel(Localization.Get(_local ? "restart" : "new_match"));
            _detail.text = Localization.Get(_result.placement == 1 ? "first_place" : "standings_hint");
            if (_result.ratingAfter > 0)
            {
                int delta = _result.ratingAfter - _result.ratingBefore;
                _detail.text += "  ·  " + Localization.Format("rating_change", _result.ratingBefore, _result.ratingAfter,
                    (delta >= 0 ? "+" : "") + delta, LeaderboardView.TierName(_result.tier));
            }
        }
        public void Hide() => gameObject.SetActive(false);
    }
}
