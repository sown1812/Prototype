using System;
using UnityEngine;
using UnityEngine.UI;

namespace Game.View
{
    /// <summary>Hàm tiện ích dựng uGUI bằng code (không cần prefab).</summary>
    public static class Ui
    {
        /// <summary>
        /// Nunito – nét tròn kiểu game nhưng chữ mở, dễ đọc ở cỡ nhỏ và đủ chỗ cho dấu tiếng Việt chồng (ộ, ẵ, ử).
        /// Thân chữ dùng Bold để nổi trên nền ảnh; nhấn mạnh dùng ExtraBold (Data/Resources/Fonts, OFL).
        /// </summary>
        public const string RegularFontPath = "Fonts/Nunito-Bold";
        public const string BoldFontPath = "Fonts/Nunito-ExtraBold";
        private static Font _font;
        private static Font _boldFont;
        private static Sprite _rounded;
        private static Sprite _ellipse;

        public static Font Font
        {
            get
            {
                if (_font == null) _font = Resources.Load<Font>(RegularFontPath) ?? Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                return _font;
            }
        }

        public static readonly Color Dark = new Color(0.15f, 0.20f, 0.23f);
        public static readonly Color Muted = new Color(0.36f, 0.40f, 0.40f);
        public static readonly Color Paper = new Color(0.99f, 0.97f, 0.91f);
        public static readonly Color Panel = new Color(0.14f, 0.20f, 0.23f, 0.96f);
        public static readonly Color Wood = new Color(0.20f, 0.13f, 0.09f, 0.97f);
        public static readonly Color WoodRaised = new Color(0.31f, 0.22f, 0.14f, 0.98f);
        public static readonly Color OnWood = new Color(1f, 0.95f, 0.82f);
        public static readonly Color OnWoodMuted = new Color(0.81f, 0.73f, 0.60f);
        public static readonly Color Accent = new Color(0.16f, 0.43f, 0.38f);
        public static readonly Color Secondary = new Color(0.28f, 0.40f, 0.53f);
        public static readonly Color Slot = new Color(1f, 1f, 1f, 0.12f);
        public static readonly Color Highlight = new Color(1f, 0.85f, 0.2f);
        public static readonly Color AttackColor = new Color(0.95f, 0.55f, 0.15f);
        public static readonly Color HealthColor = new Color(0.9f, 0.2f, 0.25f);
        public static readonly Color Gold = new Color(1f, 0.82f, 0.2f);
        public static readonly Color Good = new Color(0.4f, 0.9f, 0.4f);
        public static readonly Color Bad = new Color(1f, 0.35f, 0.35f);

        private static readonly Color[] TierColors =
        {
            new Color(0.40f, 0.48f, 0.45f), new Color(0.27f, 0.51f, 0.39f),
            new Color(0.24f, 0.46f, 0.66f), new Color(0.52f, 0.36f, 0.67f),
            new Color(0.73f, 0.39f, 0.22f), new Color(0.65f, 0.49f, 0.14f)
        };

        public static Color TierColor(int tier) => TierColors[Mathf.Clamp(tier - 1, 0, TierColors.Length - 1)];

        public static Image Background(string name, Transform parent, Sprite sprite, Color fallback)
        {
            var image = Rect(name, parent).gameObject.AddComponent<BackdropImage>();
            image.sprite = sprite;
            image.color = sprite != null ? Color.white : fallback;
            image.raycastTarget = false;
            image.rectTransform.Stretch();
            return image;
        }

        public static void Elevate(Graphic graphic, float distance = 5f)
        {
            var shadow = graphic.gameObject.AddComponent<Shadow>();
            shadow.effectColor = new Color(0.04f, 0.10f, 0.09f, 0.22f);
            shadow.effectDistance = new Vector2(0, -distance);
            shadow.useGraphicAlpha = true;
        }

