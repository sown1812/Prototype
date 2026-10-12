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

        public static GameOverView Create(RectTransform parent, UiSkin skin)
        {
            var dim = Ui.Image("GameOver", parent, new Color(0, 0, 0, 0.75f));
            dim.rectTransform.Stretch();
            var v = dim.gameObject.AddComponent<GameOverView>();

            var panel = Ui.Image("Panel", dim.transform, skin != null && skin.panel != null ? Color.white : Ui.Panel, skin != null ? skin.panel : null);
            panel.rectTransform.Place(0.5f, 0.5f, Vector2.zero, new Vector2(900, 560));

            v._title = Ui.Text("Title", panel.transform, "", 100, Color.white);
            v._title.rectTransform.Place(0.5f, 1f, new Vector2(0, -60), new Vector2(860, 140));
            v._title.fontStyle = FontStyle.Bold;
            Ui.Outline(v._title);

            // Panel art uses a light parchment fill; keep the unoutlined detail text readable.
            v._detail = Ui.Text("Detail", panel.transform, "", 40,
                skin != null && skin.panel != null ? Ui.Dark : Color.white);
            v._detail.rectTransform.Place(0.5f, 0.5f, new Vector2(0, 0), new Vector2(860, 160));

            var btn = Ui.Button("Restart", panel.transform, "Chơi lại", new Color(0.95f, 0.6f, 0.15f), () => v.RestartRequested?.Invoke(),
                skin != null ? skin.button : null);
            ((RectTransform)btn.transform).Place(0.5f, 0f, new Vector2(0, 50), new Vector2(360, 110));
            return v;
        }

        public void Show(GameLoop loop)
        {
            gameObject.SetActive(true);
            transform.SetAsLastSibling();
            bool win = loop.IsVictory;
            _title.text = win ? "CHIẾN THẮNG!" : "THUA CUỘC";
            _title.color = win ? Ui.Gold : Ui.Bad;
            _detail.text = "Vòng " + loop.Player.Round + "   •   Cúp " + loop.Player.Wins + "/" + GameRules.WinsToVictory +
                           "   •   Máu " + loop.Player.Hp;
        }

        public void Hide() => gameObject.SetActive(false);
    }
}
