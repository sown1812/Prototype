using System;
using UnityEngine;
using UnityEngine.UI;

namespace Game.View
{
    /// <summary>
    /// Co RectTransform vào vùng an toàn của màn hình (tai thỏ, bo góc, thanh home).
    /// Màn di động lệch hướng bố cục (web, chưa kịp xoay): xoay cả bố cục 90° cho vừa màn,
    /// đổi chiều độ phân giải tham chiếu để UI giữ đúng tỉ lệ thay vì bị teo nhỏ.
    /// </summary>
    [RequireComponent(typeof(RectTransform))]
    public sealed class SafeArea : MonoBehaviour
    {
        /// <summary>Nguồn vùng an toàn theo pixel màn hình; test có thể thay.</summary>
        public static Func<Rect> Source = () => Screen.safeArea;
        public static Func<Vector2> ScreenSize = () => new Vector2(Screen.width, Screen.height);

        private Rect _applied;
        private Vector2 _screen;
        private bool _rotated;
        private Vector2 _canvas;
        private CanvasScaler _scaler;
        private Vector2 _reference;

        public bool Rotated => _rotated;

        public static RectTransform Create(Transform parent)
        {
            var rt = Ui.Rect("SafeArea", parent).Stretch();
            var area = rt.gameObject.AddComponent<SafeArea>();
            area._scaler = parent.GetComponent<CanvasScaler>();
            if (area._scaler != null) area._reference = area._scaler.referenceResolution;
            area.Apply();
            return rt;
        }

        private void LateUpdate()
        {
            ScreenLayout.UpdateOrientation();
            Apply();
        }

        public void Apply()
        {
            var safe = Source();
            var screen = ScreenSize();
            bool rotated = ScreenLayout.ShouldRotate(screen);
            var rt = (RectTransform)transform;
            var parent = (RectTransform)rt.parent;
            // CanvasScaler đổi kích thước canvas ở Update sau khi đổi tham chiếu → theo dõi cả kích thước cha.
            var canvas = parent.rect.size;
            if (safe == _applied && screen == _screen && rotated == _rotated && canvas == _canvas) return;
            _applied = safe;
            _screen = screen;
            _rotated = rotated;
            _canvas = canvas;
            if (screen.x <= 0 || screen.y <= 0 || safe.width <= 0 || safe.height <= 0) return;

            if (_scaler != null) _scaler.referenceResolution = rotated ? new Vector2(_reference.y, _reference.x) : _reference;

            if (!rotated)
            {
                rt.localRotation = Quaternion.identity;
                rt.anchorMin = new Vector2(Mathf.Clamp01(safe.xMin / screen.x), Mathf.Clamp01(safe.yMin / screen.y));
                rt.anchorMax = new Vector2(Mathf.Clamp01(safe.xMax / screen.x), Mathf.Clamp01(safe.yMax / screen.y));
                rt.offsetMin = rt.offsetMax = Vector2.zero;
                return;
            }

            // Bố cục ngang trên màn dọc: đỉnh quay về mép phải (xoay máy ngược chiều kim đồng hồ).
            // Bố cục dọc trên màn ngang: đỉnh quay về mép trái (xoay máy về lại dọc).
            var center = new Vector2(safe.center.x / screen.x, safe.center.y / screen.y);
            rt.anchorMin = rt.anchorMax = center;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = Vector2.zero;
            rt.sizeDelta = new Vector2(safe.height / screen.y * canvas.y, safe.width / screen.x * canvas.x);
            rt.localRotation = Quaternion.Euler(0, 0, ScreenLayout.Portrait ? 90 : -90);
        }
    }
}
