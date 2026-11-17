using System.Collections;
using System.Linq;
using Game.View.Tft;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace Game.View.Tests
{
    /// <summary>U0: các widget dùng chung của <see cref="TftWidgets"/> dựng được và đúng hành vi.</summary>
    public sealed class TftWidgetsTests
    {
        private GameObject _root;
        private RectTransform _parent;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            yield return new EnterPlayMode();
            _root = new GameObject("TFT widgets test", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
            _root.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            _parent = Ui.Rect("Parent", _root.transform);
            _parent.sizeDelta = new Vector2(900f, 120f);
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            Object.DestroyImmediate(_root);
            yield return new ExitPlayMode();
        }

        [UnityTest]
        public IEnumerator ProgressBarFillsInProportionAndClamps()
        {
            var bar = TftWidgets.CreateBar("Track", "Fill", _parent, PixelUi.Shade(.4f), PixelUi.Success);
            Assert.That(bar.Track.name, Is.EqualTo("Track"));
            Assert.That(bar.Fill.name, Is.EqualTo("Fill"));
            Assert.That(bar.Fill.transform.parent, Is.EqualTo(bar.Track.transform), "phần tô nằm trong máng");

            bar.Set(30f, 100f);
            Assert.That(bar.Fill.rectTransform.anchorMax.x, Is.EqualTo(.3f).Within(1e-5f));
            Assert.That(bar.Value, Is.EqualTo(.3f).Within(1e-5f));
            bar.Set(150f, 100f);
            Assert.That(bar.Fill.rectTransform.anchorMax.x, Is.EqualTo(1f), "vượt max thì kẹp ở đầy");
            bar.Set(-5f, 100f);
            Assert.That(bar.Fill.rectTransform.anchorMax.x, Is.EqualTo(0f), "âm thì kẹp ở rỗng");
            bar.Set(5f, 0f);
            Assert.That(bar.Fill.rectTransform.anchorMax.x, Is.EqualTo(0f), "max = 0 không chia cho 0 (không NaN)");

            bar.SetFillColor(PixelUi.Danger);
            Assert.That(bar.Fill.color, Is.EqualTo(PixelUi.Danger));
            bar.SetActive(false);
            Assert.That(bar.Track.gameObject.activeSelf, Is.False);
            yield return null;
        }

        [UnityTest]
        public IEnumerator SegmentedControlMarksExactlyOneAndReportsThePick()
        {
            int picked = -1;
            var segmented = TftWidgets.CreateSegmented(_parent, new[] { "Dễ", "Thường", "Khó" }, v => picked = v, 74f);
            Assert.That(segmented.Buttons.Length, Is.EqualTo(3));
            Assert.That(segmented.Selected, Is.EqualTo(-1));
            Assert.That(CountMarked(segmented), Is.EqualTo(0), "chưa chọn thì không nút nào được đánh dấu");

            segmented.Buttons[2].onClick.Invoke();
            Assert.That(picked, Is.EqualTo(2), "bấm nút thứ 3 báo chỉ số 2");

            segmented.SetSelected(1);
            Assert.That(segmented.Selected, Is.EqualTo(1));
            Assert.That(CountMarked(segmented), Is.EqualTo(1));
            Assert.That(IsMarked(segmented.Buttons[1]), Is.True);
            segmented.SetSelected(0);
            Assert.That(IsMarked(segmented.Buttons[0]) && !IsMarked(segmented.Buttons[1]), Is.True, "đổi lựa chọn thì bỏ đánh dấu cũ");
            Assert.That(picked, Is.EqualTo(2), "SetSelected chỉ đổi hiển thị, không gọi lại callback");

            segmented.SetLabels("Easy", "Normal");
            Assert.That(segmented.Buttons[0].GetComponentInChildren<Text>().text, Is.EqualTo("Easy"));
            Assert.That(segmented.Buttons[1].GetComponentInChildren<Text>().text, Is.EqualTo("Normal"));
            Assert.That(segmented.Buttons[2].GetComponentInChildren<Text>().text, Is.EqualTo("Khó"), "thiếu nhãn thì giữ nguyên nút còn lại");
            yield return null;
        }

        [UnityTest]
        public IEnumerator SegmentedControlWithFixedButtonWidthKeepsItsTotalWidth()
        {
            // Giống hàng Cài đặt: cha là HorizontalLayoutGroup không ép giãn; nhóm phải đúng tổng bề ngang.
            var layout = _parent.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.childControlWidth = true; layout.childForceExpandWidth = false;
            layout.childControlHeight = true; layout.childForceExpandHeight = true;
            float each = 280f / 3f;
            var segmented = TftWidgets.CreateSegmented(_parent, new[] { "30s", "45s", "∞" }, null, 0f, each);
            Canvas.ForceUpdateCanvases(); yield return null; Canvas.ForceUpdateCanvases();

            Assert.That(segmented.Root.rect.width, Is.EqualTo(300f).Within(.5f), "3 nút + 2 khe 10 px = 300");
            foreach (var button in segmented.Buttons)
                Assert.That(((RectTransform)button.transform).rect.width, Is.EqualTo(each).Within(.5f));
            Assert.That(segmented.Root.rect.height, Is.EqualTo(_parent.rect.height).Within(.5f), "nhóm cao bằng hàng cha");
        }

        [UnityTest]
        public IEnumerator SliderRunsZeroToOneAndNotifiesOnChange()
        {
            var slider = TftWidgets.CreateSlider("Volume", _parent, 300f);
            Assert.That(slider.minValue, Is.EqualTo(0f));
            Assert.That(slider.maxValue, Is.EqualTo(1f));
            Assert.That(slider.fillRect, Is.Not.Null);
            Assert.That(slider.handleRect, Is.Not.Null);
            Assert.That(slider.GetComponent<LayoutElement>().preferredWidth, Is.EqualTo(300f));

            float heard = -1f; int calls = 0;
            slider.onValueChanged.AddListener(v => { heard = v; calls++; });
            slider.SetValueWithoutNotify(.25f);
            Assert.That(calls, Is.EqualTo(0), "SetValueWithoutNotify không gọi callback");
            slider.value = .8f;
            Assert.That(heard, Is.EqualTo(.8f).Within(1e-5f));
            Assert.That(calls, Is.EqualTo(1));
            yield return null;
        }

        private static bool IsMarked(Button button)
        {
            Transform bar = button.targetGraphic.transform.Find("FocusBar");
            return bar != null && bar.gameObject.activeSelf;
        }

        private static int CountMarked(TftWidgets.SegmentedControl segmented) => segmented.Buttons.Count(IsMarked);
    }
}
