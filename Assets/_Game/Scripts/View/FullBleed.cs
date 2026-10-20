using UnityEngine;

namespace Game.View
{
    /// <summary>Giữ một rect phủ kín canvas gốc kể cả khi cha nằm trong SafeArea (nền, lớp tối).</summary>
    [RequireComponent(typeof(RectTransform))]
    public sealed class FullBleed : MonoBehaviour
    {
        private RectTransform _canvas;

        public static void Apply(RectTransform rt)
        {
            if (rt.GetComponent<FullBleed>() == null) rt.gameObject.AddComponent<FullBleed>().Fit();
        }

        private void OnEnable() => Fit();
        private void LateUpdate() => Fit();

        private void Fit()
        {
            var rt = (RectTransform)transform;
            var parent = rt.parent as RectTransform;
            if (parent == null) return;
            if (_canvas == null)
            {
                var canvas = GetComponentInParent<Canvas>();
                if (canvas == null) return;
                _canvas = (RectTransform)canvas.rootCanvas.transform;
            }
            var canvasRect = _canvas.rect;
            Vector2 min = parent.InverseTransformPoint(_canvas.TransformPoint(canvasRect.min));
            Vector2 max = parent.InverseTransformPoint(_canvas.TransformPoint(canvasRect.max));
            var parentRect = parent.rect;
            var offsetMin = min - parentRect.min;
            var offsetMax = max - parentRect.max;
            if (rt.anchorMin == Vector2.zero && rt.anchorMax == Vector2.one
                && (rt.offsetMin - offsetMin).sqrMagnitude < 0.01f && (rt.offsetMax - offsetMax).sqrMagnitude < 0.01f) return;
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = offsetMin;
            rt.offsetMax = offsetMax;
        }
    }
}
