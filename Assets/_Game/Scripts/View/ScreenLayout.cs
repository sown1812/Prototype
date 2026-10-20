using UnityEngine;
using UnityEngine.UI;

namespace Game.View
{
    /// <summary>
    /// Chọn bố cục theo thiết bị. Desktop/tablet ngang giữ bố cục 1920×1080; điện thoại ngang dùng canvas
    /// tham chiếu nhỏ hơn (UI to hơn ~1.3×). Thiết bị di động mở game khi đang dọc dùng bố cục dọc 900×1600.
    /// Hướng được chốt lúc khởi động (<see cref="ChooseOrientation"/>) vì UI dựng một lần theo bố cục đó.
    /// </summary>
    public static class ScreenLayout
    {
        public static readonly Vector2 DesktopReference = new Vector2(1920, 1080);
        public static readonly Vector2 CompactReference = new Vector2(1600, 840);
        public static readonly Vector2 PortraitReference = new Vector2(900, 1600);

        /// <summary>Ép bố cục (test, preview); null = tự nhận diện thiết bị.</summary>
        public static bool? Override { get; set; }

        public static bool Compact => Override ?? IsPhone(Screen.width, Screen.height, Screen.dpi, Application.isMobilePlatform);

        /// <summary>Ép bố cục dọc (test, preview); null = theo hướng màn lúc khởi động.</summary>
        public static bool? PortraitOverride { get; set; }
        private static bool _portrait;

        /// <summary>Bố cục dọc: HUD trên, đội hình, shop và thanh thao tác xếp chồng; trận đấu hai hàng trên/dưới.</summary>
        public static bool Portrait => PortraitOverride ?? _portrait;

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
            scaler.referenceResolution = Portrait ? PortraitReference : compact ? CompactReference : DesktopReference;
            // Keep at least the full reference area visible on tall or wide screens.
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
        }

        /// <summary>Ép xoay bố cục khi hướng màn lệch bố cục (test); null = chỉ xoay trên thiết bị di động.</summary>
        public static bool? RotateOverride { get; set; }

        /// <summary>
        /// Hướng màn lệch bố cục đã dựng (trình duyệt không khoá được hướng, đang xoay dở)
        /// thì xoay cả UI 90° thay vì nhét bố cục vào màn sai chiều khiến mọi thứ teo nhỏ.
        /// </summary>
        public static bool ShouldRotate(Vector2 screen)
            => (RotateOverride ?? Application.isMobilePlatform) && (screen.y > screen.x) != Portrait;

        private static bool _releasePending;

        /// <summary>Chốt bố cục theo hướng màn lúc mở game rồi khoá hướng đó (chỉ trên di động).</summary>
        public static void ChooseOrientation()
        {
            if (!Application.isMobilePlatform) return;
            _portrait = Screen.height > Screen.width;
            if (_portrait)
            {
                Screen.autorotateToPortrait = true;
                Screen.autorotateToPortraitUpsideDown = false;
                Screen.autorotateToLandscapeLeft = false;
                Screen.autorotateToLandscapeRight = false;
                Screen.orientation = ScreenOrientation.Portrait;
                return;
            }
            Screen.autorotateToPortrait = false;
            Screen.autorotateToPortraitUpsideDown = false;
            Screen.autorotateToLandscapeLeft = true;
            Screen.autorotateToLandscapeRight = true;
            Screen.orientation = ScreenOrientation.LandscapeLeft;
            _releasePending = true;
        }

        /// <summary>Gọi mỗi frame: bố cục ngang đã nằm ngang thì cho phép lật giữa hai hướng ngang.</summary>
        public static void UpdateOrientation()
        {
            if (!_releasePending || Screen.width < Screen.height) return;
            _releasePending = false;
            Screen.orientation = ScreenOrientation.AutoRotation;
        }
    }
}
