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
        public const float Size = 170f;

        private Image _body;
        private Text _letter;
        private Text _name;
        private Text _attack;
        private Text _health;
        private Text _tier;
        private Text _zodiac;
        private Text _level;
        private Image _flash;
        private GameObject _frozen;
        private int _displayLevel = 1;
        private int _displayExp;
        private bool _hasSprite;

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
            v._body.rectTransform.Place(0.5f, 0.5f, Vector2.zero, new Vector2(138, 138));
            v._body.raycastTarget = false;

            v._flash = Ui.Image("Flash", v._body.transform, new Color(1, 1, 1, 0));
            v._flash.rectTransform.Stretch();
            v._flash.raycastTarget = false;

            // Chữ cái không nằm trong Body để không bị lật khi Face(false).
            v._letter = Ui.Text("Letter", rt, "", 64, new Color(1, 1, 1, 0.9f));
            v._letter.rectTransform.Place(0.5f, 0.5f, Vector2.zero, new Vector2(138, 138));
            v._letter.fontStyle = FontStyle.Bold;
            Ui.Outline(v._letter);

            var namePlate = Ui.Surface("NamePlate", rt, Ui.Paper);
            namePlate.rectTransform.Place(0.5f, 1, new Vector2(0, 28), new Vector2(158, 32));
            namePlate.raycastTarget = false;
            v._name = Ui.Text("Name", namePlate.transform, "", 22, Ui.Dark);
            v._name.rectTransform.Stretch();
            Ui.Emphasize(v._name);
            v._name.resizeTextForBestFit = true;
            v._name.resizeTextMinSize = 14;
            v._name.resizeTextMaxSize = 22;

            v._zodiac = Ui.LocalizedText("Zodiac", rt, "zodiac", 14, Ui.Accent);
            v._zodiac.rectTransform.Place(0.5f, 0, new Vector2(0, 58), new Vector2(94, 22));
            v._zodiac.gameObject.SetActive(false);

            var metaPlate = Ui.Surface("MetaPlate", rt, new Color(0.99f, 0.97f, 0.91f, 0.92f));
            metaPlate.rectTransform.Place(0.5f, 1, new Vector2(0, -10), new Vector2(162, 26));
            metaPlate.raycastTarget = false;
            v._tier = Ui.Text("Tier", metaPlate.transform, "", 16, Ui.Muted, TextAnchor.MiddleLeft);
            v._tier.rectTransform.Place(0, 0.5f, new Vector2(8, 0), new Vector2(34, 26));

            v._level = Ui.Text("Level", metaPlate.transform, "", 16, Ui.Accent, TextAnchor.MiddleRight);
            v._level.rectTransform.Place(1, 0.5f, new Vector2(-8, 0), new Vector2(112, 26));
            Ui.Emphasize(v._level);

            var frozen = Ui.Surface("Frozen", rt, new Color(0.78f, 0.92f, 0.99f));
            frozen.rectTransform.Place(0.5f, 0f, new Vector2(0, 28), new Vector2(94, 28));
            frozen.raycastTarget = false;
            var frozenText = Ui.LocalizedText("Label", frozen.transform, "frozen", 16, Ui.Secondary);
            frozenText.rectTransform.Stretch();
            Ui.Emphasize(frozenText);
            v._frozen = frozen.gameObject;
            v._frozen.SetActive(false);

            v._attack = Badge(rt, "Atk", Ui.AttackColor, skin != null ? skin.iconAttack : null, new Vector2(-42, -12), 0f);
            v._health = Badge(rt, "Hp", Ui.HealthColor, skin != null ? skin.iconHealth : null, new Vector2(42, -12), 1f);
            return v;
        }

        private static Text Badge(RectTransform parent, string name, Color color, Sprite icon, Vector2 pos, float ax)
        {
            var bg = Ui.Image(name, parent, icon != null ? Color.white : color, icon);
            bg.rectTransform.Place(0.5f, 0f, pos, new Vector2(48, 48));
            bg.raycastTarget = false;
            var t = Ui.Text("Value", bg.transform, "0", 26, Color.white);
            t.rectTransform.Stretch();
            t.resizeTextForBestFit = true;
            t.resizeTextMinSize = 14;
            t.resizeTextMaxSize = 26;
            Ui.Emphasize(t);
            Ui.Outline(t);
            return t;
        }

        public void Set(UnitDef def, int attack, int health, UnitData data)
        {
            Def = def;
            gameObject.SetActive(def != null);
            if (def == null) return;

            bool hasSprite = data != null && data.sprite != null;
            _hasSprite = hasSprite;
            _body.sprite = hasSprite ? data.sprite : null;
            _body.preserveAspect = hasSprite;
            _body.color = hasSprite ? Color.white : (data != null ? data.color : Color.gray);
            string displayName = Localization.UnitName(def);
            _letter.text = hasSprite ? "" : (string.IsNullOrEmpty(displayName) ? "?" : displayName.Substring(0, 1).ToUpperInvariant());
            _name.text = Localization.UnitName(def);
            _tier.text = "T" + def.Tier;
            _zodiac.gameObject.SetActive(def.IsZodiac);
            SetStats(attack, health);
            SetLevel(1, 0);
            SetFrozen(false);
        }

        /// <summary>Hiển thị "Lv2 3/5" (exp hiện tại / exp cần cho cấp sau). exp &lt; 0 = chỉ hiện cấp.</summary>
        public void SetLevel(int level, int exp)
        {
            _displayLevel = level;
            _displayExp = exp;
            if (level <= 1 && exp <= 0)
            {
                _level.text = "";
                return;
            }
            string text = Localization.Format("level", level);
            if (exp >= 0 && level < GameRules.MaxLevel)
                text += " " + exp + "/" + (level == 1 ? GameRules.ExpForLevel2 : GameRules.ExpForLevel3);
            _level.text = text;
        }

        public void SetFrozen(bool frozen) => _frozen.SetActive(frozen);

        private void OnEnable() { Localization.Changed += RefreshLanguage; RefreshLanguage(); }
        private void OnDisable() => Localization.Changed -= RefreshLanguage;
        private void RefreshLanguage()
        {
            if (Def == null || _name == null) return;
            _name.text = Localization.UnitName(Def);
            if (!_hasSprite) _letter.text = string.IsNullOrEmpty(_name.text) ? "?" : _name.text.Substring(0, 1).ToUpperInvariant();
            SetLevel(_displayLevel, _displayExp);
        }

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
