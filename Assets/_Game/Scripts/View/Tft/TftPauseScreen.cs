using System;
using UnityEngine;
using UnityEngine.UI;

namespace Game.View.Tft
{
    /// <summary>Pause menu with a guarded return-to-menu action.</summary>
    public sealed class TftPauseScreen : MonoBehaviour
    {
        private RectTransform _root, _panel, _confirm;
        private Action _resume, _quit, _settings;
        private Text _pauseTitle, _saveHint, _confirmTitle, _confirmHint;
        private Button _resumeButton, _settingsButton, _quitButton, _confirmButton, _cancelButton;

        public void Build(Transform parent, Action resume, Action quit, Action settings = null)
        {
            _resume = resume; _quit = quit; _settings = settings;
            _root = Ui.Rect("TftPause", parent); _root.Stretch();
            if (parent.GetComponentInParent<Canvas>() != null)
            {
                // Canvas chính có sortingOrder 0 nên sprite tướng (order 9–13) vẽ đè lên; bảng tạm dừng phải nằm trên tất cả.
                var overlay = _root.gameObject.AddComponent<Canvas>(); overlay.overrideSorting = true; overlay.sortingOrder = 100;
                _root.gameObject.AddComponent<GraphicRaycaster>();
            }
            Ui.Image("Scrim", _root, PixelUi.OverlayScrim).rectTransform.Stretch();
            _panel = PixelUi.FramedPanel("PausePanel", _root).rectTransform;
            var layout = _panel.gameObject.AddComponent<VerticalLayoutGroup>(); layout.padding = new RectOffset(40,40,34,34); layout.spacing = 16; layout.childControlHeight = true; layout.childForceExpandHeight = false;
            _pauseTitle=AddLabel(_panel, PixelUi.TextRole.ScreenTitle, 72); _saveHint=AddLabel(_panel, PixelUi.TextRole.Caption, 48);
            _pauseTitle.color=PixelUi.GoldBright;_saveHint.color=PixelUi.MutedInk;
            _resumeButton=AddButton(_panel, "Resume", "", Ui.Accent, () => _resume?.Invoke());
            // UI_ROADMAP S11: Tiếp tục · Cài đặt · Lưu và rời. Ẩn nút khi không ai truyền hành động
            // (harness dựng màn tạm dừng rời không có menu) thay vì hiện một nút bấm không làm gì.
            _settingsButton=AddButton(_panel, "Settings", "", Ui.Secondary, () => _settings?.Invoke());
            _settingsButton.gameObject.SetActive(settings != null);
            _quitButton=AddButton(_panel, "Quit", "", Ui.Secondary, () => _confirm.gameObject.SetActive(true));
            AddIcon(_settingsButton, "icon_settings"); AddIcon(_quitButton, "icon_back");

            _confirm = PixelUi.FramedPanel("Confirm", _root).rectTransform;
            var confirmLayout = _confirm.gameObject.AddComponent<VerticalLayoutGroup>(); confirmLayout.padding = new RectOffset(34,34,30,30); confirmLayout.spacing = 14; confirmLayout.childControlHeight = true; confirmLayout.childForceExpandHeight = false;
            _confirmTitle=AddLabel(_confirm, PixelUi.TextRole.BlockTitle, 62); _confirmHint=AddLabel(_confirm, PixelUi.TextRole.Caption, 62);
            _confirmTitle.color=PixelUi.GoldBright;_confirmHint.color=PixelUi.MutedInk;
            _confirmButton=AddButton(_confirm, "Confirm", "", Ui.Bad, () => _quit?.Invoke());
            _cancelButton=AddButton(_confirm, "Cancel", "", Ui.Secondary, () => _confirm.gameObject.SetActive(false));
            Localization.Changed += RefreshLanguage; RefreshLanguage();
            ApplyLayout(); _confirm.gameObject.SetActive(false); _root.gameObject.SetActive(false);
        }

        private void OnDestroy() => Localization.Changed -= RefreshLanguage;
        private void RefreshLanguage()
        {
            if (_pauseTitle == null) return;
            _pauseTitle.text=L("TẠM DỪNG","PAUSED"); _saveHint.text=L("Ván đấu đã được lưu tự động.","Your match is saved automatically.");
            _resumeButton.SetLabel(L("TIẾP TỤC","RESUME")); _settingsButton.SetLabel(L("CÀI ĐẶT","SETTINGS")); _quitButton.SetLabel(L("VỀ MENU CHÍNH","RETURN TO MENU"));
            _confirmTitle.text=L("Rời ván đấu?","Leave the match?"); _confirmHint.text=L("Bạn có thể tiếp tục ván này từ menu chính.","You can continue this match from the main menu.");
            _confirmButton.SetLabel(L("LƯU VÀ RỜI","SAVE & LEAVE")); _cancelButton.SetLabel(L("Ở LẠI","STAY"));
        }

        public void Show(bool visible)
        {
            ApplyLayout(); _root.gameObject.SetActive(visible); if (visible) { _confirm.gameObject.SetActive(false); _root.SetAsLastSibling(); }
        }

        private void ApplyLayout()
        {
            bool compact = ScreenLayout.Compact || ScreenLayout.Portrait;
            // Chiều cao vừa đúng nội dung: đệm 34×2 + tiêu đề 72 + dòng nhắc 48 + ba nút 64 + giãn 16×4 ≈ 444 px.
            // Khung cũ cao 0.54 màn (583 px ở 1080) nên thừa một mảng trống lớn dưới nút cuối.
            Anchor(_panel, compact ? new Vector2(.24f,.19f) : new Vector2(.34f,.295f), compact ? new Vector2(.76f,.81f) : new Vector2(.66f,.705f));
            Anchor(_confirm, compact ? new Vector2(.2f,.15f) : new Vector2(.32f,.2f), compact ? new Vector2(.8f,.85f) : new Vector2(.68f,.8f));
        }
        private static void Anchor(RectTransform rect, Vector2 min, Vector2 max) { rect.anchorMin=min; rect.anchorMax=max; rect.offsetMin=rect.offsetMax=Vector2.zero; }
        // Cao theo PixelUi.ButtonHeight (56 desktop / 48 compact) thay vì 64 cứng.
        private static Button AddButton(Transform parent, string name, string label, Color color, Action action) { var b=Ui.Button(name,parent,label,color,action); var e=b.gameObject.AddComponent<LayoutElement>(); e.preferredHeight=e.minHeight=PixelUi.ButtonHeight; return b; }
        /// <summary>Icon ở mép trái nút (chữ vẫn canh giữa – icon nằm trong phần đệm trái của nhãn).</summary>
        private static void AddIcon(Button button, string icon)
        {
            Sprite sprite = TftArt.Ui(icon);
            if (button == null || sprite == null) return;
            PixelUi.Icon("Icon", button.transform, sprite).rectTransform.Place(0f, .5f, new Vector2(16, 2), new Vector2(32, 32));
        }
        private static Text AddLabel(Transform parent, PixelUi.TextRole role, float height) { var t=PixelUi.Label("Label",parent,"",role,PixelUi.Ink); var e=t.gameObject.AddComponent<LayoutElement>(); e.preferredHeight=e.minHeight=height; return t; }
        private static string L(string vi, string en) => Localization.Language == GameLanguage.Vietnamese ? vi : en;
    }
}
