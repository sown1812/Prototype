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
        private Image _trophy;
        private Text _medalPlace;
        private RectTransform _panel;
        /// <summary>Màu huy chương theo hạng: vàng, bạc, đồng, xám.</summary>
        private static readonly Color[] MedalColors =
        {
            new Color(0.98f, 0.80f, 0.32f), new Color(0.80f, 0.85f, 0.89f),
            new Color(0.85f, 0.60f, 0.40f), new Color(0.74f, 0.77f, 0.78f)
        };
        private static readonly Color FirstPlaceTitle = new Color(0.62f, 0.42f, 0.04f);
        private Button _restart;
        private bool _local;

        public static GameOverView Create(RectTransform parent, UiSkin skin)
        {
            // Nền ảnh phủ tối nhẹ thay cho màn đen trơn; root vẫn chặn thao tác phía sau.
            var dim = Ui.Background("GameOver", parent, skin != null ? skin.battleBackground : null, new Color(0.08f, 0.13f, 0.18f));
            dim.raycastTarget = true;
            FullBleed.Apply(dim.rectTransform);
            var shade = Ui.Image("Shade", dim.transform, new Color(0.04f, 0.08f, 0.10f, 0.58f));
            shade.rectTransform.Stretch();
            shade.raycastTarget = false;
            var v = dim.gameObject.AddComponent<GameOverView>();
            var panel = Ui.Surface("Panel", dim.transform, Ui.Paper);
            v._panel = panel.rectTransform;
            Ui.Elevate(panel, 8f);
            panel.rectTransform.Place(0.5f, 0.5f, new Vector2(0, ScreenLayout.Compact ? -36 : -30), new Vector2(1160, 840));
            FitInParent.Apply(panel.rectTransform);
            var caption = Ui.LocalizedText("Caption", panel.transform, "match_complete", 24, Ui.Muted);
            caption.rectTransform.Place(0.5f, 1, new Vector2(0, -22), new Vector2(1060, 40));
            v._medal = Ui.Surface("ResultMedal", panel.transform, MedalColors[0]);
            v._medal.rectTransform.Place(0.5f, 1, new Vector2(0, -64), new Vector2(96, 96));
            v._medal.raycastTarget = false;
            Ui.Elevate(v._medal, 4f);
            if (skin != null && skin.iconTrophy != null)
            {
                v._trophy = Ui.Image("Trophy", v._medal.transform, Color.white, skin.iconTrophy);
                v._trophy.rectTransform.Place(0.5f, 0.5f, Vector2.zero, new Vector2(68, 68));
                v._trophy.raycastTarget = false;
            }
            v._medalPlace = Ui.Text("MedalPlace", v._medal.transform, "", 52, Color.white);
            v._medalPlace.rectTransform.Stretch();
            Ui.Emphasize(v._medalPlace);
            Ui.Stroke(v._medalPlace);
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
            int place = Mathf.Clamp(result.placement, 1, MedalColors.Length);
            _medal.color = MedalColors[place - 1];
            if (_trophy != null) _trophy.gameObject.SetActive(place == 1);
            _medalPlace.text = place == 1 && _trophy != null ? "" : place.ToString();
            if (place == 1)
            {
                var center = Vfx.PosIn(_panel, _medal.rectTransform);
                Vfx.Stars(_panel, center, Ui.Gold, 14);
                Vfx.Sparks(_panel, center, Ui.Gold, 18, 560f);
            }
        }
        private void OnEnable() => Localization.Changed += RefreshLanguage;
        private void OnDisable() => Localization.Changed -= RefreshLanguage;
        private void RefreshLanguage()
        {
            if (_result == null || _title == null) return;
            _title.text = Localization.Format("placement", _result.placement);
            _title.color = _result.placement == 1 ? FirstPlaceTitle : Ui.Dark;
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
