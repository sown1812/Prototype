using System.Collections;
using Game.Data;
using Game.Logic.Tft;
using UnityEngine;

namespace Game.View.Tft
{
    public sealed class ChampionView : MonoBehaviour
    {
        private SpriteRenderer _outline;
        private SpriteRenderer _body;
        private Transform _stars;
        private Transform _items;
        private Vector3 _baseScale;
        private static readonly Color BenchedBody = new Color(.42f, .42f, .48f, .7f);   // tướng dự bị không tính vào đội hình đang chạy
        public ChampionInstance Champion { get; private set; }
        public Location Location { get; private set; }

        public void Bind(ChampionInstance champion, Location location, ChampionData data, bool enemy = false)
        {
            Champion = champion;
            Location = location;
            if (_body == null) Build();
            Sprite sprite = data != null ? data.idle : null;
            _body.sprite = sprite != null ? sprite : TftPlaceholderArt.Champion(champion.Def);
            _body.color = Color.white;
            _body.flipX = enemy;
            _outline.sprite = _body.sprite;
            _outline.flipX = enemy;
            // Location coordinates represent the spot under a champion's feet. Imported art may use
            // either a centered or bottom pivot, so normalize visually without changing drag/hit logic.
            float footOffset = _body.sprite != null ? Mathf.Max(0f, -_body.sprite.bounds.min.y) : 0f;
            Vector3 anchored = Vector3.up * footOffset;
            _body.transform.localPosition = anchored;
            _outline.transform.localPosition = anchored;
            _outline.color = PixelUi.CostColor(champion.Def.Cost);
            _outline.transform.localScale = Vector3.one * 1.12f;
            _outline.enabled = false;
            DrawStars(champion.Star);
            DrawItems(champion, data);
        }

        public void SetSelected(bool selected) => _outline.enabled = selected;

        /// <summary>
        /// Đang soi một tộc/hệ: tướng thuộc tộc đó sáng viền vàng, tướng KHÔNG thuộc thì xám mờ. Chỉ viền vàng thì
        /// gần như không thấy trên nền đá sáng – làm mờ phần còn lại mới khiến nhóm cùng tộc nổi lên.
        /// </summary>
        public void SetTraitFocus(bool active, bool member)
        {
            SetTraitHighlighted(active && member);
            if (_body != null) _body.color = active && !member ? BenchedBody : Color.white;
        }

        public void SetTraitHighlighted(bool highlighted)
        {
            if (highlighted) { _outline.enabled = true; _outline.color = PixelUi.GoldBright; _outline.transform.localScale = Vector3.one * 1.2f; }
            else { _outline.enabled = false; _outline.color = PixelUi.CostColor(Champion.Def.Cost); _outline.transform.localScale = Vector3.one * 1.12f; }
        }

        public void SetLocation(Location location) => Location = location;

        /// <summary>
        /// Hộp bao (toạ độ thế giới) của hình tướng đang vẽ – dùng để chọn tướng theo cả thân hình chứ không chỉ ô dưới chân:
        /// sprite cao hơn ô nên chạm vào đầu/vai tướng trước đây rơi sang ô hàng trên hoặc khe giữa các ô.
        /// </summary>
        public bool TryGetBounds(out Bounds bounds)
        {
            bounds = default;
            if (_body == null || _body.sprite == null) return false;
            bounds = _body.bounds;
            return true;
        }

        public void SetDragVisual(bool dragging)
        {
            transform.localScale = _baseScale * (dragging ? 1.1f : 1f);
            foreach (var renderer in GetComponentsInChildren<SpriteRenderer>())
            {
                Color color = renderer.color;
                color.a = dragging ? 0.85f : 1f;
                renderer.color = color;
                if (renderer == _body || renderer == _outline) renderer.sortingOrder = dragging ? 80 : (renderer == _body ? 10 : 9);
            }
        }

        public void MoveTo(Vector3 destination, bool animate)
        {
            StopCoroutine(nameof(SlideTo));
            // View có thể đang ẩn (vd lúc giao tranh) – coroutine không chạy được trên object inactive.
            if (animate && isActiveAndEnabled) StartCoroutine(SlideTo(destination));
            else transform.position = destination;
        }

