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
        private Image _battleCard;
        private RectTransform _shadow;
        private Sprite _fallbackSprite;
        private Text _letter;
        private Text _name;
        private Text _attack;
        private Text _health;
        private Text _tier;
        private Text _zodiac;
        private Text _level;
        private Image _metaPlate;
        private Image _tierChip;
        private GameObject _zodiacPill;
        /// <summary>false trong lúc hai con đầu va nhau – ẩn chip/nhãn để không chồng lên nhau.</summary>
        private bool _details = true;
        /// <summary>Trong trận chỉ hiện quân + chỉ số + cấp (như SAP); bậc và Con giáp xem ở shop.</summary>
        private bool _battle;
        private Image _flash;
        private GameObject _frozen;
        private int _displayLevel = 1;
        private int _displayExp;
        private bool _hasSprite;
        // Bố cục quân (khung 170×170): ảnh to đứng trên bóng, hai huy hiệu chỉ số đè nhẹ lên chân.
        private const float PortraitSize = 150f, PortraitY = 4f;
        private const float ZodiacPortraitSize = PortraitSize, ZodiacPortraitY = PortraitY;
        private const float ShadowY = -64f;
        private const float BadgeSize = 62f, BadgeY = -24f;
        private float _bodyHomeY = PortraitY;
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

            // Kiểu Super Auto Pets: quân đứng trên bóng đổ, không có thẻ nền; tên/bậc chi tiết ở panel thông tin.
            v._battleCard = Ui.Surface("BattleCard", rt, Color.clear);
            v._battleCard.rectTransform.Place(0.5f, 0.5f, Vector2.zero, new Vector2(Size, Size));
            v._battleCard.raycastTarget = false;
            v._battleCard.gameObject.SetActive(false);

            var shadow = Ui.Ellipse("Shadow", rt, new Color(0.04f, 0.08f, 0.06f, 0.30f));
            shadow.rectTransform.Place(0.5f, 0.5f, new Vector2(0, ShadowY), new Vector2(124, 26));
            v._shadow = shadow.rectTransform;

            v._body = Ui.Surface("Body", rt, Color.white);
            v._fallbackSprite = v._body.sprite;
            v._body.rectTransform.Place(0.5f, 0.5f, new Vector2(0, PortraitY), new Vector2(PortraitSize, PortraitSize));
            v._body.raycastTarget = false;

            v._flash = Ui.Image("Flash", v._body.transform, new Color(1, 1, 1, 0));
            v._flash.rectTransform.Stretch();
            v._flash.raycastTarget = false;

            // Chữ cái không nằm trong Body để không bị lật khi Face(false).
            v._letter = Ui.Text("Letter", rt, "", 60, Ui.Dark);
            v._letter.rectTransform.Place(0.5f, 0.5f, new Vector2(0, PortraitY), new Vector2(PortraitSize, PortraitSize));
            Ui.Emphasize(v._letter);

            // Tên không hiện trên quân (như SAP) – giữ object cho panel/tooltip cần tới sau này.
            var namePlate = Ui.Surface("NamePlate", rt, Ui.Paper);
            namePlate.rectTransform.Place(0.5f, 1, new Vector2(0, 28), new Vector2(148, 32));
            namePlate.raycastTarget = false;
            v._name = Ui.Text("Name", namePlate.transform, "", 22, Ui.Dark);
            v._name.rectTransform.Stretch();
            Ui.Emphasize(v._name);
            namePlate.gameObject.SetActive(false);

            // Góc trên: chip bậc (trái) và nhãn Con giáp (phải).
            v._tierChip = Ui.Surface("TierChip", rt, Ui.TierColor(1));
            v._tierChip.rectTransform.Place(0, 1, new Vector2(4, -2), new Vector2(38, 24));
            v._tierChip.raycastTarget = false;
            v._tier = Ui.Text("Tier", v._tierChip.transform, "", 15, Color.white);
            v._tier.rectTransform.Stretch();
            v._tier.verticalOverflow = VerticalWrapMode.Overflow;
            Ui.Emphasize(v._tier);

            var zodiacPill = Ui.Surface("ZodiacPill", rt, new Color(0.74f, 0.17f, 0.16f));
            zodiacPill.rectTransform.Place(1, 1, new Vector2(-4, -2), new Vector2(80, 24));
            zodiacPill.raycastTarget = false;
            v._zodiacPill = zodiacPill.gameObject;
            v._zodiac = Ui.LocalizedText("Zodiac", zodiacPill.transform, "zodiac", 13, Color.white);
            v._zodiac.rectTransform.Stretch();
            v._zodiac.verticalOverflow = VerticalWrapMode.Overflow;
            Ui.Emphasize(v._zodiac);
            v._zodiacPill.SetActive(false);

            // Cấp + kinh nghiệm: viên tối phía trên đầu, chỉ hiện khi đã có kinh nghiệm.
            var metaPlate = Ui.Surface("MetaPlate", rt, Ui.PlateColor);
            v._metaPlate = metaPlate;
            metaPlate.rectTransform.Place(0.5f, 1, new Vector2(0, 24), new Vector2(124, 26));
            metaPlate.raycastTarget = false;
            v._level = Ui.Text("Level", metaPlate.transform, "", 15, Color.white);
            v._level.rectTransform.Stretch();
            v._level.verticalOverflow = VerticalWrapMode.Overflow;
            Ui.Emphasize(v._level);
            metaPlate.gameObject.SetActive(false);

            var frozen = Ui.Surface("Frozen", rt, new Color(0.78f, 0.92f, 0.99f));
            frozen.rectTransform.Place(0.5f, 1, new Vector2(0, -30), new Vector2(112, 26));
            frozen.raycastTarget = false;
            var frozenText = Ui.LocalizedText("Label", frozen.transform, "frozen", 16, Ui.Secondary);
            frozenText.rectTransform.Stretch();
            Ui.Emphasize(frozenText);
            v._frozen = frozen.gameObject;
            v._frozen.SetActive(false);

            v._attack = Badge(rt, "Atk", new Color(0.86f, 0.45f, 0.16f), skin != null ? skin.iconAttack : null, new Vector2(-34, BadgeY));
            v._health = Badge(rt, "Hp", new Color(0.80f, 0.20f, 0.24f), skin != null ? skin.iconHealth : null, new Vector2(34, BadgeY));
            return v;
        }

        /// <summary>Huy hiệu chỉ số kiểu SAP: icon Công/Máu làm nền, số trắng viền đậm ở giữa.</summary>
        private static Text Badge(RectTransform parent, string name, Color color, Sprite icon, Vector2 pos)
        {
            var bg = icon != null ? Ui.Image(name, parent, Color.white, icon) : Ui.Surface(name, parent, color);
            bg.rectTransform.Place(0.5f, 0f, pos, new Vector2(BadgeSize, BadgeSize));
            bg.raycastTarget = false;
            var t = Ui.Text("Value", bg.transform, "0", 34, Color.white);
            t.rectTransform.Stretch();
            t.rectTransform.offsetMin = new Vector2(4, 2);
            t.rectTransform.offsetMax = new Vector2(-4, -2);
            t.resizeTextForBestFit = true;
            t.resizeTextMinSize = 18;
            t.resizeTextMaxSize = 34;
            Ui.Emphasize(t);
            Ui.Stroke(t);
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
            // Keep the rounded fallback sprite; real portraits use their own transparent shape.
            if (hasSprite) _body.sprite = data.sprite;
            else _body.sprite = _fallbackSprite;
            _body.type = hasSprite ? Image.Type.Simple : Image.Type.Sliced;
            _body.preserveAspect = hasSprite;
            _body.color = hasSprite ? Color.white : Color.Lerp(Ui.Paper, data != null ? data.color : Ui.Muted, 0.40f);
            _letter.color = Ui.Dark;
            _bodyHomeY = def.IsZodiac ? ZodiacPortraitY : PortraitY;
            var portraitSize = Vector2.one * (def.IsZodiac ? ZodiacPortraitSize : PortraitSize);
            _body.rectTransform.sizeDelta = _letter.rectTransform.sizeDelta = portraitSize;
            _body.rectTransform.anchoredPosition = _letter.rectTransform.anchoredPosition = Vector2.up * _bodyHomeY;
            _flash.sprite = _body.sprite;
            _flash.type = _body.type;
            _flash.preserveAspect = hasSprite;
            string displayName = Localization.UnitName(def);
            _letter.text = hasSprite ? "" : (string.IsNullOrEmpty(displayName) ? "?" : displayName.Substring(0, 1).ToUpperInvariant());
            _name.text = Localization.UnitName(def);
            _tier.text = "T" + def.Tier;
            _tierChip.color = Ui.TierColor(def.Tier);
            RefreshBadges();
            SetStats(attack, health);
            SetLevel(1, 0);
            if (changedUnit) SetFrozen(false);
        }

        /// <summary>Hiển thị "Lv2 3/5" (exp hiện tại / exp cần cho cấp sau). exp &lt; 0 = chỉ hiện cấp.</summary>
        public void SetLevel(int level, int exp)
        {
            _displayLevel = level;
            _displayExp = exp;
            if (level <= 1 && exp <= 0) _level.text = "";
            else
            {
                string text = Localization.Format("level", level);
                if (exp >= 0 && level < GameRules.MaxLevel)
                    text += " " + exp + "/" + (level == 1 ? GameRules.ExpForLevel2 : GameRules.ExpForLevel3);
                _level.text = text;
            }
            _metaPlate.gameObject.SetActive(_details && _level.text.Length > 0);
        }

        public void SetFrozen(bool frozen)
        {
            _frozen.SetActive(frozen);
            if (_ice == null)
            {
                _ice = Fx.FrozenFrame(Rect);
                ((RectTransform)_ice.transform).Place(0.5f, 0.5f, new Vector2(0, -6), new Vector2(164, 210));
            }
            if (_isFrozen == frozen) return;
            _isFrozen = frozen;
            if (isActiveAndEnabled) StartCoroutine(Tween.Fade(_ice, frozen ? 1 : 0, 0.2f));
            else _ice.alpha = frozen ? 1 : 0;
        }

        private void Update()
        {
            if (_body == null) return;
            _idleClock += Time.deltaTime * AnimationSpeed;
            var offset = Vector2.up * (_bodyHomeY + Mathf.Sin(_idleClock * 2.2f + _idlePhase) * 2f);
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

        /// <summary>Ẩn chip bậc, nhãn Con giáp và cấp (khi hai con đầu va nhau giữa sân).</summary>
        public void SetNameVisible(bool visible)
        {
            _details = visible;
            RefreshBadges();
            _metaPlate.gameObject.SetActive(visible && _level.text.Length > 0);
        }

        private void RefreshBadges()
        {
            _tierChip.gameObject.SetActive(_details && !_battle);
            _zodiacPill.SetActive(_details && !_battle && Def != null && Def.IsZodiac);
        }

        /// <summary>Trận và chuẩn bị dùng chung hình quân không thẻ; giữ API cho BattleView.</summary>
        public void SetBattlePresentation(bool battle)
        {
            _battle = battle;
            _battleCard.gameObject.SetActive(false);
            _shadow.anchoredPosition = new Vector2(0, ShadowY);
            RefreshBadges();
        }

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
