using System;
using UnityEngine;
using UnityEngine.UI;

namespace Game.View.Tft
{
    /// <summary>Small uGUI factory for the TFT pixel skin, with readable flat-color fallbacks.</summary>
    public static class PixelUi
    {
        /// <summary>Một pixel art = 2 đơn vị canvas (canvas 1920×1080 = thế giới 960×540 ×2).</summary>
        public const float Scale = 2f;

        public static readonly Color[] CostColors =
        {
            Color.clear,
            Parse("#8b9bb4"), Parse("#63c74d"), Parse("#0099db"), Parse("#b55088"), Parse("#feae34")
        };

        public static readonly Color Ink = Parse("#e8edf3");
        public static readonly Color MutedInk = Parse("#9aa9bd");
        public static readonly Color Navy = Parse("#111827");
        public static readonly Color NavyRaised = Parse("#1b2940");
        public static readonly Color Gold = Parse("#d8a938");
        public static readonly Color GoldBright = Parse("#ffe08a");
        public static readonly Color Cyan = Parse("#38b8c7");

        // ---------------- token bổ sung (UI_ROADMAP 2.3, U0) ----------------
        // Thêm màu = thêm vào đây; không Parse("#...") / new Color(...) rải rác trong các màn.

        /// <summary>Bán, cảnh báo, lỗi thao tác, máu thấp.</summary>
        public static readonly Color Danger = Parse("#c8402f");
        /// <summary>Thành công, máu đầy, đồng hồ còn nhiều.</summary>
        public static readonly Color Success = Parse("#4f9d4a");
        /// <summary>Sắp hết giờ, chuỗi thắng.</summary>
        public static readonly Color Warn = Parse("#e0a22c");
        /// <summary>Nền mờ sau mọi bảng nổi (Cài đặt, Cẩm nang, Tạm dừng, Chi tiết trận, Kết quả).</summary>
        public static readonly Color OverlayScrim = new Color(0f, 0f, 0f, .72f);
        /// <summary>Nâu nền nút mặc định (nút gỗ); các nút tô lại màu thì ghi đè.</summary>
        public static readonly Color ButtonBase = new Color(0.36f, 0.23f, 0.12f, 1f);
        /// <summary>Đen trong suốt <paramref name="alpha"/>: nền máng thanh máu/EXP/tiến độ, bóng dưới chân. Không gõ <c>new Color(0,0,0,a)</c> tại chỗ.</summary>
        public static Color Shade(float alpha) => new Color(0f, 0f, 0f, alpha);
        /// <summary>Phe mình / phe địch: viền khối thanh máu, nhãn cột "Đội của bạn / Đối thủ".</summary>
        public static readonly Color BoardOwn = Parse("#4aa3ff"), BoardEnemy = Parse("#ff6b5e");

        /// <summary>Vai trò chữ (UI_ROADMAP 2.4). Cỡ lấy từ <see cref="Size"/>, không gõ cứng tại chỗ.</summary>
        public enum TextRole { ScreenTitle, BlockTitle, Number, Body, Caption }

        /// <summary>Cỡ chữ tối thiểu cho mọi chữ trên UI (tiêu chí nghiệm thu 3).</summary>
        public const int MinFontSize = 16;

        /// <summary>
        /// Thang cỡ chữ. Compact (điện thoại) dùng CÙNG cỡ với desktop, chỉ tiêu đề màn nhỏ hơn cho vừa bề ngang:
        /// canvas compact (1600×840) đã co cả giao diện theo màn, nên giảm thêm cỡ chữ là thu nhỏ hai lần – ở 1600×720
        /// chữ phụ còn ~14 px thật, đọc không nổi trên điện thoại. (UI_ROADMAP 2.4 ghi compact nhỏ hơn; đã đính chính.)
        /// </summary>
        public static int Size(TextRole role)
        {
            bool compact = ScreenLayout.Compact || ScreenLayout.Portrait;
            switch (role)
            {
                case TextRole.ScreenTitle: return compact ? 42 : 48;
                case TextRole.BlockTitle: return 28;
                case TextRole.Number: return 32;
                case TextRole.Body: return 22;
                default: return 18;
            }
        }

        /// <summary>
        /// Chữ theo vai trò: tiêu đề và số quan trọng đậm + viền (đọc được trên ảnh nền), thân chữ đậm + bóng
        /// pixel, chữ phụ thường. <paramref name="color"/> mặc định <see cref="Ink"/>.
        /// </summary>
        public static Text Label(string name, Transform parent, string value, TextRole role, Color? color = null, TextAnchor anchor = TextAnchor.MiddleCenter)
        {
            var text = Ui.Text(name, parent, value, Size(role), color ?? Ink, anchor);
            switch (role)
            {
                case TextRole.ScreenTitle:
                case TextRole.Number:
                    Ui.Emphasize(text); Ui.Stroke(text); break;
                case TextRole.BlockTitle:
                case TextRole.Body:
                    Ui.Emphasize(text); PixelShadow(text); break;
            }
            return text;
        }

