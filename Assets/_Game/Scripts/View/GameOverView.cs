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
        private Text _title;
        private Text _detail;
        private PlayerTableView _standings;
        private ResultDto _result;

        public static GameOverView Create(RectTransform parent, UiSkin skin)
        {
            var dim = Ui.Image("GameOver", parent, new Color(0, 0, 0, 0.78f));
            dim.rectTransform.Stretch();
            var v = dim.gameObject.AddComponent<GameOverView>();
            var panel = Ui.Surface("Panel", dim.transform, Ui.Paper);
            panel.rectTransform.Place(0.5f, 0.5f, new Vector2(0, -30), new Vector2(1160, 740));
            var caption = Ui.LocalizedText("Caption", panel.transform, "match_complete", 24, Ui.Muted);
            caption.rectTransform.Place(0.5f, 1, new Vector2(0, -36), new Vector2(1060, 42));
            v._title = Ui.Text("Title", panel.transform, "", 54, Ui.Dark);
            v._title.rectTransform.Place(0.5f, 1, new Vector2(0, -80), new Vector2(1060, 84));
            Ui.Emphasize(v._title);
            v._detail = Ui.Text("Detail", panel.transform, "", 23, Ui.Muted);
            v._detail.rectTransform.Place(0.5f, 1, new Vector2(0, -164), new Vector2(1060, 42));
            v._standings = PlayerTableView.Create(panel.rectTransform, true);
            ((RectTransform)v._standings.transform).Place(0.5f, 1, new Vector2(0, -226), new Vector2(1000, 336));
            var button = Ui.Button("Restart", panel.transform, "", Ui.Accent, () => v.RestartRequested?.Invoke(), skin != null ? skin.button : null);
            Ui.Localize(button, () => Localization.Get("new_match"));
            ((RectTransform)button.transform).Place(0.5f, 0, new Vector2(0, 42), new Vector2(440, 82));
            return v;
        }

        public void Show(ResultDto result, string selfId)
        {
            _result = result;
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
            _detail.text = Localization.Get(_result.placement == 1 ? "first_place" : "standings_hint");
        }
        public void Hide() => gameObject.SetActive(false);
    }
}