        public void PlayStarUp()
        {
            StopAllCoroutines();
            if (isActiveAndEnabled) StartCoroutine(StarPulse());
        }

        private void Build()
        {
            _baseScale = transform.localScale;
            _outline = new GameObject("CostOutline", typeof(SpriteRenderer)).GetComponent<SpriteRenderer>();
            _outline.transform.SetParent(transform, false);
            _outline.sortingOrder = 9;
            _body = new GameObject("Body", typeof(SpriteRenderer)).GetComponent<SpriteRenderer>();
            _body.transform.SetParent(transform, false);
            _body.sortingOrder = 10;
            PixelSharp.Apply(_outline); PixelSharp.Apply(_body);
            _stars = new GameObject("Stars").transform;
            _stars.SetParent(transform, false);
            _stars.localPosition = new Vector3(0, -0.34f, 0); // sát chân quân, không rơi sang ô dưới
            _items = new GameObject("Items").transform;
            _items.SetParent(transform, false);
            _items.localPosition = new Vector3(0, 0.92f, 0);
        }

        private void DrawItems(ChampionInstance champion, ChampionData unused)
        {
            for (int i = _items.childCount - 1; i >= 0; i--) Destroy(_items.GetChild(i).gameObject);
            for (int i = 0; i < champion.Items.Count; i++)
            {
                var item = new GameObject("Item_" + champion.Items[i].Id, typeof(SpriteRenderer));
                item.transform.SetParent(_items, false);
                item.transform.localPosition = new Vector3((i - 1) * 0.26f, 0, 0);
                var renderer = item.GetComponent<SpriteRenderer>();
                Sprite art = TftArt.Database != null ? TftArt.Database.ItemIcon(champion.Items[i].Id) : null;
                renderer.sprite = art != null ? art : TftPlaceholderArt.Item(champion.Items[i]);
                SizeTo(renderer, 0.24f);
                renderer.color = Color.white;
                renderer.sortingOrder = 13;
                PixelSharp.Apply(renderer);
            }
        }

        /// <summary>
        /// Co sprite về bề rộng <paramref name="width"/> theo kích thước thật của ảnh: sao tạm 16 px ở PPU 100
        /// nhân 0.11 chỉ còn ~2 px trên màn nên không ai thấy số sao của tướng.
        /// </summary>
        private static void SizeTo(SpriteRenderer renderer, float width)
        {
            float native = renderer.sprite != null ? renderer.sprite.bounds.size.x : 1f;
            renderer.transform.localScale = Vector3.one * (width / Mathf.Max(0.0001f, native));
        }

        private void DrawStars(int count)
        {
            for (int i = _stars.childCount - 1; i >= 0; i--) Destroy(_stars.GetChild(i).gameObject);
            for (int i = 0; i < count; i++)
            {
                var star = new GameObject("Star", typeof(SpriteRenderer));
                star.transform.SetParent(_stars, false);
                star.transform.localPosition = new Vector3((i - (count - 1) * 0.5f) * 0.27f, 0, 0);
                var renderer = star.GetComponent<SpriteRenderer>();
                renderer.sprite = TftPlaceholderArt.Star(count == 3);
                SizeTo(renderer, 0.28f);
                renderer.color = Color.white;
                renderer.sortingOrder = 12;
                PixelSharp.Apply(renderer);
            }
        }

        private IEnumerator StarPulse()
        {
            float time = 0f;
            while (time < 0.42f)
            {
                time += Time.unscaledDeltaTime;
                float wave = Mathf.Sin(Mathf.Clamp01(time / 0.42f) * Mathf.PI);
                transform.localScale = _baseScale * (1f + wave * 0.14f);
                yield return null;
            }
            transform.localScale = _baseScale;
        }

        private IEnumerator SlideTo(Vector3 destination)
        {
            Vector3 start = transform.position;
            float elapsed = 0f;
            const float duration = 0.12f;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                transform.position = Vector3.Lerp(start, destination, Mathf.Clamp01(elapsed / duration));
                yield return null;
            }
            transform.position = destination;
        }

    }
}
