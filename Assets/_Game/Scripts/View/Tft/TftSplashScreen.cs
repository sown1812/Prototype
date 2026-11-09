using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace Game.View.Tft
{
    /// <summary>
    /// UI_ROADMAP S0 – màn khởi động. Che khoảng đen giữa lúc scene được kích hoạt và lúc trang chủ hiện ra
    /// (trên Android còn thêm thời gian nạp shader). Không tự đo tiến độ: thanh nạp chạy theo thời gian tối
    /// thiểu rồi nhường chỗ – công việc nặng (TftDatabase, TftCatalog) đã xong trong Awake trước khi khung
    /// hình đầu tiên được vẽ, nên không có tiến độ thật nào để bám.
    /// </summary>
    public sealed class TftSplashScreen : MonoBehaviour
    {
        private RectTransform _root;
        private Text _title, _hint;
        private RectTransform _fill;

        public void Build(Transform parent)
        {
            _root = Ui.Rect("TftSplash", parent);
            _root.Stretch();
            // Trên cả bảng Tạm dừng (100) và Cài đặt (110): lúc khởi động không gì được nằm trên màn này.
            var layer = _root.gameObject.AddComponent<Canvas>();
            layer.overrideSorting = true; layer.sortingOrder = 200;
            _root.gameObject.AddComponent<GraphicRaycaster>();

            Sprite backdrop = TftArt.Ui("menu_bg");
            // menu_bg vẽ sẵn 5 bệ lục giác ở dải đáy cho tướng trưng bày của trang chủ; splash không có tướng nên
            // bệ trơ ra như lỗi. Cắt bỏ dải đáy (uvRect), chỉ giữ trời, lâu đài và cờ.
            Graphic background;
            if (backdrop != null)
            {
                var raw = new GameObject("Backdrop", typeof(RectTransform), typeof(RawImage)).GetComponent<RawImage>();
                raw.transform.SetParent(_root, false);
                raw.texture = backdrop.texture;
                Rect r = backdrop.textureRect; float w = backdrop.texture.width, h = backdrop.texture.height;
                const float cut = .2f;
                raw.uvRect = new Rect(r.x / w, (r.y + r.height * cut) / h, r.width / w, r.height * (1 - cut) / h);
                raw.raycastTarget = false;
                background = raw;
            }
            else background = Ui.Image("Backdrop", _root, PixelUi.Navy);
            background.rectTransform.Stretch();
            FullBleed.Apply(background.rectTransform);
            // Phủ tối để chữ vàng nổi trên nền cảnh; nền trơn thì không cần.
            if (backdrop != null) Ui.Image("Dim", _root, PixelUi.OverlayScrim).rectTransform.Stretch();

            // U0: cỡ chữ theo vai trò (PixelUi.Size) thay vì số cứng – ScreenTitle tự xuống 36 ở màn compact.
            _title = PixelUi.Label("Title", _root, "", PixelUi.TextRole.ScreenTitle, PixelUi.GoldBright);
            _title.rectTransform.Place(0.5f, 0.5f, new Vector2(0, 70), new Vector2(1100, 90));
            PixelUi.PixelShadow(_title);

            _hint = PixelUi.Label("Hint", _root, "", PixelUi.TextRole.Caption, PixelUi.MutedInk);
            _hint.rectTransform.Place(0.5f, 0.5f, new Vector2(0, -36), new Vector2(620, 34));

            var track = Ui.Surface("Track", _root, new Color(0, 0, 0, .6f));
            track.rectTransform.Place(0.5f, 0.5f, new Vector2(0, -78), new Vector2(460, 16));
            var fill = Ui.Surface("Fill", track.transform, PixelUi.Gold);
            fill.rectTransform.anchorMin = Vector2.zero; fill.rectTransform.anchorMax = new Vector2(0, 1);
            fill.rectTransform.pivot = new Vector2(0, .5f);
            fill.rectTransform.offsetMin = new Vector2(3, 3); fill.rectTransform.offsetMax = new Vector2(3, -3);
            _fill = fill.rectTransform;

            Localization.Changed += RefreshLanguage;
            RefreshLanguage();
            SetProgress(0f);
        }

        private void OnDestroy() => Localization.Changed -= RefreshLanguage;

        private void RefreshLanguage()
        {
            if (_title == null) return;
            bool vi = Localization.Language == GameLanguage.Vietnamese;
            _title.text = GameTitle.Display; // tên riêng, không dịch – xem GameTitle
            _hint.text = vi ? "Đang tải…" : "Loading…";
        }

        public void SetProgress(float value)
        {
            if (_fill == null) return;
            _fill.anchorMax = new Vector2(Mathf.Clamp01(value), 1);
        }

        public void Hide() { if (_root != null) _root.gameObject.SetActive(false); }

        /// <summary>Giữ màn khởi động ít nhất <paramref name="seconds"/> rồi gọi <paramref name="done"/>.</summary>
        public IEnumerator Run(float seconds, Action done)
        {
            float elapsed = 0f;
            while (elapsed < seconds)
            {
                elapsed += Time.unscaledDeltaTime;
                SetProgress(elapsed / seconds);
                yield return null;
            }
            SetProgress(1f);
            Hide();
            done?.Invoke();
        }
    }
}
