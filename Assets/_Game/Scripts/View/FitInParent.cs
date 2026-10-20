using UnityEngine;

namespace Game.View
{
    /// <summary>Thu nhỏ đều một panel cố định để luôn nằm gọn trong cha (màn thấp như điện thoại ngang).</summary>
    [RequireComponent(typeof(RectTransform))]
    public sealed class FitInParent : MonoBehaviour
    {
        private float _margin = 16;

        public static void Apply(RectTransform rt, float margin = 16)
        {
            var fit = rt.GetComponent<FitInParent>();
            if (fit == null) fit = rt.gameObject.AddComponent<FitInParent>();
            fit._margin = margin;
            fit.Fit();
        }

        private void OnEnable() => Fit();
        private void LateUpdate() => Fit();

        private void Fit()
        {
            var rt = (RectTransform)transform;
            var parent = rt.parent as RectTransform;
            if (parent == null) return;
            var size = rt.rect.size;
            var room = parent.rect.size;
            if (size.x <= 0 || size.y <= 0 || room.x <= 0 || room.y <= 0) return;
            var offset = rt.anchoredPosition;
            float scale = Mathf.Min(1,
                (room.x - 2 * (_margin + Mathf.Abs(offset.x))) / size.x,
                (room.y - 2 * (_margin + Mathf.Abs(offset.y))) / size.y);
            scale = Mathf.Max(0.5f, scale);
            if (Mathf.Abs(rt.localScale.x - scale) > 0.001f) rt.localScale = new Vector3(scale, scale, 1);
        }
    }
}
