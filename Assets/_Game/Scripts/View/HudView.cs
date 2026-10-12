using Game.Data;
using Game.Logic;
using UnityEngine;
using UnityEngine.UI;

namespace Game.View
{
    /// <summary>Thanh trên cùng: Vàng, Máu, Cúp, Vòng, Đồng hồ.</summary>
    public sealed class HudView : MonoBehaviour
    {
        private Text _gold;
        private Text _hp;
        private Text _wins;
        private Text _round;
        private Text _timer;

        public static HudView Create(RectTransform parent, UiSkin skin)
        {
            var bar = Ui.Image("Hud", parent, Ui.Panel, skin != null ? skin.panel : null);
            bar.rectTransform.anchorMin = new Vector2(0, 1);
            bar.rectTransform.anchorMax = new Vector2(1, 1);
            bar.rectTransform.pivot = new Vector2(0.5f, 1);
            bar.rectTransform.sizeDelta = new Vector2(0, 100);
            bar.rectTransform.anchoredPosition = Vector2.zero;

            var v = bar.gameObject.AddComponent<HudView>();
            v._gold = Stat(bar.transform, 0, Ui.Gold, skin != null ? skin.iconGold : null);
            v._hp = Stat(bar.transform, 1, Ui.HealthColor, skin != null ? skin.iconHeart : null);
            v._wins = Stat(bar.transform, 2, new Color(0.7f, 0.85f, 1f), skin != null ? skin.iconTrophy : null);
            v._round = Stat(bar.transform, 3, Color.white, null);
            v._timer = Stat(bar.transform, 4, Color.white, skin != null ? skin.iconTimer : null);
            return v;
        }

        private static Text Stat(Transform parent, int slot, Color color, Sprite icon)
        {
            float x = 40 + slot * 300;
            var root = Ui.Rect("Stat" + slot, parent).Place(0f, 0.5f, new Vector2(x, 0), new Vector2(280, 80));
            float textX = 0;
            if (icon != null)
            {
                var img = Ui.Image("Icon", root, Color.white, icon);
                img.rectTransform.Place(0f, 0.5f, Vector2.zero, new Vector2(64, 64));
                textX = 74;
            }
            var t = Ui.Text("Value", root, "", 36, color, TextAnchor.MiddleLeft);
            t.rectTransform.Place(0f, 0.5f, new Vector2(textX, 0), new Vector2(280 - textX, 80));
            t.fontStyle = FontStyle.Bold;
            Ui.Outline(t);
            return t;
        }

        /// <summary>timeLeft &lt; 0 = ẩn đồng hồ.</summary>
        public void Refresh(PlayerState p, float timeLeft)
        {
            if (p == null) return;
            _gold.text = "Vàng " + p.Gold;
            _hp.text = "Máu " + p.Hp;
            _wins.text = "Cúp " + p.Wins + "/" + GameRules.WinsToVictory;
            _round.text = "Vòng " + p.Round;
            _timer.gameObject.SetActive(timeLeft >= 0);
            if (timeLeft >= 0)
            {
                int s = Mathf.CeilToInt(timeLeft);
                _timer.text = "Giờ " + s + "s";
                _timer.color = s <= 5 ? Ui.Bad : Color.white;
            }
        }
    }
}
