using UnityEngine;

namespace Game.View.Tft
{
    /// <summary>
    /// Thay Pixel Perfect Camera ở scene TFT: luôn hiện trọn vùng thiết kế 20×11.25 đơn vị (960×540 px art ở 48 px/đơn vị)
    /// ở mọi độ phân giải. Pixel Perfect Camera chỉ zoom theo bội số nguyên nên khung nhìn nhảy theo màn hình và in cảnh báo đỏ
    /// khi màn nhỏ hơn 960×540 hoặc có cạnh lẻ. Ở 1920×1080, 1 đơn vị = 96 px = đúng 1:1 với art mật độ 2x.
    /// Chỉ đổi orthographicSize trong Update; TftPrepController.LateUpdate vẫn dời camera theo HUD như cũ.
    /// </summary>
    [DefaultExecutionOrder(-100)]
    public sealed class TftCameraFit : MonoBehaviour
    {
        public const float DesignWidth = 20f;
        public const float DesignHeight = 11.25f;

        private Camera _camera;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void AttachInTftScene()
        {
            if (Object.FindFirstObjectByType<TftPrepController>() == null) return;
            Camera cam = Camera.main;
            if (cam != null && cam.GetComponent<TftCameraFit>() == null) cam.gameObject.AddComponent<TftCameraFit>();
        }

        private void Awake()
        {
            _camera = GetComponent<Camera>();
            // Tắt theo tên để View không phải tham chiếu assembly URP 2D; OnGUI cảnh báo chỉ chạy khi component bật.
            foreach (var behaviour in GetComponents<MonoBehaviour>())
                if (behaviour != null && behaviour.GetType().Name == "PixelPerfectCamera") behaviour.enabled = false;
            _camera.rect = new Rect(0f, 0f, 1f, 1f);
            Fit();
        }

        private void Update() => Fit();

        private void Fit()
        {
            if (_camera == null || !_camera.orthographic || _camera.pixelHeight <= 0) return;
            float aspect = _camera.pixelWidth / (float)_camera.pixelHeight;
            // Màn rộng hơn 16:9 lộ thêm hai bên, màn cao hơn (tablet) lộ thêm trên dưới; arena_bg chừa sẵn phần dư.
            _camera.orthographicSize = Mathf.Max(DesignHeight * 0.5f, DesignWidth * 0.5f / aspect);
        }
    }
}