        /// <summary>Kích thước nút (UI_ROADMAP 3): cao 56 desktop / 48 compact; vùng chạm tối thiểu 88.</summary>
        public static float ButtonHeight => ScreenLayout.Compact || ScreenLayout.Portrait ? 48f : 56f;
        public const float MinTouchTarget = 88f;

        /// <summary>Bật skin pixel cho mọi Ui.Surface/Ui.Button/Ui.ParchmentPanel của các màn TFT.</summary>
        public static void ApplySkin()
        {
            Ui.SetSkin(TftArt.Ui("ui_surface"), TftArt.Ui("ui_button_plain"), TftArt.Ui("ui_frame"), Scale);
            Ui.ButtonRim = ButtonRim;
        }

        private static Sprite _buttonRim;

        /// <summary>
        /// Viền vàng pixel cho mọi nút skin (vẽ bằng code, không thêm asset): vòng ngoài tối trùng viền nút, vòng trong
        /// vàng sáng ở cạnh trên-trái / vàng đồng ở dưới-phải, góc vát 1 px, lòng trong suốt. Nhờ vậy nút cùng một
        /// chất liệu với các panel viền vàng thay vì một khối xám-xanh phẳng.
        /// </summary>
        public static Sprite ButtonRim
        {
            get
            {
                if (_buttonRim != null) return _buttonRim;
                const int n = 10;
                var texture = new Texture2D(n, n, TextureFormat.RGBA32, false)
                {
                    name = "TFT button rim", filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp
                };
                Color edge = Parse("#15151f"), lit = GoldBright, shade = Parse("#b5752a");
                var pixels = new Color[n * n];
                for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    bool corner = (x == 0 || x == n - 1) && (y == 0 || y == n - 1);
                    bool outer = x == 0 || y == 0 || x == n - 1 || y == n - 1;
                    bool inner = !outer && (x == 1 || y == 1 || x == n - 2 || y == n - 2);
                    // y = 0 là đáy ảnh: cạnh trên (y = n-2) và cạnh trái (x = 1) sáng, còn lại tối.
                    bool litSide = (y == n - 2 || x == 1) && !(x == n - 2 && y < n - 2) && !(y == 1 && x > 1);
                    pixels[y * n + x] = corner ? Color.clear : outer ? edge : inner ? (litSide ? lit : shade) : Color.clear;
                }
                texture.SetPixels(pixels);
                texture.Apply(false, true);
                _buttonRim = Sprite.Create(texture, new Rect(0, 0, n, n), new Vector2(.5f, .5f), 100f, 0,
                    SpriteMeshType.FullRect, new Vector4(4, 4, 4, 4));
                return _buttonRim;
            }
        }

        public static Image Panel(string name, Transform parent, Sprite uiPanel = null)
            => Sliced(name, parent, uiPanel != null ? uiPanel : TftArt.Ui("ui_panel"), new Color(0.11f, 0.16f, 0.24f, 0.96f));

        /// <summary>Panel không ornament (ui_panel_lite) cho ô con/danh sách; thiếu sprite thì quay về ui_panel.</summary>
        public static Image PanelLite(string name, Transform parent)
            => Sliced(name, parent, TftArt.Ui("ui_panel_lite") ?? TftArt.Ui("ui_panel"), new Color(0.11f, 0.16f, 0.24f, 0.96f));

        /// <summary>Dark TFT window with a separate gold pixel rim and inset body.</summary>
        public static Image FramedPanel(string name, Transform parent)
        {
            var frame = Sliced(name, parent, TftArt.Ui("ui_frame"), Gold);
            var body = Sliced("Body", frame.transform, TftArt.Ui("ui_panel"), Navy);
            body.raycastTarget = false; body.rectTransform.Stretch();
            // Khung thường mang VerticalLayoutGroup: thiếu dòng này thì Body bị coi là một dòng nội dung,
            // co thành dải mỏng rỗng ở đầu khung (thanh viền vàng trống trên trang chủ) thay vì lót kín nền.
            body.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            body.rectTransform.offsetMin = new Vector2(10,10); body.rectTransform.offsetMax = new Vector2(-10,-10);
            return frame;
        }

