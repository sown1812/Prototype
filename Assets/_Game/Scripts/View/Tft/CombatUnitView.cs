using System.Collections;
using System.Collections.Generic;
using Game.Logic.Tft;
using UnityEngine;

namespace Game.View.Tft
{
    /// <summary>Pure presentation state for one unit during a combat replay.</summary>
    public sealed class CombatUnitView : MonoBehaviour
    {
        /// <summary>Tỉ lệ quân so với ô hex: viền phe (×1.13) vẫn phải lọt trong RowSpacing 0.875.</summary>
        private const float UnitScale = 0.76f;

        private SpriteRenderer _body;
        private SpriteRenderer _outline;
        private Sprite _idle;
        private Sprite _attack;
        private Transform _bars;
        private SpriteRenderer _hp;
        private SpriteRenderer _shield;
        private SpriteRenderer _mana;
        private SpriteRenderer _status;
        private float _maxHp = 1f;
        private float _maxMana = 1f;
        private float _hpRatio;
        private Vector3 _rest;
        private int _animationToken;

        public int Uid { get; private set; }
        public bool IsEnemy { get; private set; }
        public Vector3 RestPosition => _rest;

        public void Initialize(int uid, bool enemy, Sprite idle, Sprite attack, Sprite fallback, int maxHp, int maxMana, Vector3 position,
            int star = 1, IReadOnlyList<ItemDef> items = null)
        {
            Uid = uid;
            IsEnemy = enemy;
            _idle = idle != null ? idle : fallback;
            _attack = attack != null ? attack : _idle;
            _maxHp = Mathf.Max(1, maxHp);
            _maxMana = Mathf.Max(1, maxMana);
            _rest = position;
            transform.position = position;
            // Sprite quân 48×48 ở PPU 48 = 1 đơn vị thế giới, trong khi hai hàng hex chỉ cách nhau
            // HexLayout.RowSpacing = 0.875 – lại còn viền phe nhân 1.13 nữa. Để nguyên thì quân
            // tràn sang ô hàng trên/dưới và chồng lên nhau. Thu nhỏ cả unit (thân, viền, thanh máu,
            // sao, icon đồ cùng tỉ lệ) để nằm gọn trong ô.
            transform.localScale = Vector3.one * UnitScale;

            // Thân quân phải nằm trên một GameObject CON. Trước đây SpriteRenderer này gắn thẳng
            // vào gốc unit, nên LateUpdate ghi `_body.transform.localPosition` chính là ghi vào
            // vị trí của cả unit: mọi quân bị kéo về gốc toạ độ của CombatPlayer và chồng lên
            // nhau, chỉ còn con trên cùng nhìn thấy được – trong khi nhãn AI và số sát thương
            // (định vị theo ô, không theo transform này) vẫn hiện đúng chỗ.
            var bodyRoot = new GameObject("Body").transform;
            bodyRoot.SetParent(transform, false);
            _outline = new GameObject("TeamOutline",typeof(SpriteRenderer)).GetComponent<SpriteRenderer>();
            _outline.transform.SetParent(bodyRoot,false); _outline.sprite=_idle; _outline.color=enemy ? new Color(1f,.18f,.2f,.9f) : new Color(.15f,.7f,1f,.9f); _outline.sortingOrder=19; _outline.transform.localScale=Vector3.one*1.13f; _outline.flipX=enemy;
            _body = bodyRoot.gameObject.AddComponent<SpriteRenderer>();
            _body.sprite = _idle;
            _body.color = idle != null ? Color.white : (enemy ? new Color(0.85f, 0.28f, 0.3f) : new Color(0.25f, 0.75f, 0.55f));
            _body.sortingOrder = 20;
            _body.flipX = enemy;

            _bars = new GameObject("Bars").transform;
            _bars.SetParent(transform, false);
            _bars.localPosition = new Vector3(-0.42f, 0.72f, 0f);
            MakeBar("Hp", enemy ? new Color(0.9f, 0.22f, 0.25f) : new Color(0.2f, 0.85f, 0.3f), 0f, out _hp);
            MakeBar("Shield", Color.white, 0.045f, out _shield);
            MakeBar("Mana", new Color(0.15f, 0.5f, 1f), -0.09f, out _mana);
            int segments=Mathf.FloorToInt((_maxHp-1)/300f);
            for(int i=1;i<=segments;i++)
            {
                var tick=MakeRenderer("HpTick",fallback,new Color(.03f,.05f,.05f,.9f),27); tick.transform.SetParent(_bars,false);
                tick.transform.localPosition=new Vector3(-.42f+.84f*(i*300f/_maxHp),0,-.01f); tick.transform.localScale=new Vector3(.012f,.065f,1);
            }
            _status = MakeRenderer("Status", fallback, new Color(1f, 0.8f, 0.15f, 0f), 24);
            _status.transform.localPosition = new Vector3(0f, 0.92f, 0f);
            _status.transform.localScale = Vector3.one * 0.18f;
            var stars=new GameObject("Stars").transform; stars.SetParent(transform,false); stars.localPosition=new Vector3(0,-.52f,0);
            for(int i=0;i<star;i++){var s=MakeRenderer("Star",TftPlaceholderArt.Star(star==3),Color.white,23);s.transform.SetParent(stars,false);s.transform.localPosition=new Vector3((i-(star-1)*.5f)*.18f,0,0);s.transform.localScale=Vector3.one*.11f;}
            var itemRoot=new GameObject("Items").transform; itemRoot.SetParent(transform,false); itemRoot.localPosition=new Vector3(0,.95f,0);
            if(items!=null) for(int i=0;i<items.Count;i++){var icon=MakeRenderer("Item",TftPlaceholderArt.Item(items[i]),Color.white,24);icon.transform.SetParent(itemRoot,false);icon.transform.localPosition=new Vector3((i-1)*.24f,0,0);icon.transform.localScale=Vector3.one*.2f;}
        }

