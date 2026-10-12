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
            var root = Ui.Rect("LanguageSelector", canvas).Place(1, 1, new Vector2(-56, -40), new Vector2(300, 82));
            var selector = root.gameObject.AddComponent<LanguageSelector>();
            var title = Ui.LocalizedText("Language", root, "language", 18, Ui.Muted, TextAnchor.MiddleLeft);
            title.rectTransform.Place(0, 1, Vector2.zero, new Vector2(300, 24));
            selector._vietnamese = Ui.Button("Vietnamese", root, "Tiếng Việt", Ui.Accent,
                () => Localization.SetLanguage(GameLanguage.Vietnamese), skin != null ? skin.button : null);
            selector._english = Ui.Button("English", root, "English", Ui.Secondary,
                () => Localization.SetLanguage(GameLanguage.English), skin != null ? skin.button : null);
            ((RectTransform)selector._vietnamese.transform).Place(0, 0, Vector2.zero, new Vector2(146, 48));
            ((RectTransform)selector._english.transform).Place(1, 0, Vector2.zero, new Vector2(146, 48));
            selector.Refresh();
            return selector;
        }

        private void OnEnable() => Localization.Changed += Refresh;
        private void OnDisable() => Localization.Changed -= Refresh;

        private void Refresh()
        {
            if (_vietnamese == null) return;
            bool vi = Localization.Language == GameLanguage.Vietnamese;
            _vietnamese.targetGraphic.color = vi ? Ui.Accent : new Color(0.82f, 0.85f, 0.82f);
            _english.targetGraphic.color = vi ? new Color(0.82f, 0.85f, 0.82f) : Ui.Accent;
            _vietnamese.GetComponentInChildren<Text>().color = vi ? Color.white : Ui.Dark;
            _english.GetComponentInChildren<Text>().color = vi ? Ui.Dark : Color.white;
        }
    }
}
