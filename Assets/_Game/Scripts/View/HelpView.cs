using Game.Data;
using UnityEngine;
using UnityEngine.UI;

namespace Game.View
{
    public sealed class HelpView : MonoBehaviour
    {
        private Button _replay;

        public static HelpView Create(RectTransform parent, UiSkin skin)
        {
            var shade = Ui.Image("Help", parent, new Color(0.04f, 0.10f, 0.12f, 0.82f));
            shade.rectTransform.Stretch();
            FullBleed.Apply(shade.rectTransform);
            var view = shade.gameObject.AddComponent<HelpView>();
            var panel = Ui.Surface("HelpPanel", shade.transform, Ui.Paper);
            panel.rectTransform.Place(0.5f, 0.5f, new Vector2(0, ScreenLayout.Compact ? -36 : -28), new Vector2(1140, 780));
            FitInParent.Apply(panel.rectTransform);
            Ui.Elevate(panel, 8);
            var title = Ui.LocalizedText("HelpTitle", panel.transform, "how_to_play", 42, Ui.Dark);
            title.rectTransform.Place(0.5f, 1, new Vector2(0, -24), new Vector2(1040, 64));
            Ui.Emphasize(title);
            var intro = Ui.LocalizedText("HelpIntro", panel.transform, "help_intro", 22, Ui.Muted);
            intro.rectTransform.Place(0.5f, 1, new Vector2(0, -86), new Vector2(1020, 42));
            for (int i = 0; i < 4; i++)
            {
                var card = Ui.Surface("HelpStep" + i, panel.transform, Color.white);
                card.raycastTarget = false;
                card.rectTransform.Place(0, 1, new Vector2(32 + i % 2 * 556, -146 - i / 2 * 254), new Vector2(520, 232));
                var number = Ui.Surface("StepNumber", card.transform, Ui.Accent);
                number.raycastTarget = false;
                number.rectTransform.Place(1, 1, new Vector2(-20, -20), new Vector2(40, 40));
                var digit = Ui.Text("Number", number.transform, (i + 1).ToString(), 22, Color.white);
                digit.rectTransform.Stretch();
                Ui.Emphasize(digit);
                var heading = Ui.LocalizedText("StepTitle", card.transform, "help_step" + i, 27, Ui.Dark, TextAnchor.MiddleLeft);
                heading.rectTransform.Place(0, 1, new Vector2(24, -20), new Vector2(412, 44));
                Ui.Emphasize(heading);
                var body = Ui.LocalizedText("StepBody", card.transform, "help_body" + i, 22, Ui.Muted, TextAnchor.UpperLeft);
                body.rectTransform.Place(0, 1, new Vector2(24, -82), new Vector2(472, 126));
            }
            var close = Ui.Button("CloseHelp", panel.transform, "", Ui.Accent, view.Hide, skin != null ? skin.button : null);
            Ui.Localize(close, () => Localization.Get("got_it"));
            ((RectTransform)close.transform).Place(0.5f, 0, new Vector2(190, 28), new Vector2(320, 68));
            // Bật lại hướng dẫn tương tác cho ván chơi với máy kế tiếp.
            Button replay = null;
            replay = Ui.Button("ReplayTutorial", panel.transform, "", Ui.Secondary, () =>
            {
                TutorialView.Completed = false;
                replay.interactable = false;
            }, skin != null ? skin.button : null);
            Ui.Localize(replay, () => Localization.Get(TutorialView.Completed ? "replay_tutorial" : "tutorial_queued"));
            ((RectTransform)replay.transform).Place(0.5f, 0, new Vector2(-190, 28), new Vector2(360, 68));
            view._replay = replay;
            UiEntrance.Apply(shade.gameObject, view.Hide);
            view.Hide();
            return view;
        }

        public void Show()
        {
            transform.SetAsLastSibling();
            gameObject.SetActive(true);
            _replay.interactable = TutorialView.Completed;
            _replay.SetLabel(Localization.Get(TutorialView.Completed ? "replay_tutorial" : "tutorial_queued"));
        }
        public void Hide() => gameObject.SetActive(false);
    }
}
