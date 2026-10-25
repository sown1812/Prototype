using Game.Data;
using UnityEngine;
using UnityEngine.UI;

namespace Game.View
{
    public sealed class LanguageSelector : MonoBehaviour
    {
        private Button _vietnamese;
        private Button _english;

        public static LanguageSelector Create(RectTransform canvas, UiSkin skin)
        {
            // Compact (phone): no caption, short codes and taller buttons that sit inside the HUD bar.
            // Portrait: sits on the row under the HUD instead of inside it.
            var root = Ui.Rect("LanguageSelector", canvas).Place(1, 1, new Vector2(-16, -12), new Vector2(120, 52));
            var selector = root.gameObject.AddComponent<LanguageSelector>();
            selector._vietnamese = PlayfieldUi.Button("Vietnamese", root, PlayfieldUi.Amber,
                () => Localization.SetLanguage(GameLanguage.Vietnamese), skin != null ? skin.button : null);
            selector._english = PlayfieldUi.Button("English", root, PlayfieldUi.Cream,
                () => Localization.SetLanguage(GameLanguage.English), skin != null ? skin.button : null);
            selector._vietnamese.SetLabel("VI");
            selector._english.SetLabel("EN");
            var buttonSize = new Vector2(56, 48);
            ((RectTransform)selector._vietnamese.transform).Place(0, 0, Vector2.zero, buttonSize);
            ((RectTransform)selector._english.transform).Place(1, 0, Vector2.zero, buttonSize);
            // Nút 56px: lề chữ mặc định (16px) khiến "EN" xuống dòng và bị cắt còn "E".
            foreach (var label in root.GetComponentsInChildren<Text>())
            {
                label.rectTransform.offsetMin = new Vector2(4, 6);
                label.rectTransform.offsetMax = new Vector2(-4, -6);
            }
            selector.Refresh();
            return selector;
        }

        private void OnEnable() => Localization.Changed += Refresh;
        private void OnDisable() => Localization.Changed -= Refresh;

        private void Refresh()
        {
            if (_vietnamese == null) return;
            bool vi = Localization.Language == GameLanguage.Vietnamese;
            _vietnamese.targetGraphic.color = vi ? PlayfieldUi.Amber : PlayfieldUi.Cream;
            _english.targetGraphic.color = vi ? PlayfieldUi.Cream : PlayfieldUi.Amber;
            _vietnamese.GetComponentInChildren<Text>().color = PlayfieldUi.Ink;
            _english.GetComponentInChildren<Text>().color = PlayfieldUi.Ink;
        }
    }
}