        public static Text Header(string name, Transform parent, string label, int size = 28)
        {
            var bar = Sliced(name, parent, TftArt.Ui("ui_bar"), NavyRaised);
            var shine=Ui.Image("GoldLine",bar.transform,Gold); shine.raycastTarget=false;
            shine.rectTransform.anchorMin=new Vector2(0,0);shine.rectTransform.anchorMax=new Vector2(1,0);shine.rectTransform.offsetMin=new Vector2(8,2);shine.rectTransform.offsetMax=new Vector2(-8,5);
            var text=Ui.Text("Label",bar.transform,label,size,Ink);text.rectTransform.Stretch();text.rectTransform.offsetMin=new Vector2(16,5);text.rectTransform.offsetMax=new Vector2(-16,-7);Ui.Emphasize(text);PixelShadow(text);
            return text;
        }

        public static Image Divider(string name, Transform parent, Color? color = null)
        {
            var line=Ui.Image(name,parent,color ?? new Color(Gold.r,Gold.g,Gold.b,.55f));line.raycastTarget=false;return line;
        }

        public static void StyleButton(Button button, bool primary = false)
        {
            if(button==null)return; var image=button.targetGraphic as Image;if(image!=null)image.color=primary?new Color(.12f,.48f,.53f,1f):NavyRaised;
            var colors=button.colors;colors.normalColor=Color.white;colors.highlightedColor=primary?GoldBright:new Color(1.18f,1.18f,1.18f);colors.pressedColor=new Color(.68f,.76f,.8f);colors.selectedColor=GoldBright;colors.disabledColor=new Color(.35f,.38f,.43f,.62f);colors.fadeDuration=.04f;button.colors=colors;
        }

        public static Button Button(string name, Transform parent, string label, Action onClick, Sprite uiButton = null, Sprite icon = null)
        {
            var image = Sliced(name, parent, uiButton != null ? uiButton : TftArt.Ui("ui_button"), ButtonBase);
            var button = image.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            if (onClick != null) button.onClick.AddListener(() => onClick());
            StyleButton(button);
            var text = Ui.Text("Label", image.transform, label, 26, Color.white);
            text.rectTransform.Stretch();
            text.rectTransform.offsetMin = new Vector2(icon != null ? 52 : 12, 5);
            text.rectTransform.offsetMax = new Vector2(-12, -5);
            text.resizeTextForBestFit = true;
            text.resizeTextMinSize = 16;
            text.resizeTextMaxSize = 26;
            Ui.Emphasize(text);
            PixelShadow(text);
            if (icon != null)
            {
                var iconImage = Icon("Icon", image.transform, icon);
                iconImage.rectTransform.Place(0f, 0.5f, new Vector2(10, 2), new Vector2(40, 40));
            }
            return button;
        }

        /// <summary>Khung thẻ cửa hàng: viền kim loại tô theo giá (Image.color), nền tối bên trong.</summary>
        public static Image CardFrame(string name, Transform parent, int cost, Sprite uiCardFrame = null)
        {
            Sprite sprite = uiCardFrame != null ? uiCardFrame : TftArt.Ui("ui_card_frame");
            var frame = Sliced(name, parent, sprite, CostColor(cost));
            if (sprite != null)
            {
                var back = Ui.Image("Back", frame.transform, new Color(0.09f, 0.10f, 0.17f, 0.97f));
                back.raycastTarget = false;
                back.rectTransform.Stretch();
                back.rectTransform.offsetMin = new Vector2(8, 8);
                back.rectTransform.offsetMax = new Vector2(-8, -8);
                // Ánh màu bậc giá sau chân dung (đậm ở trên, tắt dần xuống) + tấm chân tối cho tên/giá: thẻ đọc ra
                // bậc giá ngay cả khi chỉ liếc, thay vì một ô đen viền mảnh.
                var glow = Ui.Image("Glow", back.transform, Color.clear, CardGlow);
                glow.raycastTarget = false; glow.type = Image.Type.Simple; glow.preserveAspect = false;
                glow.rectTransform.anchorMin = new Vector2(0, .3f); glow.rectTransform.anchorMax = Vector2.one;
                glow.rectTransform.offsetMin = glow.rectTransform.offsetMax = Vector2.zero;
                var plate = Ui.Image("Plate", back.transform, new Color(.04f, .04f, .08f, .82f));
                plate.raycastTarget = false;
                plate.rectTransform.anchorMin = Vector2.zero; plate.rectTransform.anchorMax = new Vector2(1, 0);
                plate.rectTransform.offsetMin = Vector2.zero; plate.rectTransform.offsetMax = new Vector2(0, 64);
                var line = Ui.Image("Line", plate.transform, Color.clear);
                line.raycastTarget = false;
                line.rectTransform.anchorMin = new Vector2(0, 1); line.rectTransform.anchorMax = Vector2.one;
                line.rectTransform.offsetMin = new Vector2(0, -2); line.rectTransform.offsetMax = Vector2.zero;
            }
            TintCard(frame, CostColor(cost));
            return frame;
        }

