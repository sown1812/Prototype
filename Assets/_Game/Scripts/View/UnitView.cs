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
        private float _idlePhase;
        private float _idleClock;
        private bool _statsInitialized;
        private bool _isFrozen;
        private CanvasGroup _ice;
        private Coroutine _pop;
        private Coroutine _arrivalHop;
        private Vector3 _restScale = Vector3.one;
        private bool _arriving;
        private Vector2 _arrivalHome;
        private Coroutine _flashRoutine;
        private Coroutine _attackPunch;
        private Coroutine _healthPunch;
        public float AnimationSpeed { get; set; } = 1f;

        public RectTransform Rect { get; private set; }
        public UnitDef Def { get; private set; }
        public int BattleId { get; set; } = -1;

        public static UnitView Create(Transform parent, UiSkin skin)
        {
            var rt = Ui.Rect("Unit", parent);
            rt.sizeDelta = new Vector2(Size, Size);
            var v = rt.gameObject.AddComponent<UnitView>();
            v.Rect = rt;
            v._idlePhase = Random.Range(0f, Mathf.PI * 2f);

            var shadow = Ui.Ellipse("Shadow", rt, new Color(0.04f, 0.08f, 0.06f, 0.24f));
            shadow.rectTransform.Place(0.5f, 0.5f, new Vector2(0, -70), new Vector2(112, 24));

            v._body = Ui.Image("Body", rt, Color.white);
            v._body.rectTransform.Place(0.5f, 0.5f, new Vector2(0, -8), new Vector2(126, 126));
            v._body.raycastTarget = false;

            v._flash = Ui.Image("Flash", v._body.transform, new Color(1, 1, 1, 0));
            v._flash.rectTransform.Stretch();
            v._flash.raycastTarget = false;

            // Chữ cái không nằm trong Body để không bị lật khi Face(false).
            v._letter = Ui.Text("Letter", rt, "", 64, new Color(1, 1, 1, 0.9f));
            v._letter.rectTransform.Place(0.5f, 0.5f, new Vector2(0, -8), new Vector2(126, 126));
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
            metaPlate.rectTransform.Place(0.5f, 1, new Vector2(0, -10), new Vector2(162, 46));
            metaPlate.raycastTarget = false;
            v._tier = Ui.Text("Tier", metaPlate.transform, "", 16, Ui.Muted, TextAnchor.MiddleLeft);
            v._tier.rectTransform.Place(0, 0.5f, new Vector2(8, 8), new Vector2(34, 26));

            v._level = Ui.Text("Level", metaPlate.transform, "", 16, Ui.Accent, TextAnchor.MiddleRight);
            v._level.rectTransform.Place(1, 0.5f, new Vector2(-8, 8), new Vector2(112, 26));
            Ui.Emphasize(v._level);
            v._zodiac.transform.SetParent(metaPlate.transform, false);
            v._zodiac.rectTransform.Place(0.5f, 0.5f, new Vector2(0, -14), new Vector2(110, 22));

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
            bool changedUnit = Def == null || def == null || Def.Id != def.Id;
            if (changedUnit) _statsInitialized = false;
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
            if (changedUnit) SetFrozen(false);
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

        public void SetFrozen(bool frozen)
        {
            _frozen.SetActive(frozen);
            if (_ice == null) _ice = Fx.FrozenFrame(Rect);
            if (_isFrozen == frozen) return;
            _isFrozen = frozen;
            if (isActiveAndEnabled) StartCoroutine(Tween.Fade(_ice, frozen ? 1 : 0, 0.2f));
            else _ice.alpha = frozen ? 1 : 0;
        }

        private void Update()
        {
            if (_body == null) return;
            _idleClock += Time.deltaTime * AnimationSpeed;
            var offset = Vector2.up * (-8 + Mathf.Sin(_idleClock * 2.2f + _idlePhase) * 3f);
            _body.rectTransform.anchoredPosition = offset;
            _letter.rectTransform.anchoredPosition = offset;
        }

        private void OnEnable() { Localization.Changed += RefreshLanguage; RefreshLanguage(); }
        private void OnDisable()
        {
            Localization.Changed -= RefreshLanguage;
            StopAllCoroutines();
            _pop = _flashRoutine = _attackPunch = _healthPunch = null;
            if (_flash != null) _flash.color = Color.clear;
            if (_ice != null) _ice.alpha = _isFrozen ? 1 : 0;
            if (_attack != null) _attack.transform.parent.localScale = Vector3.one;
            if (_health != null) _health.transform.parent.localScale = Vector3.one;
            transform.localScale = _restScale;
            if (_arriving) Rect.anchoredPosition = _arrivalHome;
            _arriving = false;
        }
        private void RefreshLanguage()
        {
            if (Def == null || _name == null) return;
            _name.text = Localization.UnitName(Def);
            if (!_hasSprite) _letter.text = string.IsNullOrEmpty(_name.text) ? "?" : _name.text.Substring(0, 1).ToUpperInvariant();
            SetLevel(_displayLevel, _displayExp);
        }

        public void SetStats(int attack, int health)
        {
            string atk = attack.ToString();
            string hp = Mathf.Max(0, health).ToString();
            if (_statsInitialized && isActiveAndEnabled)
            {
                if (_attack.text != atk)
                {
                    if (_attackPunch != null) StopCoroutine(_attackPunch);
                    _attack.transform.parent.localScale = Vector3.one;
                    _attackPunch = StartCoroutine(Fx.Punch(_attack.transform.parent, 1.3f, 0.22f, () => AnimationSpeed));
                }
                if (_health.text != hp)
                {
                    if (_healthPunch != null) StopCoroutine(_healthPunch);
                    _health.transform.parent.localScale = Vector3.one;
                    _healthPunch = StartCoroutine(Fx.Punch(_health.transform.parent, 1.3f, 0.22f, () => AnimationSpeed));
                }
            }
            _attack.text = atk;
            _health.text = hp;
            _statsInitialized = true;
        }

        public void SetNameVisible(bool visible) => _name.gameObject.SetActive(visible);

        /// <summary>Lật ngang hình (quân đối thủ quay mặt sang trái).</summary>
        public void Face(bool right) => _body.rectTransform.localScale = new Vector3(right ? 1 : -1, 1, 1);

        public void Flash(Color color)
        {
            if (!isActiveAndEnabled) return;
            if (_flashRoutine != null) StopCoroutine(_flashRoutine);
            _flashRoutine = StartCoroutine(FlashRoutine(color));
        }

        /// <summary>Nảy lên (khi lên cấp / được mua).</summary>
        public void Pop()
        {
            if (!isActiveAndEnabled) return;
            CancelArrival();
            if (_pop != null) StopCoroutine(_pop);
            transform.localScale = _restScale;
            _pop = StartCoroutine(PopRoutine());
        }

        private IEnumerator PopRoutine()
        {
            yield return Fx.Punch(transform, 1.15f, 0.25f, () => AnimationSpeed);
            transform.localScale = _restScale;
        }

        public void Arrive()
        {
            if (!isActiveAndEnabled) return;
            CancelArrival();
            if (_pop != null) StopCoroutine(_pop);
            _pop = StartCoroutine(ArrivalRoutine());
        }

        public void SetPerspective(float scale)
        {
            _restScale = Vector3.one * scale;
            if (!_arriving) transform.localScale = _restScale;
        }

        private void CancelArrival()
        {
            if (!_arriving) return;
            if (_arrivalHop != null) StopCoroutine(_arrivalHop);
            Rect.anchoredPosition = _arrivalHome;
            _arriving = false;
        }

        private IEnumerator ArrivalRoutine()
        {
            _arriving = true;
            _arrivalHome = Rect.anchoredPosition;
            var home = _arrivalHome;
            Rect.anchoredPosition = home + Vector2.up * 72;
            transform.localScale = Vector3.zero;
            _arrivalHop = StartCoroutine(Fx.Hop(Rect, home, 0.22f, 12, () => AnimationSpeed));
            yield return Tween.Scale(transform, _restScale.x * 1.15f, 0.22f / AnimationSpeed);
            yield return Tween.Scale(transform, _restScale.x, 0.13f / AnimationSpeed);
            _arriving = false;
        }

        private IEnumerator FlashRoutine(Color color)
        {
            for (float t = 0; t < 0.35f / AnimationSpeed; t += Time.deltaTime)
            {
                color.a = 0.75f * (1f - t * AnimationSpeed / 0.35f);
                _flash.color = color;
                yield return null;
            }
            _flash.color = new Color(1, 1, 1, 0);
        }
    }
}