        /// <summary>
        /// Đánh dấu lựa chọn đang bật. Bản cũ chỉ viền 2 px màu <see cref="Accent"/> (xanh rêu sẫm) – trên
        /// nền nút navy sẫm thì gần như không thấy, nhìn ảnh không biết đang chọn Dễ hay Khó. Nay viền vàng
        /// <see cref="Highlight"/> dày 3 px, cộng một gạch vàng dưới đáy nút để đọc được cả khi ảnh bị thu nhỏ.
        /// </summary>
        public static void Focus(Graphic graphic, bool selected)
        {
            var outline = graphic.GetComponent<Outline>();
            if (outline == null) outline = graphic.gameObject.AddComponent<Outline>();
            outline.effectColor = Highlight;
            outline.effectDistance = new Vector2(3, -3);
            if (outline.enabled != selected) outline.enabled = selected;

            Transform existing = graphic.transform.Find("FocusBar");
            if (existing == null)
            {
                var bar = Image("FocusBar", graphic.transform, Highlight);
                bar.raycastTarget = false;
                bar.rectTransform.anchorMin = new Vector2(0, 0);
                bar.rectTransform.anchorMax = new Vector2(1, 0);
                bar.rectTransform.offsetMin = new Vector2(8, 5);
                bar.rectTransform.offsetMax = new Vector2(-8, 9);
                existing = bar.transform;
            }
            if (existing.gameObject.activeSelf != selected) existing.gameObject.SetActive(selected);
        }

        public static void Emphasize(Text text)
        {
            if (_boldFont == null) _boldFont = Resources.Load<Font>(BoldFontPath);
            text.font = _boldFont != null ? _boldFont : Font;
            text.fontStyle = _boldFont != null ? FontStyle.Normal : FontStyle.Bold;
        }

        private static Sprite _skinSurface, _skinButton, _skinFrame;
        private static float _skinScale = 1f;

        /// <summary>
        /// Skin pixel (màn TFT): Surface/Button/ParchmentPanel dùng sprite 9-slice trung tính (tô màu bằng Image.color)
        /// thay hình bo góc mượt. Truyền null để trả về kiểu cũ.
        /// </summary>
        public static void SetSkin(Sprite surface, Sprite button, Sprite frame, float pixelScale)
        {
            _skinSurface = surface;
            _skinButton = button;
            _skinFrame = frame;
            _skinScale = Mathf.Max(1f, pixelScale);
        }

        /// <summary>
        /// Viền 9-slice vẽ CHỒNG lên nút của skin pixel (không bị Image.color của nút nhân vào, nên vẫn vàng dù nút
        /// tô xanh ngọc, xám xanh hay vàng). Null = không viền (màn kiểu cũ).
        /// </summary>
        public static Sprite ButtonRim;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        public static void ClearSkin() { SetSkin(null, null, null, 1f); ButtonRim = null; }

        private static Image SkinImage(string name, Transform parent, Color color, Sprite sprite)
        {
            var image = Image(name, parent, color, sprite);
            image.type = UnityEngine.UI.Image.Type.Sliced;
            image.preserveAspect = false;
            image.pixelsPerUnitMultiplier = 1f / _skinScale;
            return image;
        }

        public static Image Surface(string name, Transform parent, Color color)
        {
            if (_skinSurface != null) return SkinImage(name, parent, color, _skinSurface);
            if (_rounded == null)
            {
                const int size = 64;
                const float radius = 16;
                var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
                texture.name = "UI rounded surface";
                texture.wrapMode = TextureWrapMode.Clamp;
                texture.filterMode = FilterMode.Bilinear;
                var pixels = new Color[size * size];
                for (int y = 0; y < size; y++)
                    for (int x = 0; x < size; x++)
                    {
                        float dx = Mathf.Max(Mathf.Abs(x + 0.5f - size / 2f) - (size / 2f - radius), 0);
                        float dy = Mathf.Max(Mathf.Abs(y + 0.5f - size / 2f) - (size / 2f - radius), 0);
                        pixels[y * size + x] = new Color(1, 1, 1, Mathf.Clamp01(radius - Mathf.Sqrt(dx * dx + dy * dy) + 0.5f));
                    }
                texture.SetPixels(pixels);
                texture.Apply(false, true);
                _rounded = Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100, 0,
                    SpriteMeshType.FullRect, new Vector4(radius, radius, radius, radius));
            }
            return Image(name, parent, color, _rounded);
        }