        /// <summary>Tô lại thẻ cửa hàng (viền + ánh nền + vạch chân) theo một màu; alpha 0 ở màu = ô trống.</summary>
        public static void TintCard(Image frame, Color color, bool empty = false)
        {
            frame.color = empty ? new Color(1, 1, 1, .08f) : color;
            var back = frame.transform.Find("Back");
            if (back == null) return;
            back.Find("Glow").GetComponent<Image>().color = empty ? Color.clear : new Color(color.r, color.g, color.b, .5f);
            back.Find("Plate/Line").GetComponent<Image>().color = empty ? Color.clear : new Color(color.r, color.g, color.b, .7f);
        }

        private static Sprite _cardGlow;

        /// <summary>Dải dọc 1x8 (vẽ bằng code, lọc Point nên ra các bậc kiểu pixel): trên đục, dưới trong suốt.</summary>
        private static Sprite CardGlow
        {
            get
            {
                if (_cardGlow != null) return _cardGlow;
                const int n = 8;
                var texture = new Texture2D(1, n, TextureFormat.RGBA32, false)
                {
                    name = "TFT card glow", filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp
                };
                for (int y = 0; y < n; y++) texture.SetPixel(0, y, new Color(1, 1, 1, Mathf.Pow((y + 1f) / n, 1.4f)));
                texture.Apply(false, true);
                _cardGlow = Sprite.Create(texture, new Rect(0, 0, 1, n), new Vector2(.5f, .5f), 100f);
                return _cardGlow;
            }
        }

        /// <summary>Ô chứa trang bị lõm viền đồng (null sprite → ô mờ phẳng).</summary>
        public static Image Slot(string name, Transform parent)
        {
            var image = Sliced(name, parent, TftArt.Ui("ui_item_slot"), new Color(1f, 1f, 1f, 0.1f));
            image.raycastTarget = false;
            return image;
        }

        public static Image Icon(string name, Transform parent, Sprite sprite)
        {
            var image = Ui.Image(name, parent, sprite != null ? Color.white : new Color(1f, 1f, 1f, 0.18f), sprite);
            image.rectTransform.sizeDelta = new Vector2(24, 24);
            image.preserveAspect = true;
            image.raycastTarget = false;
            return PixelSharp.Apply(image);
        }

        /// <summary>Bóng chữ đổ cứng 2 px kiểu game pixel, đọc được trên khung gỗ/đá.</summary>
        public static void PixelShadow(Text text)
        {
            var shadow = text.gameObject.AddComponent<Shadow>();
            shadow.effectColor = new Color(0.07f, 0.05f, 0.12f, 0.9f);
            shadow.effectDistance = new Vector2(2, -2);
        }

        public static Color CostColor(int cost) => CostColors[Mathf.Clamp(cost, 1, 5)];

        /// <summary>
        /// Khoác sprite 9-slice lên một Image CÓ SẴN (khi component phải nằm đúng trên object đó, ví dụ
        /// viewport của ScrollRect cần Mask + ScrollRect cùng chỗ).
        /// Dùng hàm này thay vì tự gán: <c>ui_panel</c> và <c>ui_item_slot</c> là sprite ĐỤC, màu nằm sẵn
        /// trong ảnh. Gán thêm color = Navy sẽ NHÂN màu và dìm panel xuống gần đen (#232a45 × #111827
        /// = #02040a) – đúng lỗi "mảng đen trống" của màn Cẩm nang. Tint chỉ dành cho sprite sáng như
        /// <c>ui_surface</c>.
        /// </summary>
        public static Image SkinPanel(Image image, Sprite sprite, Color fallback)
        {
            image.sprite = sprite;
            image.color = sprite != null ? Color.white : fallback;
            image.type = sprite != null ? Image.Type.Sliced : Image.Type.Simple;
            image.pixelsPerUnitMultiplier = 1f / Scale;
            image.preserveAspect = false;
            return image;
        }

        private static Image Sliced(string name, Transform parent, Sprite sprite, Color fallback)
        {
            var image = Ui.Image(name, parent, sprite != null ? Color.white : fallback, sprite);
            image.type = sprite != null ? Image.Type.Sliced : Image.Type.Simple;
            image.pixelsPerUnitMultiplier = 1f / Scale;
            image.preserveAspect = false;
            return image;
        }

        private static Color Parse(string html)
        {
            ColorUtility.TryParseHtmlString(html, out Color color);
            return color;
        }
    }
}
