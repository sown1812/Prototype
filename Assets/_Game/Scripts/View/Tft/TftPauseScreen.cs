using System;
using UnityEngine;
using UnityEngine.UI;

namespace Game.View.Tft
{
    /// <summary>Pause menu with a guarded return-to-menu action.</summary>
    public sealed class TftPauseScreen : MonoBehaviour
    {
        private RectTransform _root, _panel, _confirm;
        private Action _resume, _quit;

        public void Build(Transform parent, Action resume, Action quit)
        {
            _resume = resume; _quit = quit;
            _root = Ui.Rect("TftPause", parent); _root.Stretch();
            Ui.Image("Scrim", _root, new Color(0,0,0,.8f)).rectTransform.Stretch();
            _panel = Ui.ParchmentPanel("PausePanel", _root).rectTransform;
            var layout = _panel.gameObject.AddComponent<VerticalLayoutGroup>(); layout.padding = new RectOffset(40,40,34,34); layout.spacing = 16; layout.childControlHeight = true; layout.childForceExpandHeight = false;
            AddLabel(_panel, L("TẠM DỪNG", "PAUSED"), 36, 72);
            AddLabel(_panel, L("Ván đấu đã được lưu tự động.", "Your match is saved automatically."), 19, 48);
            AddButton(_panel, "Resume", L("TIẾP TỤC", "RESUME"), Ui.Accent, () => _resume?.Invoke());
            AddButton(_panel, "Quit", L("VỀ MENU CHÍNH", "RETURN TO MENU"), Ui.Secondary, () => _confirm.gameObject.SetActive(true));

            _confirm = Ui.ParchmentPanel("Confirm", _root).rectTransform;
            var confirmLayout = _confirm.gameObject.AddComponent<VerticalLayoutGroup>(); confirmLayout.padding = new RectOffset(34,34,30,30); confirmLayout.spacing = 14; confirmLayout.childControlHeight = true; confirmLayout.childForceExpandHeight = false;
            AddLabel(_confirm, L("Rời ván đấu?", "Leave the match?"), 30, 62);
            AddLabel(_confirm, L("Bạn có thể tiếp tục ván này từ menu chính.", "You can continue this match from the main menu."), 18, 62);
            AddButton(_confirm, "Confirm", L("LƯU VÀ RỜI", "SAVE & LEAVE"), Ui.Bad, () => _quit?.Invoke());
            AddButton(_confirm, "Cancel", L("Ở LẠI", "STAY"), Ui.Secondary, () => _confirm.gameObject.SetActive(false));
            ApplyLayout(); _confirm.gameObject.SetActive(false); _root.gameObject.SetActive(false);
        }

        public void Show(bool visible)
        {
            ApplyLayout(); _root.gameObject.SetActive(visible); if (visible) { _confirm.gameObject.SetActive(false); _root.SetAsLastSibling(); }
        }

        private void ApplyLayout()
        {
            bool compact = ScreenLayout.Compact || ScreenLayout.Portrait;
            Anchor(_panel, compact ? new Vector2(.24f,.18f) : new Vector2(.34f,.23f), compact ? new Vector2(.76f,.82f) : new Vector2(.66f,.77f));
            Anchor(_confirm, compact ? new Vector2(.2f,.15f) : new Vector2(.32f,.2f), compact ? new Vector2(.8f,.85f) : new Vector2(.68f,.8f));
        }
        private static void Anchor(RectTransform rect, Vector2 min, Vector2 max) { rect.anchorMin=min; rect.anchorMax=max; rect.offsetMin=rect.offsetMax=Vector2.zero; }
        private static void AddButton(Transform parent, string name, string label, Color color, Action action) { var b=Ui.Button(name,parent,label,color,action); var e=b.gameObject.AddComponent<LayoutElement>(); e.preferredHeight=e.minHeight=64; }
        private static void AddLabel(Transform parent, string label, int size, float height) { var t=Ui.Text("Label",parent,label,size,Ui.Dark); var e=t.gameObject.AddComponent<LayoutElement>(); e.preferredHeight=e.minHeight=height; }
        private static string L(string vi, string en) => Localization.Language == GameLanguage.Vietnamese ? vi : en;
    }
}
