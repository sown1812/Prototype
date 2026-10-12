using System.Collections;
using Game.Data;
using Game.Logic;
using UnityEngine;
using UnityEngine.UI;

namespace Game.View
{
    /// <summary>Hiển thị một đơn vị: hình (hoặc ô màu tạm), tên, Công, Máu.</summary>
    public sealed class UnitView : MonoBehaviour
    {
        public const float Size = 150f;

        private Image _body;
        private Text _letter;
        private Text _name;
        private Text _attack;
        private Text _health;
        private Text _tier;
        private Text _level;
        private Image _flash;
        private GameObject _frozen;

        public RectTransform Rect { get; private set; }
        public UnitDef Def { get; private set; }
        public int BattleId { get; set; } = -1;

        public static UnitView Create(Transform parent, UiSkin skin)
        {
            var rt = Ui.Rect("Unit", parent);
            rt.sizeDelta = new Vector2(Size, Size);
            var v = rt.gameObject.AddComponent<UnitView>();
            v.Rect = rt;

            v._body = Ui.Image("Body", rt, Color.white);
            v._body.rectTransform.Place(0.5f, 0.5f, new Vector2(0, 10), new Vector2(120, 120));
            v._body.raycastTarget = false;

            v._flash = Ui.Image("Flash", v._body.transform, new Color(1, 1, 1, 0));
            v._flash.rectTransform.Stretch();
            v._flash.raycastTarget = false;

            // Chữ cái không nằm trong Body để không bị lật khi Face(false).
            v._letter = Ui.Text("Letter", rt, "", 64, new Color(1, 1, 1, 0.9f));
            v._letter.rectTransform.Place(0.5f, 0.5f, new Vector2(0, 10), new Vector2(120, 120));
            v._letter.fontStyle = FontStyle.Bold;
            Ui.Outline(v._letter);

            v._name = Ui.Text("Name", rt, "", 22, Color.white);
            v._name.rectTransform.Place(0.5f, 1f, new Vector2(0, 26), new Vector2(Size + 40, 30));
            Ui.Outline(v._name);

            v._tier = Ui.Text("Tier", rt, "", 18, new Color(1, 1, 1, 0.7f));
            v._tier.rectTransform.Place(0f, 1f, new Vector2(4, 4), new Vector2(40, 24));

            v._level = Ui.Text("Level", rt, "", 22, Ui.Gold, TextAnchor.MiddleRight);
            v._level.rectTransform.Place(1f, 1f, new Vector2(4, 4), new Vector2(110, 26));
            v._level.fontStyle = FontStyle.Bold;
            Ui.Outline(v._level);

            var frozen = Ui.Image("Frozen", rt, new Color(0.55f, 0.85f, 1f, 0.55f));
            frozen.rectTransform.Place(0.5f, 0.5f, new Vector2(0, 10), new Vector2(130, 130));
            frozen.raycastTarget = false;
            var frozenText = Ui.Text("Label", frozen.transform, "BĂNG", 30, Color.white);
            frozenText.rectTransform.Stretch();
            frozenText.fontStyle = FontStyle.Bold;
            Ui.Outline(frozenText);
            v._frozen = frozen.gameObject;
            v._frozen.SetActive(false);

            v._attack = Badge(rt, "Atk", Ui.AttackColor, skin != null ? skin.iconAttack : null, new Vector2(-42, -6), 0f);
            v._health = Badge(rt, "Hp", Ui.HealthColor, skin != null ? skin.iconHealth : null, new Vector2(42, -6), 1f);
            return v;
        }

        private static Text Badge(RectTransform parent, string name, Color color, Sprite icon, Vector2 pos, float ax)
        {
            var bg = Ui.Image(name, parent, icon != null ? Color.white : color, icon);
            bg.rectTransform.Place(0.5f, 0f, pos, new Vector2(56, 56));
            bg.raycastTarget = false;
            var t = Ui.Text("Value", bg.transform, "0", 32, Color.white);
            t.rectTransform.Stretch();
            t.fontStyle = FontStyle.Bold;
            Ui.Outline(t);
            return t;
        }

        public void Set(UnitDef def, int attack, int health, UnitData data)
        {
            Def = def;
            gameObject.SetActive(def != null);
            if (def == null) return;

            bool hasSprite = data != null && data.sprite != null;
            _body.sprite = hasSprite ? data.sprite : null;
            _body.preserveAspect = hasSprite;
            _body.color = hasSprite ? Color.white : (data != null ? data.color : Color.gray);
            _letter.text = hasSprite ? "" : (string.IsNullOrEmpty(def.Name) ? "?" : def.Name.Substring(0, 1).ToUpperInvariant());
            _name.text = def.Name;
            _tier.text = "T" + def.Tier;
            SetStats(attack, health);
            SetLevel(1, 0);
            SetFrozen(false);
        }

        /// <summary>Hiển thị "Lv2 3/5" (exp hiện tại / exp cần cho cấp sau). exp &lt; 0 = chỉ hiện cấp.</summary>
        public void SetLevel(int level, int exp)
        {
            if (level <= 1 && exp <= 0)
            {
                _level.text = "";
                return;
            }
            string text = "Lv" + level;
            if (exp >= 0 && level < GameRules.MaxLevel)
                text += " " + exp + "/" + (level == 1 ? GameRules.ExpForLevel2 : GameRules.ExpForLevel3);
            _level.text = text;
        }

        public void SetFrozen(bool frozen) => _frozen.SetActive(frozen);

        public void SetStats(int attack, int health)
        {
            _attack.text = attack.ToString();
            _health.text = Mathf.Max(0, health).ToString();
        }

        public void SetNameVisible(bool visible) => _name.gameObject.SetActive(visible);

        /// <summary>Lật ngang hình (quân đối thủ quay mặt sang trái).</summary>
        public void Face(bool right) => _body.rectTransform.localScale = new Vector3(right ? 1 : -1, 1, 1);

        public void Flash(Color color)
        {
            if (isActiveAndEnabled) StartCoroutine(FlashRoutine(color));
        }

        /// <summary>Nảy lên (khi lên cấp / được mua).</summary>
        public void Pop()
        {
            if (isActiveAndEnabled) StartCoroutine(PopRoutine());
        }

        private IEnumerator PopRoutine()
        {
            yield return Tween.Scale(transform, 1.25f, 0.1f);
            yield return Tween.Scale(transform, 1f, 0.15f);
        }

        private IEnumerator FlashRoutine(Color color)
        {
            for (float t = 0; t < 0.35f; t += Time.deltaTime)
            {
                color.a = 0.75f * (1f - t / 0.35f);
                _flash.color = color;
                yield return null;
            }
            _flash.color = new Color(1, 1, 1, 0);
        }
    }
}
