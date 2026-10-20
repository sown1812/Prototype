using UnityEngine;
using UnityEngine.UI;

namespace Game.View
{
    /// <summary>
    /// Chọn bố cục theo thiết bị. Điện thoại dùng canvas tham chiếu nhỏ hơn (UI to hơn ~1.3×),
    /// bố cục gọn và luôn nằm ngang; desktop/tablet giữ bố cục 1920×1080.
    /// </summary>
    public static class ScreenLayout
    {
        public static readonly Vector2 DesktopReference = new Vector2(1920, 1080);
        public static readonly Vector2 CompactReference = new Vector2(1600, 840);

        /// <summary>Ép bố cục (test, preview); null = tự nhận diện thiết bị.</summary>
        public static bool? Override { get; set; }

        public static bool Compact => Override ?? IsPhone(Screen.width, Screen.height, Screen.dpi, Application.isMobilePlatform);

        /// <summary>Điện thoại = thiết bị di động có cạnh ngắn dưới ~3.6 inch (tablet nhỏ nhất ~4.5 inch).</summary>
        public static bool IsPhone(int width, int height, float dpi, bool mobile)
        {
            if (!mobile) return false;
            float shortSide = Mathf.Max(1, Mathf.Min(width, height));
            if (dpi > 0) return shortSide / dpi < 3.6f;
            return Mathf.Max(width, height) / shortSide > 1.85f;
        }

        public static void ConfigureScaler(CanvasScaler scaler, bool compact)
        {
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = compact ? CompactReference : DesktopReference;
            // Keep at least the full reference area visible on tall or wide screens.
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
        }

        /// <summary>Bàn cờ 5 ô + shop không đọc được ở màn dọc điện thoại → chỉ cho xoay ngang.</summary>
        public static void LockLandscape()
        {
            if (!Application.isMobilePlatform) return;
            Screen.autorotateToPortrait = false;
            Screen.autorotateToPortraitUpsideDown = false;
            Screen.autorotateToLandscapeLeft = true;
            Screen.autorotateToLandscapeRight = true;
            Screen.orientation = ScreenOrientation.AutoRotation;
        }
    }
}
