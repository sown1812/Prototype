using UnityEngine;
using UnityEngine.UI;

namespace Game.View.Tft
{
    /// <summary>
    /// Vật liệu "sharp pixel" cho pixel art vẽ ở tỉ lệ không nguyên (Resources/Shaders/SharpPixel*.shader).
    /// Camera TFT zoom tự do nên một pixel art rơi vào 1,2–2,7 px màn hình; lọc Point khi đó làm pixel to nhỏ
    /// không đều và bỏ hàng (tướng trông nhoè/bẩn, sao bị "rách"). Gắn vật liệu này cho mọi sprite nhân vật
    /// (sân, giao tranh) và ảnh nhân vật/icon trên UI. Máy không hỗ trợ shader thì giữ vật liệu mặc định.
    /// </summary>
    public static class PixelSharp
    {
        private static Material _sprite, _ui;
        private static bool _loaded;

        public static Material SpriteMaterial { get { Load(); return _sprite; } }
        public static Material UiMaterial { get { Load(); return _ui; } }

        public static SpriteRenderer Apply(SpriteRenderer renderer)
        {
            if (renderer != null && SpriteMaterial != null) renderer.sharedMaterial = _sprite;
            return renderer;
        }

        public static Image Apply(Image image)
        {
            if (image != null && UiMaterial != null) image.material = _ui;
            return image;
        }

        private static void Load()
        {
            if (_loaded) return;
            _loaded = true;
            _sprite = Make("Shaders/SharpPixelSprite");
            _ui = Make("Shaders/SharpPixelUI");
        }

        private static Material Make(string path)
        {
            var shader = Resources.Load<Shader>(path);
            if (shader == null || !shader.isSupported) return null;
            return new Material(shader) { name = shader.name, hideFlags = HideFlags.DontSave };
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reset() { _loaded = false; _sprite = _ui = null; }
    }
}
