using UnityEngine;

namespace Game.View
{
    /// <summary>Nhún lên xuống nhẹ quanh vị trí gốc (quân trang trí ở màn bắt đầu).</summary>
    public sealed class IdleBob : MonoBehaviour
    {
        public float Phase;
        public float Height = 5f;
        private RectTransform _rt;
        private Vector2 _home;

        private void Awake()
        {
            _rt = (RectTransform)transform;
            _home = _rt.anchoredPosition;
        }

        private void OnDisable() { if (_rt != null) _rt.anchoredPosition = _home; }

        private void Update() =>
            _rt.anchoredPosition = _home + Vector2.up * (Mathf.Abs(Mathf.Sin(Time.unscaledTime * 2.4f + Phase)) * Height);
    }
}
