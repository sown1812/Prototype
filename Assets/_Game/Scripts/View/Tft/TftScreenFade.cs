using UnityEngine;
using UnityEngine.UI;

namespace Game.View.Tft
{
    /// <summary>
    /// Chuyển cảnh giữa các màn (UI_ROADMAP U6): một lớp tối hiện NGAY lúc đổi màn rồi mờ dần đi.
    /// Cố ý không trì hoãn việc đổi trạng thái (không "tối dần → đổi → sáng dần"): luồng menu → chuẩn bị →
    /// giao tranh → kết quả chạy y như cũ trong cùng khung hình, lớp này chỉ che khung hình đổi bố cục.
    /// Không bắt chạm (raycastTarget = false), chạy theo thời gian thực nên không phụ thuộc tạm dừng/tốc độ phát lại.
    /// Thứ tự vẽ 190: trên mọi bảng (Cài đặt 130), dưới màn khởi động (200).
    /// </summary>
    public sealed class TftScreenFade : MonoBehaviour
    {
        public const int SortingOrder = 190;

        private Image _veil;
        private float _from, _seconds, _elapsed;

        public static TftScreenFade Create(Transform safeRoot)
        {
            var root = Ui.Rect("TftScreenFade", safeRoot);
            root.Stretch();
            FullBleed.Apply(root);
            var layer = root.gameObject.AddComponent<Canvas>();
            layer.overrideSorting = true;
            layer.sortingOrder = SortingOrder;
            var fade = root.gameObject.AddComponent<TftScreenFade>();
            fade._veil = Ui.Image("Veil", root, new Color(0.02f, 0.03f, 0.05f, 0f));
            fade._veil.rectTransform.Stretch();
            fade._veil.raycastTarget = false;
            fade.enabled = false;
            return fade;
        }

        /// <summary>Hiện lớp tối ở độ đục <paramref name="startAlpha"/> rồi mờ về 0 trong <paramref name="seconds"/>.</summary>
        public void Play(float startAlpha, float seconds)
        {
            if (_veil == null) return;
            // Đang mờ dở mà có lần đổi màn mới: lấy độ đục lớn hơn, không giật sáng lên.
            _from = Mathf.Clamp01(Mathf.Max(startAlpha, CurrentAlpha));
            _seconds = Mathf.Max(0.01f, seconds);
            _elapsed = 0f;
            SetAlpha(_from);
            enabled = true;
        }

        public bool IsPlaying => enabled;

        private float CurrentAlpha => _veil != null ? _veil.color.a : 0f;

        private void Update()
        {
            _elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(_elapsed / _seconds);
            SetAlpha(_from * (1f - t * t * (3f - 2f * t)));
            if (t >= 1f) { SetAlpha(0f); enabled = false; }
        }

        private void SetAlpha(float alpha)
        {
            Color color = _veil.color;
            color.a = alpha;
            _veil.color = color;
            _veil.enabled = alpha > 0.001f;
        }
    }
}
