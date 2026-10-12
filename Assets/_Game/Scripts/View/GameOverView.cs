using System;
using Game.Data;
using Game.Logic;
using UnityEngine;
using UnityEngine.UI;

namespace Game.View
{
    /// <summary>Màn hình kết thúc: thắng/thua, số vòng, nút Chơi lại.</summary>
    public sealed class GameOverView : MonoBehaviour
    {
        public event Action RestartRequested;

        private Text _title;
        private Text _detail;
        private GameLoop _loop;

        public static GameOverView Create(RectTransform parent, UiSkin skin)
        {
            var dim = Ui.Image("GameOver", parent, new Color(0, 0, 0, 0.75f));
            dim.rectTransform.Stretch();
            var v = dim.gameObject.AddComponent<GameOverView>();

            var panel = Ui.Surface("Panel", dim.transform, Ui.Paper);
            panel.rectTransform.Place(0.5f, 0.5f, Vector2.zero, new Vector2(960, 500));
            var caption = Ui.LocalizedText("Caption", panel.transform, "game_over", 24, Ui.Muted);
            caption.rectTransform.Place(0.5f, 1, new Vector2(0, -48), new Vector2(860, 42));

            v._title = Ui.Text("Title", panel.transform, "", 58, Ui.Dark);
            v._title.rectTransform.Place(0.5f, 1f, new Vector2(0, -112), new Vector2(880, 100));
            Ui.Emphasize(v._title);

            v._detail = Ui.Text("Detail", panel.transform, "", 27, Ui.Muted);
            v._detail.rectTransform.Place(0.5f, 0.5f, new Vector2(0, -12), new Vector2(860, 80));

            var btn = Ui.Button("Restart", panel.transform, "", Ui.Accent, () => v.RestartRequested?.Invoke(),
                skin != null ? skin.button : null);
            Ui.Localize(btn, () => Localization.Get("restart"));
            ((RectTransform)btn.transform).Place(0.5f, 0f, new Vector2(0, 52), new Vector2(320, 82));
            return v;
        }

        public void Show(GameLoop loop)
        {
            gameObject.SetActive(true);
            _loop = loop;
            RefreshLanguage();
        }

        private void OnEnable() => Localization.Changed += RefreshLanguage;
        private void OnDisable() => Localization.Changed -= RefreshLanguage;

        private void RefreshLanguage()
        {
            if (_loop == null) return;
            var loop = _loop;
            bool win = loop.IsVictory;
            _title.text = Localization.Get(win ? "victory" : "defeat");
            _title.color = win ? Ui.Accent : Ui.Dark;
            _detail.text = Localization.Format("result", loop.Player.Round, loop.Player.Wins, GameRules.WinsToVictory, loop.Player.Hp);
        }

        public void Hide() => gameObject.SetActive(false);
    }
}
