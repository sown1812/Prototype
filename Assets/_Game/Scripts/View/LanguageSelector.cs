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
            bool compact = ScreenLayout.Compact || ScreenLayout.Portrait;
            var root = ScreenLayout.Portrait
                ? Ui.Rect("LanguageSelector", canvas).Place(1, 1, new Vector2(-14, -94), new Vector2(200, 52))
                : compact
                ? Ui.Rect("LanguageSelector", canvas).Place(1, 1, new Vector2(-20, -16), new Vector2(200, 56))
                : Ui.Rect("LanguageSelector", canvas).Place(1, 1, new Vector2(-56, -40), new Vector2(300, 82));
            var selector = root.gameObject.AddComponent<LanguageSelector>();
            var plate = Ui.Surface("LanguagePlate", root, Ui.Paper);
            plate.rectTransform.Place(0.5f, 0.5f, Vector2.zero, compact ? new Vector2(212, 64) : new Vector2(316, 96));
            plate.raycastTarget = false;
            Ui.Elevate(plate, 3f);
            if (!compact)
            {
                var title = Ui.LocalizedText("Language", root, "language", 18, Ui.Muted, TextAnchor.MiddleLeft);
                title.rectTransform.Place(0, 1, Vector2.zero, new Vector2(300, 32));
            }
            selector._vietnamese = Ui.Button("Vietnamese", root, compact ? "VI" : "Tiếng Việt", Ui.Accent,
                () => Localization.SetLanguage(GameLanguage.Vietnamese), skin != null ? skin.button : null);
            selector._english = Ui.Button("English", root, compact ? "EN" : "English", Ui.Secondary,
                () => Localization.SetLanguage(GameLanguage.English), skin != null ? skin.button : null);
            var buttonSize = compact ? new Vector2(96, ScreenLayout.Portrait ? 52 : 56) : new Vector2(146, 48);
            ((RectTransform)selector._vietnamese.transform).Place(0, 0, Vector2.zero, buttonSize);
            ((RectTransform)selector._english.transform).Place(1, 0, Vector2.zero, buttonSize);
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