        private void MakeBar(string name, Color color, float y, out SpriteRenderer renderer)
        {
            renderer = MakeRenderer(name, CombatPlayer.WhiteSprite, color, 25);
            renderer.transform.SetParent(_bars, false);
            renderer.transform.localPosition = new Vector3(0f, y, 0f);
            renderer.transform.localScale = new Vector3(0.84f, 0.055f, 1f);
        }

        private SpriteRenderer MakeRenderer(string name, Sprite sprite, Color color, int order)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            var renderer = go.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.color = color;
            renderer.sortingOrder = order;
            return renderer;
        }

        private void LateUpdate()
        {
            if (_body == null || !isActiveAndEnabled) return;
            _body.transform.localPosition = new Vector3(0f, Mathf.Sin((Time.unscaledTime + Uid * 0.19f) * 3f) * 0.025f, 0f);
        }

        public void SetHp(int hp)
        {
            float ratio = Mathf.Clamp01(hp / _maxHp);
            _hpRatio = ratio;
            _hp.transform.localScale = new Vector3(0.84f * ratio, 0.055f, 1f);
            _hp.transform.localPosition = new Vector3(0.42f * (ratio - 1f), 0f, 0f);
        }

        public void SetShield(int amount)
        {
            float ratio = Mathf.Clamp01(amount / _maxHp);
            ratio=Mathf.Min(ratio,1f-_hpRatio);
            _shield.transform.localScale = new Vector3(0.84f * ratio, 0.055f, 1f);
            _shield.transform.localPosition = new Vector3(-.42f+.84f*_hpRatio+.42f*ratio, 0f, -0.01f);
        }

        public void SetMana(int mana)
        {
            float ratio = Mathf.Clamp01(mana / _maxMana);
            _mana.transform.localScale = new Vector3(0.84f * ratio, 0.045f, 1f);
            _mana.transform.localPosition = new Vector3(0.42f * (ratio - 1f), -0.09f, 0f);
        }

        public void SnapTo(Vector3 destination)
        {
            ++_animationToken;
            _rest = destination;
            transform.position = destination;
        }