        private static Sprite _ring;

        /// <summary>
        /// Panel giấy da trong khung gỗ (menu, phòng chờ, kết quả, xếp hạng, cài đặt…): nền kem giữ chữ tối dễ đọc,
        /// viền gỗ cùng tông thanh thao tác để mọi màn cùng một chất liệu.
        /// </summary>
        public static Image ParchmentPanel(string name, Transform parent)
        {
            var panel = Surface(name, parent, Paper);
            if (_skinFrame != null)
            {
                var pixelFrame = SkinImage("WoodFrame", panel.transform, Color.white, _skinFrame);
                pixelFrame.raycastTarget = false;
                pixelFrame.rectTransform.Stretch();
                pixelFrame.rectTransform.offsetMin = new Vector2(-12, -12);
                pixelFrame.rectTransform.offsetMax = new Vector2(12, 12);
                return panel;
            }
            if (_ring == null)
            {
                const int size = 64;
                const float radius = 22, thickness = 11;
                var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
                texture.name = "UI wood ring";
                texture.wrapMode = TextureWrapMode.Clamp;
                texture.filterMode = FilterMode.Bilinear;
                var pixels = new Color[size * size];
                for (int y = 0; y < size; y++)
                    for (int x = 0; x < size; x++)
                    {
                        float outer = RoundedDistance(x, y, size, radius, 0);
                        float inner = RoundedDistance(x, y, size, radius - thickness, thickness);
                        float alpha = Mathf.Clamp01(-outer + 0.5f) * Mathf.Clamp01(inner + 0.5f);
                        pixels[y * size + x] = new Color(1f, 1f, 1f, alpha);
                    }
                texture.SetPixels(pixels);
                texture.Apply(false, true);
                _ring = Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100, 0,
                    SpriteMeshType.FullRect, new Vector4(radius, radius, radius, radius));
            }
            var frame = Image("WoodFrame", panel.transform, WoodRaised, _ring);
            frame.type = UnityEngine.UI.Image.Type.Sliced;
            frame.raycastTarget = false;
            frame.rectTransform.Stretch();
            frame.rectTransform.offsetMin = new Vector2(-9, -9);
            frame.rectTransform.offsetMax = new Vector2(9, 9);
            return panel;
        }

        /// <summary>Khoảng cách có dấu tới mép hình chữ nhật bo góc (âm = bên trong), inset tính từ mép ảnh.</summary>
        private static float RoundedDistance(int x, int y, int size, float radius, float inset)
        {
            float half = size / 2f - inset;
            float px = Mathf.Abs(x + 0.5f - size / 2f) - (half - radius);
            float py = Mathf.Abs(y + 0.5f - size / 2f) - (half - radius);
            float outside = new Vector2(Mathf.Max(px, 0), Mathf.Max(py, 0)).magnitude;
            return outside + Mathf.Min(Mathf.Max(px, py), 0) - radius;
        }

        /// <summary>Nền gỗ sẫm dùng chung cho thanh thao tác, dải người chơi và bong bóng thông tin.</summary>
        public static Image WoodSurface(string name, Transform parent)
        {
            var surface = Surface(name, parent, Wood);
            var rim = Image("WoodRim", surface.transform, new Color(0.80f, 0.58f, 0.29f, 0.50f));
            rim.raycastTarget = false;
            rim.rectTransform.anchorMin = new Vector2(0, 1);
            rim.rectTransform.anchorMax = Vector2.one;
            rim.rectTransform.offsetMin = new Vector2(14, -3);
            rim.rectTransform.offsetMax = new Vector2(-14, -1);
            var edge = Image("WoodEdge", surface.transform, new Color(0.05f, 0.03f, 0.02f, 0.65f));
            edge.raycastTarget = false;
            edge.rectTransform.anchorMin = Vector2.zero;
            edge.rectTransform.anchorMax = new Vector2(1, 0);
            edge.rectTransform.offsetMin = new Vector2(14, 1);
            edge.rectTransform.offsetMax = new Vector2(-14, 4);
            return surface;
        }

        public static Image Ellipse(string name, Transform parent, Color color)
        {
            if (_ellipse == null)
            {
                const int size = 64;
                var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
                texture.name = "Soft ellipse";
                texture.wrapMode = TextureWrapMode.Clamp;
                var pixels = new Color[size * size];
                for (int y = 0; y < size; y++)
                    for (int x = 0; x < size; x++)
                    {
                        float r = new Vector2((x + 0.5f) / size * 2 - 1, (y + 0.5f) / size * 2 - 1).magnitude;
                        pixels[y * size + x] = new Color(1, 1, 1, Mathf.Clamp01((1 - r) * 4));
                    }
                texture.SetPixels(pixels);
                texture.Apply(false, true);
                _ellipse = Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100);
            }
            var image = Image(name, parent, color, _ellipse);
            image.preserveAspect = false;
            image.raycastTarget = false;
            return image;
        }

        public static Text LocalizedText(string name, Transform parent, string key, int size, Color color, TextAnchor anchor = TextAnchor.MiddleCenter)
        {
            var text = Text(name, parent, Localization.Get(key), size, color, anchor);
            LocalizedLabel.Bind(text, () => Localization.Get(key));
            return text;
        }

        public static void Localize(Button button, Func<string> value) => LocalizedLabel.Bind(button.GetComponentInChildren<Text>(), value);

        public static RectTransform Rect(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.layer = 5; // UI
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            return rt;
        }

        /// <summary>Đặt RectTransform theo anchor tâm (anchor = pivot = (ax, ay)).</summary>
        public static RectTransform Place(this RectTransform rt, float ax, float ay, Vector2 pos, Vector2 size)
        {
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(ax, ay);
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            return rt;
        }

        public static RectTransform Stretch(this RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
            return rt;
        }

        public static Image Image(string name, Transform parent, Color color, Sprite sprite = null)
        {
            var img = Rect(name, parent).gameObject.AddComponent<Image>();
            img.color = color;
            if (sprite != null)
            {
                img.sprite = sprite;
                img.type = sprite.border.sqrMagnitude > 0 ? UnityEngine.UI.Image.Type.Sliced : UnityEngine.UI.Image.Type.Simple;
                img.preserveAspect = sprite.border.sqrMagnitude <= 0;
            }
            return img;
        }

        public static Text Text(string name, Transform parent, string value, int size, Color color, TextAnchor anchor = TextAnchor.MiddleCenter)
        {
            var t = Rect(name, parent).gameObject.AddComponent<Text>();
            t.font = Font;
            t.text = value;
            t.fontSize = size;
            t.color = color;
            t.alignment = anchor;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            // Overflow: ô thấp hơn dòng chữ vài px thì chữ vẫn hiện (Truncate xoá mất cả dòng).
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.supportRichText = false;
            t.raycastTarget = false;
            return t;
        }

        public static Button Button(string name, Transform parent, string label, Color color, Action onClick, Sprite sprite = null)
        {
            bool pixel = sprite == null && _skinButton != null;
            var img = pixel ? SkinImage(name, parent, color, _skinButton)
                : sprite != null ? Image(name, parent, color, sprite) : Surface(name, parent, color);
            // Scale the source borders to fit short controls without stretching the artwork.
            if (sprite != null && sprite.border.sqrMagnitude > 0) img.pixelsPerUnitMultiplier = 4f;
            img.preserveAspect = false;
            Elevate(img, 3f);
            if (pixel && ButtonRim != null)
            {
                var rim = Image("Rim", img.transform, Color.white, ButtonRim);
                rim.type = UnityEngine.UI.Image.Type.Sliced;
                rim.pixelsPerUnitMultiplier = 1f / _skinScale;
                rim.raycastTarget = false;
                rim.rectTransform.Stretch();
            }
            var btn = img.gameObject.AddComponent<Button>();
            btn.targetGraphic = img;
            btn.onClick.AddListener(Feel.Click);
            if (onClick != null) btn.onClick.AddListener(() => onClick());
            var t = Text("Label", img.transform, label, 30, Color.white);
            t.rectTransform.Stretch();
            t.rectTransform.offsetMin = new Vector2(16, 8);
            t.rectTransform.offsetMax = new Vector2(-16, -8);
            t.resizeTextForBestFit = true;
            t.verticalOverflow = VerticalWrapMode.Truncate; // Best Fit chỉ co chữ khi bị cắt
            t.resizeTextMinSize = 22;
            t.resizeTextMaxSize = 28;
            Emphasize(t);
            if (pixel)
            {
                var hard = t.gameObject.AddComponent<Shadow>();
                hard.effectColor = new Color(0.07f, 0.05f, 0.12f, 0.85f);
                hard.effectDistance = new Vector2(2, -2);
            }
            var colors = btn.colors;
            colors.highlightedColor = new Color(1.12f, 1.12f, 1.12f);
            colors.pressedColor = new Color(0.76f, 0.76f, 0.76f);
            colors.selectedColor = Color.white;
            colors.disabledColor = new Color(0.7f, 0.7f, 0.7f, 0.55f);
            colors.fadeDuration = 0.12f;
            btn.colors = colors;
            return btn;
        }

        public static void Outline(Graphic g)
        {
            var o = g.gameObject.AddComponent<Outline>();
            o.effectColor = new Color(0, 0, 0, 0.45f);
            o.effectDistance = new Vector2(1, -1);
        }

        /// <summary>Viền chữ đậm + bóng – chữ nổi đọc được trên nền ảnh sáng (số sát thương, kỹ năng).</summary>
        public static void Stroke(Text text)
        {
            var o = text.gameObject.AddComponent<Outline>();
            o.effectColor = new Color(0.06f, 0.09f, 0.10f, 0.92f);
            o.effectDistance = new Vector2(2, -2);
            var s = text.gameObject.AddComponent<Shadow>();
            s.effectColor = new Color(0.06f, 0.09f, 0.10f, 0.55f);
            s.effectDistance = new Vector2(0, -4);
        }

        public static readonly Color PlateColor = new Color(0.07f, 0.13f, 0.15f, 0.68f);

        /// <summary>
        /// Nhãn đặt trên nền ảnh: chữ trắng trên viên bo góc tối mờ, rộng theo nội dung.
        /// Trả về Text (tên <paramref name="name"/>); đặt vị trí bằng <c>text.transform.parent</c> (tên name + "Plate").
        /// </summary>
        public static Text Plate(string name, Transform parent, Func<string> value, int size)
        {
            var plate = Surface(name + "Plate", parent, PlateColor);
            plate.raycastTarget = false;
            var layout = plate.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.padding = new RectOffset(size * 3 / 4, size * 3 / 4, size / 4, size / 4);
            layout.childControlWidth = layout.childControlHeight = true;
            layout.childForceExpandWidth = layout.childForceExpandHeight = false;
            var fit = plate.gameObject.AddComponent<ContentSizeFitter>();
            fit.horizontalFit = fit.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            var text = Text(name, plate.transform, value(), size, Color.white);
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            Emphasize(text);
            LocalizedLabel.Bind(text, value);
            return text;
        }

        /// <summary>RectTransform của viên nền quanh Text tạo bởi <see cref="Plate"/>.</summary>
        public static RectTransform PlateRect(Text text) => (RectTransform)text.transform.parent;

        public static void SetLabel(this Button b, string label)
        {
            var t = b.GetComponentInChildren<Text>();
            if (t != null) t.text = label;
        }
    }
}
