using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace Game.View.Tft
{
    /// <summary>
    /// Thông báo nổi ngắn trượt từ mép trên màn (đầu giai đoạn mới, chuỗi thắng…). Không chặn thao tác
    /// (không raycast), tự tắt sau vài giây; thông báo mới thay thông báo đang hiện thay vì xếp hàng – người chơi
    /// luôn thấy tin mới nhất. Chạy theo thời gian không co giãn nên vẫn hiện khi tạm dừng.
    /// </summary>
    public sealed class TftToast : MonoBehaviour
    {
        public enum Tone { Info, Good, Warn }

        private static readonly Color InfoTint = new Color(.22f, .36f, .66f), GoodTint = new Color(.78f, .55f, .12f), WarnTint = new Color(.62f, .20f, .22f);
        private const float Width = 640f, Height = 108f, Slide = 150f, Hold = 2.4f;

        private RectTransform _root;
        private Image _ribbon, _icon;
        private Text _title, _body;
        private Coroutine _routine;

        public bool IsVisible => _root != null && _root.gameObject.activeSelf;
        public string Title => _title != null ? _title.text : "";

        public void Build(Transform parent)
        {
            _root = Ui.Rect("TftToast", parent);
            _root.anchorMin = _root.anchorMax = _root.pivot = new Vector2(.5f, 1f);
            _root.sizeDelta = new Vector2(Width, Height);
            _root.anchoredPosition = new Vector2(0, -92); // dưới thanh HUD trên (cao 70)
            // Sprite tướng vẽ ở 20–28 đè lên canvas Screen Space – Camera nên cần Canvas riêng. sortingOrder 98 (thang ở
            // TftMenuScreen.BuildSettings): trên bong bóng thông tin (50) nhưng dưới Tạm dừng (100) – thông báo không
            // được che hộp thoại.
            if (parent.GetComponentInParent<Canvas>() != null)
            {
                var layer = _root.gameObject.AddComponent<Canvas>(); layer.overrideSorting = true; layer.sortingOrder = 98;
            }
            _ribbon = PixelUi.SkinPanel(Ui.Image("Ribbon", _root, Color.white), TftArt.Ui("ui_banner"), PixelUi.Navy);
            _ribbon.raycastTarget = false; _ribbon.rectTransform.Stretch();
            _icon = PixelUi.Icon("Icon", _root, null);
            _icon.rectTransform.Place(0f, .5f, new Vector2(64, 2), new Vector2(52, 52));
            _title = PixelUi.Label("Title", _root, "", PixelUi.TextRole.BlockTitle, Color.white);
            _title.rectTransform.anchorMin = new Vector2(0, .46f); _title.rectTransform.anchorMax = Vector2.one;
            _title.rectTransform.offsetMin = new Vector2(112, 0); _title.rectTransform.offsetMax = new Vector2(-70, -10);
            _title.resizeTextForBestFit = true; _title.resizeTextMinSize = PixelUi.MinFontSize; _title.resizeTextMaxSize = PixelUi.Size(PixelUi.TextRole.BlockTitle);
            Ui.Stroke(_title);
            _body = PixelUi.Label("Body", _root, "", PixelUi.TextRole.Caption, PixelUi.Ink);
            _body.rectTransform.anchorMin = Vector2.zero; _body.rectTransform.anchorMax = new Vector2(1, .5f);
            _body.rectTransform.offsetMin = new Vector2(112, 12); _body.rectTransform.offsetMax = new Vector2(-70, 0);
            _body.resizeTextForBestFit = true; _body.resizeTextMinSize = PixelUi.MinFontSize; _body.resizeTextMaxSize = PixelUi.Size(PixelUi.TextRole.Caption);
            _root.gameObject.SetActive(false);
        }

        /// <summary>Hiện thông báo. <paramref name="icon"/> là tên sprite ui/ (vd "icon_crown"); null/không có thì ẩn icon.</summary>
        public void Show(string title, string body, Tone tone = Tone.Info, string icon = null, bool animate = true)
        {
            if (_root == null) return;
            _title.text = title ?? ""; _body.text = body ?? "";
            _ribbon.color = _ribbon.sprite == null ? new Color(.1f, .14f, .22f, .96f) : tone == Tone.Good ? GoodTint : tone == Tone.Warn ? WarnTint : InfoTint;
            Sprite sprite = icon != null ? TftArt.Ui(icon) : null;
            _icon.sprite = sprite; _icon.enabled = sprite != null;
            _root.gameObject.SetActive(true);
            _root.SetAsLastSibling();
            if (_routine != null) StopCoroutine(_routine);
            if (animate && Application.isPlaying) _routine = StartCoroutine(Run());
            else { _root.anchoredPosition = new Vector2(0, -92); _routine = null; }
        }

        public void Hide()
        {
            if (_routine != null) { StopCoroutine(_routine); _routine = null; }
            if (_root != null) _root.gameObject.SetActive(false);
        }

        private IEnumerator Run()
        {
            Vector2 shown = new Vector2(0, -92), hidden = new Vector2(0, -92 + Slide);
            for (float t = 0; t < .28f; t += Time.unscaledDeltaTime)
            {
                _root.anchoredPosition = Vector2.LerpUnclamped(hidden, shown, EaseOut(t / .28f));
                yield return null;
            }
            _root.anchoredPosition = shown;
            for (float t = 0; t < Hold; t += Time.unscaledDeltaTime) yield return null;
            for (float t = 0; t < .25f; t += Time.unscaledDeltaTime)
            {
                _root.anchoredPosition = Vector2.Lerp(shown, hidden, t / .25f);
                yield return null;
            }
            _root.gameObject.SetActive(false);
            _routine = null;
        }

        private static float EaseOut(float t) { t = Mathf.Clamp01(t) - 1f; return 1f + 2.2f * t * t * t + 1.2f * t * t; }
    }
}
