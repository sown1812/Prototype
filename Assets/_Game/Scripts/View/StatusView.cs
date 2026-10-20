using System;
using Game.Data;
using UnityEngine;
using UnityEngine.UI;

namespace Game.View
{
    public sealed class StatusView : MonoBehaviour
    {
        public Text Message { get; private set; }

        public static StatusView Create(RectTransform parent, string name, string messageName,
            string detailKey, string buttonName, Action cancel, UiSkin skin)
        {
            var shade = Ui.Image(name, parent, new Color(0.04f, 0.10f, 0.12f, 0.8f));
            shade.rectTransform.Stretch();
            FullBleed.Apply(shade.rectTransform);
            var view = shade.gameObject.AddComponent<StatusView>();
            var panel = Ui.Surface("StatusPanel", shade.transform, Ui.Paper);
            panel.rectTransform.Place(0.5f, 0.5f, Vector2.zero, new Vector2(820, 388));
            FitInParent.Apply(panel.rectTransform);
            Ui.Elevate(panel, 8);
            var iconPlate = Ui.Surface("StatusIcon", panel.transform, new Color(0.83f, 0.92f, 0.86f));
            iconPlate.rectTransform.Place(0.5f, 1, new Vector2(0, -28), new Vector2(72, 72));
            iconPlate.raycastTarget = false;
            if (skin != null && skin.iconTimer != null)
            {
                var icon = Ui.Image("Icon", iconPlate.transform, Color.white, skin.iconTimer);
                icon.rectTransform.Place(0.5f, 0.5f, Vector2.zero, new Vector2(48, 48));
                icon.raycastTarget = false;
            }
            view.Message = Ui.Text(messageName, panel.transform, "", 32, Ui.Dark);
            view.Message.rectTransform.Place(0.5f, 1, new Vector2(0, -108), new Vector2(740, 70));
            Ui.Emphasize(view.Message);
            var detail = Ui.LocalizedText("StatusDetail", panel.transform, detailKey, 22, Ui.Muted);
            detail.rectTransform.Place(0.5f, 1, new Vector2(0, -184), new Vector2(720, 62));
            var dots = BusyIndicator.Create(panel.transform);
            ((RectTransform)dots.transform).Place(0.5f, 1, new Vector2(0, -256), new Vector2(100, 28));
            var back = Ui.Button(buttonName, panel.transform, "", Ui.Secondary, cancel, skin != null ? skin.button : null);
            Ui.Localize(back, () => Localization.Get("back"));
            ((RectTransform)back.transform).Place(0.5f, 0, new Vector2(0, 24), new Vector2(320, 64));
            UiEntrance.Apply(shade.gameObject, cancel);
            shade.gameObject.SetActive(false);
            return view;
        }
    }
}