        public void CancelAnimations()
        {
            ++_animationToken;
            StopAllCoroutines();
            transform.position = _rest;
            if (_body != null) _body.sprite = _idle;
            if (_status != null) _status.color = new Color(1f, 1f, 1f, 0f);
        }

        public IEnumerator MoveTo(Vector3 destination, float seconds)
        {
            int token = ++_animationToken;
            Vector3 start = transform.position;
            float elapsed = 0f;
            while (elapsed < seconds && token == _animationToken)
            {
                elapsed += CombatPlayer.DeltaTime;
                float t = Mathf.Clamp01(elapsed / Mathf.Max(0.01f, seconds));
                transform.position = Vector3.Lerp(start, destination, t) + Vector3.up * Mathf.Sin(t * Mathf.PI) * 0.12f;
                yield return null;
            }
            _rest = destination;
            transform.position = destination;
        }

        public IEnumerator Attack(Vector3 target)
        {
            Vector3 start = transform.position;
            Vector3 direction = (target - start).normalized;
            _body.sprite = _attack;
            float elapsed = 0f;
            const float duration = 0.15f;
            while (elapsed < duration)
            {
                elapsed += CombatPlayer.DeltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                transform.position = start + direction * (Mathf.Sin(t * Mathf.PI) * 0.15f);
                yield return null;
            }
            transform.position = _rest;
            _body.sprite = _idle;
        }

        public IEnumerator FlashDamage()
        {
            Color original = _body.color;
            Vector3 originalPosition = transform.position;
            _body.color = Color.white;
            float elapsed = 0f;
            while (elapsed < 0.08f)
            {
                elapsed += CombatPlayer.DeltaTime;
                transform.position = originalPosition + Vector3.right * (Mathf.Sin(elapsed * 180f) * 0.035f);
                yield return null;
            }
            transform.position = _rest;
            _body.color = original;
        }

        public IEnumerator ShowStatus(StatusKind kind, float seconds)
        {
            _status.sprite=kind==StatusKind.Stun ? TftPlaceholderArt.Star(false) : CombatPlayer.WhiteSprite;
            _status.color = kind == StatusKind.Burn ? new Color(1f, 0.3f, 0.05f, 0.85f) : kind == StatusKind.Stun ? new Color(1f, 0.85f, 0.15f, 0.95f) :
                kind == StatusKind.Taunt ? new Color(1f,.12f,.12f,.9f) : kind == StatusKind.CcImmune ? new Color(1f,1f,1f,.95f) : new Color(0.4f, 0.8f, 1f, 0.75f);
            float elapsed = 0f;
            while (elapsed < seconds)
            {
                elapsed += CombatPlayer.DeltaTime;
                _status.transform.localRotation = Quaternion.Euler(0f, 0f, elapsed * 240f);
                if(kind==StatusKind.Burn) _body.color=Color.Lerp(Color.white,new Color(1f,.2f,.1f),Mathf.PingPong(elapsed*5,1));
                yield return null;
            }
            _status.color = new Color(1f, 1f, 1f, 0f);
            _body.color=Color.white;
        }

        public IEnumerator Celebrate()
        {
            Vector3 start=_rest; float elapsed=0;
            while(elapsed<1.2f){elapsed+=CombatPlayer.UiDeltaTime;float t=Mathf.Repeat(elapsed/.4f,1);transform.position=start+Vector3.up*Mathf.Sin(t*Mathf.PI)*.18f;yield return null;}
            transform.position=start;
        }

        public IEnumerator Die()
        {
            float elapsed = 0f;
            Color original = _body.color;
            while (elapsed < 0.35f)
            {
                elapsed += CombatPlayer.DeltaTime;
                float t = Mathf.Clamp01(elapsed / 0.35f);
                _body.color = new Color(original.r, original.g, original.b, 1f - t);
                transform.position = _rest + Vector3.down * t * 0.25f;
                yield return null;
            }
            gameObject.SetActive(false);
        }
    }
}
