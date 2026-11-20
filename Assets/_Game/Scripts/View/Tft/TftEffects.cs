using UnityEngine;
using UnityEngine.UI;

namespace Game.View.Tft
{
    /// <summary>
    /// Hiệu ứng trang trí dùng chung cho trang chủ và màn tổng kết. Tất cả chạy theo thời gian KHÔNG co giãn
    /// (<see cref="Time.unscaledDeltaTime"/>) để vẫn chuyển động khi ván đang tạm dừng, và không tạo
    /// <c>Texture2D</c> mới mỗi lần dựng màn (sprite sinh bằng code được cache).
    /// </summary>
    public static class TftEffects
    {
        private static Sprite _rays, _vignette, _fade;

        /// <summary>
        /// Chùm tia sáng toả từ tâm (12 tia, mờ dần ra ngoài). Đặt phía sau biểu tượng chiến thắng và quay chậm
        /// bằng <see cref="TftSpin"/>.
        /// </summary>
        public static Sprite Rays
        {
            get
            {
                if (_rays != null) return _rays;
                const int n = 256, rays = 12;
                var texture = new Texture2D(n, n, TextureFormat.RGBA32, false)
                {
                    name = "TFT sunburst", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear
                };
                var pixels = new Color[n * n];
                for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float dx = (x + .5f) / n * 2f - 1f, dy = (y + .5f) / n * 2f - 1f;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    float angle = Mathf.Atan2(dy, dx);
                    // Sóng tam giác theo góc: tia sáng đầy ở giữa, tắt hẳn ở khe.
                    float wave = Mathf.Abs(Mathf.Repeat(angle / (2f * Mathf.PI) * rays, 1f) - .5f) * 2f;
                    float ray = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((.62f - wave) * 5f));
                    float fall = Mathf.Clamp01(1f - r);
                    float core = Mathf.Clamp01(r * 5f); // không có tia ngay giữa: biểu tượng che chỗ đó
                    pixels[y * n + x] = new Color(1f, 1f, 1f, ray * fall * fall * core);
                }
                texture.SetPixels(pixels);
                texture.Apply(false, true);
                _rays = Sprite.Create(texture, new Rect(0, 0, n, n), new Vector2(.5f, .5f), 100f);
                return _rays;
            }
        }

        /// <summary>Quầng tối dần về bốn mép (trong suốt ở giữa) – dìm nền cho chữ nổi lên, như phủ tối của game gốc.</summary>
        public static Sprite Vignette
        {
            get
            {
                if (_vignette != null) return _vignette;
                const int n = 128;
                var texture = new Texture2D(n, n, TextureFormat.RGBA32, false)
                {
                    name = "TFT vignette", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear
                };
                var pixels = new Color[n * n];
                for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float dx = (x + .5f) / n * 2f - 1f, dy = (y + .5f) / n * 2f - 1f;
                    float edge = Mathf.Max(Mathf.Abs(dx), Mathf.Abs(dy) * .9f);
                    pixels[y * n + x] = new Color(1f, 1f, 1f, Mathf.Pow(Mathf.Clamp01((edge - .35f) / .65f), 1.6f));
                }
                texture.SetPixels(pixels);
                texture.Apply(false, true);
                _vignette = Sprite.Create(texture, new Rect(0, 0, n, n), new Vector2(.5f, .5f), 100f);
                return _vignette;
            }
        }

        /// <summary>Dải dọc: đặc ở ĐỈNH, trong suốt ở ĐÁY. Dùng cho thanh trên cùng của trang chủ (lật ngược bằng scale y = −1 nếu cần dải đáy).</summary>
        public static Sprite TopFade
        {
            get
            {
                if (_fade != null) return _fade;
                const int n = 32;
                var texture = new Texture2D(1, n, TextureFormat.RGBA32, false)
                {
                    name = "TFT top fade", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear
                };
                for (int y = 0; y < n; y++) texture.SetPixel(0, y, new Color(1f, 1f, 1f, Mathf.Pow((y + 1f) / n, 1.5f)));
                texture.Apply(false, true);
                _fade = Sprite.Create(texture, new Rect(0, 0, 1, n), new Vector2(.5f, .5f), 100f);
                return _fade;
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reset() { _rays = _vignette = _fade = null; }
    }

    /// <summary>Quay đều quanh tâm (độ/giây) – chùm tia sáng sau biểu tượng chiến thắng.</summary>
    public sealed class TftSpin : MonoBehaviour
    {
        public float DegreesPerSecond = 9f;
        private void Update() => transform.Rotate(0f, 0f, DegreesPerSecond * Time.unscaledDeltaTime);
    }

    /// <summary>Làm một <see cref="Graphic"/> "thở": alpha dao động mượt giữa <see cref="MinAlpha"/> và <see cref="MaxAlpha"/> (nhân với alpha gốc).</summary>
    [RequireComponent(typeof(Graphic))]
    public sealed class TftPulse : MonoBehaviour
    {
        public float MinAlpha = .5f, MaxAlpha = 1f, Speed = 1.5f;
        private Graphic _graphic;

        private void Awake() => _graphic = GetComponent<Graphic>();

        private void LateUpdate()
        {
            if (_graphic == null) return;
            // Chỉ đặt hệ số alpha qua CanvasRenderer: màu do người gọi gán (đổi theo cấp danh hiệu) không bị ghi đè.
            float wave = .5f + .5f * Mathf.Sin(Time.unscaledTime * Speed * 2f);
            _graphic.canvasRenderer.SetAlpha(Mathf.Lerp(MinAlpha, MaxAlpha, wave));
        }
    }

    /// <summary>
    /// Đom đóm bay lơ lửng trên nền trang chủ (game gốc cũng có hạt sáng trôi). Hạt là hình vuông nhỏ – hợp
    /// pixel art – nhấp nháy theo sin; vị trí neo theo tỉ lệ nên đúng ở mọi kích thước màn.
    /// </summary>
    public sealed class TftFireflies : MonoBehaviour
    {
        private sealed class Fly { public RectTransform Rect; public Image Image; public Vector2 Home; public float Phase, Speed, Reach; }

        private readonly System.Collections.Generic.List<Fly> _flies = new System.Collections.Generic.List<Fly>();

        public static TftFireflies Create(Transform parent, int count, Color color, int seed = 7)
        {
            var area = Ui.Rect("Fireflies", parent);
            area.Stretch();
            var effect = area.gameObject.AddComponent<TftFireflies>();
            var random = new System.Random(seed);
            for (int i = 0; i < count; i++)
            {
                var dot = Ui.Image("Fly" + i, area, color);
                dot.raycastTarget = false;
                float size = random.Next(2, 4) * PixelUi.Scale;
                dot.rectTransform.anchorMin = dot.rectTransform.anchorMax = Vector2.zero;
                dot.rectTransform.sizeDelta = new Vector2(size, size);
                effect._flies.Add(new Fly
                {
                    Rect = dot.rectTransform, Image = dot,
                    Home = new Vector2((float)random.NextDouble(), .08f + (float)random.NextDouble() * .8f),
                    Phase = (float)random.NextDouble() * 6.28f,
                    Speed = .4f + (float)random.NextDouble() * .7f,
                    Reach = 14f + (float)random.NextDouble() * 30f,
                });
            }
            effect.Update();
            return effect;
        }

        private void Update()
        {
            var bounds = ((RectTransform)transform).rect;
            float t = Time.unscaledTime;
            foreach (var fly in _flies)
            {
                float a = t * fly.Speed + fly.Phase;
                fly.Rect.anchoredPosition = new Vector2(fly.Home.x * bounds.width + Mathf.Sin(a) * fly.Reach,
                    fly.Home.y * bounds.height + Mathf.Cos(a * 1.3f) * fly.Reach * .7f);
                var c = fly.Image.color; c.a = .25f + .6f * Mathf.Abs(Mathf.Sin(a * 1.7f)); fly.Image.color = c;
            }
        }
    }

    /// <summary>
    /// Mưa giấy màu rơi trên màn Chiến thắng. Các mảnh được tạo một lần rồi quay vòng lên đỉnh khi rơi hết;
    /// khung hình đầu đã rải đều theo chiều cao nên ảnh chụp tĩnh cũng thấy đầy đủ.
    /// </summary>
    public sealed class TftConfetti : MonoBehaviour
    {
        private sealed class Piece { public RectTransform Rect; public float X, Y, Fall, Sway, Phase, Spin; }

        private static readonly Color[] Palette =
        {
            new Color(1f, .83f, .32f), new Color(1f, .95f, .75f), new Color(.38f, .82f, .93f),
            new Color(.95f, .42f, .38f), new Color(.52f, .87f, .45f), new Color(.80f, .55f, .95f),
        };

        private readonly System.Collections.Generic.List<Piece> _pieces = new System.Collections.Generic.List<Piece>();
        private RectTransform _area;

        public static TftConfetti Create(Transform parent, int count, int seed = 11)
        {
            var area = Ui.Rect("Confetti", parent);
            area.Stretch();
            var effect = area.gameObject.AddComponent<TftConfetti>();
            effect._area = area;
            var random = new System.Random(seed);
            for (int i = 0; i < count; i++)
            {
                var piece = Ui.Image("Piece" + i, area, Palette[random.Next(Palette.Length)]);
                piece.raycastTarget = false;
                float w = random.Next(3, 6) * PixelUi.Scale, h = random.Next(2, 4) * PixelUi.Scale;
                piece.rectTransform.anchorMin = piece.rectTransform.anchorMax = Vector2.zero;
                piece.rectTransform.sizeDelta = new Vector2(w, h);
                effect._pieces.Add(new Piece
                {
                    Rect = piece.rectTransform,
                    X = (float)random.NextDouble(), Y = (float)random.NextDouble(),
                    Fall = .10f + (float)random.NextDouble() * .12f,
                    Sway = 12f + (float)random.NextDouble() * 28f,
                    Phase = (float)random.NextDouble() * 6.28f,
                    Spin = (random.NextDouble() < .5 ? -1f : 1f) * (60f + (float)random.NextDouble() * 200f),
                });
            }
            effect.Place(0f);
            return effect;
        }

        private void Update() => Place(Time.unscaledDeltaTime);

        private void Place(float dt)
        {
            if (_area == null) return;
            var bounds = _area.rect;
            foreach (var piece in _pieces)
            {
                piece.Y -= piece.Fall * dt; // Y chuẩn hoá: 1 = đỉnh, 0 = đáy
                if (piece.Y < -.05f) piece.Y += 1.1f;
                piece.Rect.anchoredPosition = new Vector2(
                    piece.X * bounds.width + Mathf.Sin(Time.unscaledTime * 1.6f + piece.Phase) * piece.Sway,
                    piece.Y * bounds.height);
                piece.Rect.localEulerAngles = new Vector3(0f, 0f, Time.unscaledTime * piece.Spin);
            }
        }
    }
}
