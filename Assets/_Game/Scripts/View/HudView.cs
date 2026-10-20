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
        /// <summary>Vị trí ô vàng – đích cho hiệu ứng xu bay.</summary>
        public RectTransform GoldAnchor => _gold != null ? _gold.rectTransform : null;
        private Text _hp;
        private Text _wins;
        private Text _round;
        private Text _timer;
        private PlayerState _player;
        private float _timeLeft = -1;
        private int _shownGold = int.MinValue;
        private int _shownHp = int.MinValue;
        private int _shownWins = int.MinValue;
        private int _shownRound = int.MinValue;
        private int _shownSeconds = int.MinValue;

        public static HudView Create(RectTransform parent, UiSkin skin)
        {
            // Dải tối mờ trên nền ảnh (kiểu SAP): số trắng to, chú thích nhạt.
            var bar = Ui.Surface("Hud", parent, Ui.PlateColor);
            bar.rectTransform.anchorMin = new Vector2(0, 1);
            bar.rectTransform.anchorMax = new Vector2(1, 1);
            bar.rectTransform.pivot = new Vector2(0.5f, 1);
            bool compact = ScreenLayout.Compact || ScreenLayout.Portrait;
            bar.rectTransform.sizeDelta = compact ? new Vector2(-16, 72) : new Vector2(-64, 112);
            bar.rectTransform.anchoredPosition = compact ? new Vector2(0, -8) : new Vector2(0, -24);

            var v = bar.gameObject.AddComponent<HudView>();
            v._gold = Stat(bar.transform, 0, "gold", skin != null ? skin.iconGold : null);
            v._hp = Stat(bar.transform, 1, "lives", skin != null ? skin.iconHeart : null);
            v._wins = Stat(bar.transform, 2, "wins", skin != null ? skin.iconTrophy : null);
            v._round = Stat(bar.transform, 3, "round", null);
            v._timer = Stat(bar.transform, 4, "time", skin != null ? skin.iconTimer : null);
            return v;
        }

        private static Text Stat(Transform parent, int slot, string label, Sprite icon)
        {
            // Compact (phone): shorter bar, tighter columns; captions stay so the round count keeps its name.
            // Portrait: five equal columns across the 900-wide bar, smaller icons.
            bool portrait = ScreenLayout.Portrait;
            bool compact = ScreenLayout.Compact || portrait;
            float width = portrait ? 164 : compact ? 184 : 232;
            float x = portrait ? 12 + slot * 174 : compact ? 16 + slot * 192 : 28 + slot * 248;
            var root = Ui.Rect("Stat" + slot, parent).Place(0f, 0.5f, new Vector2(x, 0), new Vector2(width, compact ? 66 : 86));
            float textX = 12;
            if (icon != null)
            {
                float iconSize = portrait ? 38 : compact ? 44 : 52;
                var img = Ui.Image("Icon", root, Color.white, icon);
                img.rectTransform.Place(0f, 0.5f, Vector2.zero, new Vector2(iconSize, iconSize));
                img.raycastTarget = false;
                textX = iconSize + (portrait ? 6 : compact ? 10 : 14);
            }
            var caption = Ui.LocalizedText("Caption", root, label, compact ? 17 : 19, new Color(1f, 1f, 1f, 0.72f), TextAnchor.MiddleLeft);
            caption.rectTransform.Place(0, 1, new Vector2(textX, compact ? 0 : -2), new Vector2(width - textX, compact ? 24 : 34));
            var t = Ui.Text("Value", root, "", compact ? 32 : 36, Color.white, TextAnchor.MiddleLeft);
            t.rectTransform.Place(0, 0, new Vector2(textX, compact ? 0 : 4), new Vector2(width - textX, compact ? 44 : 60));
            Ui.Emphasize(t);
            return t;
        }

        /// <summary>timeLeft &lt; 0 = ẩn đồng hồ.</summary>
        public void Refresh(PlayerState p, float timeLeft)
        {
            if (p == null) return;
            _player = p;
            _timeLeft = timeLeft;
            if (_shownGold != p.Gold) { if (_shownGold != int.MinValue && isActiveAndEnabled) PunchValue(_gold); _shownGold = p.Gold; _gold.text = p.Gold.ToString(); }
            if (_shownHp != p.Hp) { if (_shownHp != int.MinValue && isActiveAndEnabled) PunchValue(_hp); _shownHp = p.Hp; _hp.text = p.Hp.ToString(); }
            if (_shownWins != p.Wins) { _shownWins = p.Wins; _wins.text = p.Wins.ToString(); }
            if (_shownRound != p.Round) { _shownRound = p.Round; _round.text = p.Round.ToString("00"); }
            int seconds = timeLeft >= 0 ? Mathf.CeilToInt(timeLeft) : -1;
            if (_shownSeconds != seconds)
            {
                _shownSeconds = seconds;
                _timer.text = seconds >= 0 ? seconds + "s" : "—";
                _timer.color = seconds >= 0 && seconds <= 5 ? new Color(1f, 0.45f, 0.40f) : Color.white;
            }
        }

        private void PunchValue(Text value)
        {
            // One routine per value; repeated updates never multiply the resting scale.
            var effect = value.GetComponent<ValuePunch>();
            if (effect == null) effect = value.gameObject.AddComponent<ValuePunch>();
            effect.Play();
        }

        private void OnEnable() => Localization.Changed += RefreshLanguage;
        private void OnDisable() => Localization.Changed -= RefreshLanguage;
        private void RefreshLanguage() => Refresh(_player, _timeLeft);
    }
}
