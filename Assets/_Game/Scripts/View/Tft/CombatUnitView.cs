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

        // Khối thanh trên đầu quân (toạ độ local, trước UnitScale). Bản cũ là hai vạch 0.055 không nền –
        // ~4 px trên màn 1920, đọc không ra máu còn bao nhiêu. Nay: nền tối có viền, máu dày + vạch mỗi
        // 300 máu, năng lượng mảnh ngay dưới; sao nằm trên khối, trang bị dưới chân.
        private const float BarWidth = 0.88f, HpHeight = 0.12f, ManaHeight = 0.05f;
        private const float BarsY = 0.74f, HpY = 0.03f, ManaY = -0.065f;
        private static readonly Color OwnHp = new Color(0.33f, 0.86f, 0.36f), EnemyHp = new Color(0.93f, 0.27f, 0.25f);
        private static readonly Color OutlineOwn = new Color(.15f, .7f, 1f, .9f), OutlineEnemy = new Color(1f, .18f, .2f, .9f);   // viền sáng quanh quân
        private static readonly Color BodyOwn = new Color(0.25f, 0.75f, 0.55f), BodyEnemy = new Color(0.85f, 0.28f, 0.3f);        // thân khi thiếu sprite
        private static readonly Color FrameOwn = new Color(.10f, .38f, .62f, .95f), FrameEnemy = new Color(.55f, .12f, .14f, .95f); // viền khối thanh
        private static readonly Color BarBack = new Color(.04f, .04f, .07f, .95f), BarTick = new Color(.04f, .04f, .07f, .9f);
        private static readonly Color ShieldBar = new Color(.95f, .95f, .9f), ManaBar = new Color(0.25f, 0.62f, 1f);
        private static readonly Color BurnStatus = new Color(1f, 0.3f, 0.05f, 0.85f), StunStatus = new Color(1f, 0.85f, 0.15f, 0.95f);
        private static readonly Color TauntStatus = new Color(1f, .12f, .12f, .9f), ImmuneStatus = new Color(1f, 1f, 1f, .95f), ChillStatus = new Color(0.4f, 0.8f, 1f, 0.75f);
        private static readonly Color BurnBody = new Color(1f, .2f, .1f);                    // thân ngả cam khi cháy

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
        private bool _dying;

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
            _outline.transform.SetParent(bodyRoot,false); _outline.sprite=_idle; _outline.color=enemy ? OutlineEnemy : OutlineOwn; _outline.sortingOrder=19; _outline.transform.localScale=Vector3.one*1.13f; _outline.flipX=enemy;
            _body = bodyRoot.gameObject.AddComponent<SpriteRenderer>();
            _body.sprite = _idle;
            _body.color = idle != null ? Color.white : (enemy ? BodyEnemy : BodyOwn);
            _body.sortingOrder = 20;
            _body.flipX = enemy;
            PixelSharp.Apply(_outline); PixelSharp.Apply(_body);

            _bars = new GameObject("Bars").transform;
            _bars.SetParent(transform, false);
            _bars.localPosition = new Vector3(0f, BarsY, 0f);
            // Viền theo phe (xanh mình / đỏ địch) + lòng tối: đọc phe ngay cả khi hai quân đứng sát nhau.
            var frame = MakeRenderer("Frame", CombatPlayer.WhiteSprite, enemy ? FrameEnemy : FrameOwn, 23);
            frame.transform.SetParent(_bars, false);
            frame.transform.localPosition = new Vector3(0f, (HpY + ManaY) * .5f, 0f);
            frame.transform.localScale = new Vector3(BarWidth + .08f, HpHeight + ManaHeight + .1f, 1f);
            var back = MakeRenderer("Back", CombatPlayer.WhiteSprite, BarBack, 24);
            back.transform.SetParent(_bars, false);
            back.transform.localPosition = new Vector3(0f, (HpY + ManaY) * .5f, 0f);
            back.transform.localScale = new Vector3(BarWidth + .02f, HpHeight + ManaHeight + .04f, 1f);
            MakeBar("Hp", enemy ? EnemyHp : OwnHp, HpY, HpHeight, out _hp);
            MakeBar("Shield", ShieldBar, HpY, HpHeight, out _shield);
            _shield.sortingOrder = 26;
            MakeBar("Mana", ManaBar, ManaY, ManaHeight, out _mana);
            int segments=Mathf.FloorToInt((_maxHp-1)/300f);
            for(int i=1;i<=segments;i++)
            {
                var tick=MakeRenderer("HpTick",CombatPlayer.WhiteSprite,BarTick,27); tick.transform.SetParent(_bars,false);
                tick.transform.localPosition=new Vector3(-BarWidth*.5f+BarWidth*(i*300f/_maxHp),HpY,0); tick.transform.localScale=new Vector3(.02f,HpHeight,1);
            }
            SetHp((int)_maxHp); SetShield(0); SetMana(0);
            _status = PixelSharp.Apply(MakeRenderer("Status", fallback, new Color(1f, 0.8f, 0.15f, 0f), 24));
            _status.transform.localPosition = new Vector3(0f, BarsY + 0.36f, 0f);
            _status.transform.localScale = Vector3.one * 0.18f;
            var stars=new GameObject("Stars").transform; stars.SetParent(transform,false); stars.localPosition=new Vector3(0,BarsY + HpY + HpHeight * .5f + .1f,0);
            // Kích thước đặt theo bề rộng THẬT của sprite: sao tạm 16 px ở PPU 100 nhân thêm 0.12 chỉ còn ~2 px
            // trên màn – trước giờ không ai thấy sao trên đầu quân.
            for(int i=0;i<star;i++){var s=PixelSharp.Apply(MakeRenderer("Star",TftPlaceholderArt.Star(star==3),Color.white,28));s.transform.SetParent(stars,false);s.transform.localPosition=new Vector3((i-(star-1)*.5f)*.25f,0,0);SizeTo(s,.26f);}
            var itemRoot=new GameObject("Items").transform; itemRoot.SetParent(transform,false); itemRoot.localPosition=new Vector3(0,-.5f,0);
            if(items!=null) for(int i=0;i<items.Count;i++)
            {
                Sprite art = TftArt.Database != null ? TftArt.Database.ItemIcon(items[i].Id) : null;
                var icon=PixelSharp.Apply(MakeRenderer("Item",art != null ? art : TftPlaceholderArt.Item(items[i]),Color.white,24));
                icon.transform.SetParent(itemRoot,false);icon.transform.localPosition=new Vector3((i-(items.Count-1)*.5f)*.27f,0,0);SizeTo(icon,.25f);
            }
        }

        private void MakeBar(string name, Color color, float y, float height, out SpriteRenderer renderer)
        {
            renderer = MakeRenderer(name, CombatPlayer.WhiteSprite, color, 25);
            renderer.transform.SetParent(_bars, false);
            renderer.transform.localPosition = new Vector3(0f, y, 0f);
            renderer.transform.localScale = new Vector3(BarWidth, height, 1f);
        }

        /// <summary>Đặt một thanh lấp từ mép trái tới <paramref name="from"/>+<paramref name="ratio"/> (tỉ lệ bề rộng).</summary>
        private static void Fill(SpriteRenderer bar, float from, float ratio, float y, float height)
        {
            bar.transform.localScale = new Vector3(BarWidth * ratio, height, 1f);
            bar.transform.localPosition = new Vector3(-BarWidth * .5f + BarWidth * (from + ratio * .5f), y, 0f);
        }

        /// <summary>Co sprite về đúng bề rộng <paramref name="width"/> (đơn vị local), bất kể PPU của ảnh.</summary>
        private static void SizeTo(SpriteRenderer renderer, float width)
        {
            float native = renderer.sprite != null ? renderer.sprite.bounds.size.x : 1f;
            renderer.transform.localScale = Vector3.one * (width / Mathf.Max(0.0001f, native));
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
            Fill(_hp, 0f, ratio, HpY, HpHeight);
        }

        public void SetShield(int amount)
        {
            float ratio = Mathf.Clamp01(amount / _maxHp);
            ratio=Mathf.Min(ratio,1f-_hpRatio);
            Fill(_shield, _hpRatio, ratio, HpY, HpHeight);
        }

        public void SetMana(int mana)
        {
            float ratio = Mathf.Clamp01(mana / _maxMana);
            Fill(_mana, 0f, ratio, ManaY, ManaHeight);
        }

        public void SnapTo(Vector3 destination)
        {
            ++_animationToken;
            _rest = destination;
            transform.position = destination;
        }

        public void CancelAnimations()
        {
            // Die() chạy trên CombatPlayer; "Bỏ qua" (StopAllCoroutines) cắt nó giữa chừng – sự kiện Death đã qua nên
            // không ai tắt quân nữa: thân mờ hết nhưng khối thanh máu + sao còn treo giữa sân.
            if (_dying) { gameObject.SetActive(false); return; }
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
            // Trúng đòn chỉ rung nhẹ tại chỗ – không còn chớp trắng toàn thân (cả đội đánh nhau thành chớp liên hồi).
            Vector3 originalPosition = transform.position;
            float elapsed = 0f;
            while (elapsed < 0.08f)
            {
                elapsed += CombatPlayer.DeltaTime;
                transform.position = originalPosition + Vector3.right * (Mathf.Sin(elapsed * 180f) * 0.03f);
                yield return null;
            }
            transform.position = _rest;
        }

        public IEnumerator ShowStatus(StatusKind kind, float seconds)
        {
            _status.sprite=kind==StatusKind.Stun ? TftPlaceholderArt.Star(false) : CombatPlayer.WhiteSprite;
            _status.color = kind == StatusKind.Burn ? BurnStatus : kind == StatusKind.Stun ? StunStatus :
                kind == StatusKind.Taunt ? TauntStatus : kind == StatusKind.CcImmune ? ImmuneStatus : ChillStatus;
            float elapsed = 0f;
            while (elapsed < seconds)
            {
                elapsed += CombatPlayer.DeltaTime;
                _status.transform.localRotation = Quaternion.Euler(0f, 0f, elapsed * 240f);
                // Cháy: ngả cam cố định thay vì nhấp nháy trắng↔đỏ 2.5 lần/giây.
                if(kind==StatusKind.Burn) _body.color=Color.Lerp(Color.white,BurnBody,.35f);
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
            _dying = true;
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
