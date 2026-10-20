using System;
using UnityEngine;

namespace Game.View
{
    /// <summary>Co RectTransform vào vùng an toàn của màn hình (tai thỏ, bo góc, thanh home).</summary>
    [RequireComponent(typeof(RectTransform))]
    public sealed class SafeArea : MonoBehaviour
    {
        /// <summary>Nguồn vùng an toàn theo pixel màn hình; test có thể thay.</summary>
        public static Func<Rect> Source = () => Screen.safeArea;
        public static Func<Vector2> ScreenSize = () => new Vector2(Screen.width, Screen.height);

        private Rect _applied;
        private Vector2 _screen;

        public static RectTransform Create(Transform parent)
        {
            var rt = Ui.Rect("SafeArea", parent).Stretch();
            rt.gameObject.AddComponent<SafeArea>().Apply();
            return rt;
        }

        private void LateUpdate() => Apply();

        public void Apply()
        {
            var safe = Source();
            var screen = ScreenSize();
            if (safe == _applied && screen == _screen) return;
            _applied = safe;
            _screen = screen;
            if (screen.x <= 0 || screen.y <= 0 || safe.width <= 0 || safe.height <= 0) return;
            var rt = (RectTransform)transform;
            rt.anchorMin = new Vector2(Mathf.Clamp01(safe.xMin / screen.x), Mathf.Clamp01(safe.yMin / screen.y));
            rt.anchorMax = new Vector2(Mathf.Clamp01(safe.xMax / screen.x), Mathf.Clamp01(safe.yMax / screen.y));
            rt.offsetMin = rt.offsetMax = Vector2.zero;
        }
    }
}
