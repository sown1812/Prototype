using System;
using UnityEngine;
using UnityEngine.UI;

namespace Game.View.Tft
{
    /// <summary>
    /// Component dùng chung (UI_ROADMAP mục 3). Mỗi widget gom MỘT mẫu đã bị chép ở nhiều màn; chỉ thêm widget khi
    /// có ít nhất hai chỗ dùng thật. Chưa có: Panel, 3 cấp nút, Toggle, StatPill, Toast, EmptyState (chưa có mẫu trùng
    /// để gom – xem UI_ROADMAP U0).
    /// </summary>
    public static class TftWidgets
    {
        // ---------------- ProgressBar ----------------

        /// <summary>Thanh tiến độ: máng + phần tô co theo <see cref="Set"/>. Dùng cho đồng hồ chuẩn bị, máu người chơi.</summary>
        public sealed class ProgressBar
        {
            public Image Track { get; }
            public Image Fill { get; }
            /// <summary>Tỉ lệ đang hiển thị, 0..1.</summary>
            public float Value { get; private set; }

            internal ProgressBar(Image track, Image fill) { Track = track; Fill = fill; }

            /// <summary><paramref name="max"/> ≤ 0 coi như rỗng (không chia cho 0); giá trị ngoài khoảng bị kẹp.</summary>
            public void Set(float value, float max)
            {
                Value = max <= 0f ? 0f : Mathf.Clamp01(value / max);
                Fill.rectTransform.anchorMax = new Vector2(Value, 1f);
            }

            public void SetFillColor(Color color) => Fill.color = color;
            public void SetActive(bool active) => Track.gameObject.SetActive(active);
        }

        /// <summary>
        /// Máng + phần tô neo trái. Người gọi tự đặt vị trí/kích thước <see cref="ProgressBar.Track"/>; phần tô luôn
        /// phủ kín máng rồi co bằng anchorMax nên không phụ thuộc cỡ máng.
        /// </summary>
        public static ProgressBar CreateBar(string trackName, string fillName, Transform parent, Color track, Color fill)
        {
            var trackImage = Ui.Surface(trackName, parent, track);
            var fillImage = Ui.Surface(fillName, trackImage.transform, fill);
            fillImage.rectTransform.Stretch();
            fillImage.rectTransform.pivot = new Vector2(0f, .5f);
            return new ProgressBar(trackImage, fillImage);
        }

        // ---------------- SegmentedControl ----------------

        /// <summary>Nhóm nút chọn đúng một trong n (độ khó bot, mức AI, tốc độ, đồng hồ). Lựa chọn đang bật có viền + gạch vàng.</summary>
        public sealed class SegmentedControl
        {
            public RectTransform Root { get; }
            public Button[] Buttons { get; }
            /// <summary>Chỉ số đang bật, −1 nếu chưa đặt.</summary>
            public int Selected { get; private set; } = -1;

            internal SegmentedControl(RectTransform root, Button[] buttons) { Root = root; Buttons = buttons; }

            /// <summary>Chỉ đổi hiển thị, không gọi lại callback chọn.</summary>
            public void SetSelected(int index)
            {
                Selected = index;
                for (int i = 0; i < Buttons.Length; i++) Ui.Focus(Buttons[i].targetGraphic, i == index);
            }

            /// <summary>Đổi nhãn theo ngôn ngữ; thừa/thiếu nhãn so với số nút thì bỏ qua phần dư.</summary>
            public void SetLabels(params string[] labels)
            {
                for (int i = 0; i < Buttons.Length && i < labels.Length; i++) Buttons[i].SetLabel(labels[i]);
            }
        }

        private const float SegmentSpacing = 10f;

        /// <summary>
        /// <paramref name="height"/> &gt; 0: ép chiều cao hàng. <paramref name="buttonWidth"/> &gt; 0: mỗi nút rộng cố định
        /// và cả nhóm không giãn (hàng Cài đặt); 0 = các nút chia đều bề ngang cha (menu chính).
        /// </summary>
        public static SegmentedControl CreateSegmented(Transform parent, string[] labels, Action<int> onPick, float height = 0f, float buttonWidth = 0f)
        {
            var root = Ui.Rect("Segmented", parent);
            if (height > 0f || buttonWidth > 0f)
            {
                var element = root.gameObject.AddComponent<LayoutElement>();
                if (height > 0f) { element.preferredHeight = height; element.minHeight = height; }
                if (buttonWidth > 0f)
                {
                    float total = labels.Length * buttonWidth + Mathf.Max(0, labels.Length - 1) * SegmentSpacing;
                    element.preferredWidth = total; element.minWidth = total; element.flexibleWidth = 0f;
                }
            }
            var layout = root.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.spacing = SegmentSpacing;
            layout.childControlWidth = true; layout.childControlHeight = true;
            layout.childForceExpandWidth = buttonWidth <= 0f; layout.childForceExpandHeight = true;

            var buttons = new Button[labels.Length];
            for (int i = 0; i < labels.Length; i++)
            {
                int index = i;
                buttons[i] = Ui.Button(labels[i], root, labels[i], Ui.Secondary, () => onPick?.Invoke(index));
                if (buttonWidth > 0f)
                {
                    var element = buttons[i].gameObject.GetComponent<LayoutElement>() ?? buttons[i].gameObject.AddComponent<LayoutElement>();
                    element.preferredWidth = buttonWidth; element.minWidth = buttonWidth; element.flexibleWidth = 0f;
                }
            }
            return new SegmentedControl(root, buttons);
        }

        // ---------------- Slider ----------------

        private static readonly Color SliderTrackColor = new Color(.1f, .15f, .16f);

        /// <summary>Thanh trượt 0..1 kiểu pixel (máng tối, phần tô <see cref="Ui.Accent"/>, tay nắm vàng). <paramref name="width"/> &gt; 0 đặt bề ngang cố định trong layout cha.</summary>
        public static Slider CreateSlider(string name, Transform parent, float width = 0f)
        {
            var root = Ui.Rect(name, parent);
            if (width > 0f)
            {
                var element = root.gameObject.AddComponent<LayoutElement>();
                element.preferredWidth = width; element.minWidth = width; element.flexibleWidth = 0f;
            }
            var slider = root.gameObject.AddComponent<Slider>();
            var track = Ui.Surface("Track", root, SliderTrackColor);
            track.rectTransform.Stretch();
            track.rectTransform.offsetMin = new Vector2(0, 16); track.rectTransform.offsetMax = new Vector2(0, -16);
            var fillArea = Ui.Rect("FillArea", track.transform); fillArea.Stretch();
            var fill = Ui.Surface("Fill", fillArea, Ui.Accent); fill.rectTransform.Stretch();
            var handleArea = Ui.Rect("HandleArea", root); handleArea.Stretch();
            handleArea.offsetMin = new Vector2(12, 4); handleArea.offsetMax = new Vector2(-12, -4);
            var handle = Ui.Surface("Handle", handleArea, PixelUi.GoldBright);
            handle.rectTransform.sizeDelta = new Vector2(24, 0);
            slider.fillRect = fill.rectTransform; slider.handleRect = handle.rectTransform; slider.targetGraphic = handle;
            return slider;
        }
    }
}
