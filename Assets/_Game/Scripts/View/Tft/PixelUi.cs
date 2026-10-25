using System;
using UnityEngine;
using UnityEngine.UI;

namespace Game.View.Tft
{
    /// <summary>Small uGUI factory for the TFT pixel skin, with readable flat-color fallbacks.</summary>
    public static class PixelUi
    {
        public static readonly Color[] CostColors =
        {
            Color.clear,
            Parse("#8b9bb4"), Parse("#63c74d"), Parse("#0099db"), Parse("#b55088"), Parse("#feae34")
        };

        public static Image Panel(string name, Transform parent, Sprite uiPanel = null)
            => Sliced(name, parent, uiPanel, new Color(0.11f, 0.16f, 0.24f, 0.96f));

        public static Button Button(string name, Transform parent, string label, Action onClick, Sprite uiButton = null)
        {
            var image = Sliced(name, parent, uiButton, new Color(0.36f, 0.23f, 0.12f, 1f));
            var button = image.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            if (onClick != null) button.onClick.AddListener(() => onClick());
            var text = Ui.Text("Label", image.transform, label, 26, Color.white);
            text.rectTransform.Stretch();
            text.rectTransform.offsetMin = new Vector2(12, 5);
            text.rectTransform.offsetMax = new Vector2(-12, -5);
            Ui.Emphasize(text);
            return button;
        }

        public static Image CardFrame(string name, Transform parent, int cost, Sprite uiCardFrame = null)
            => Sliced(name, parent, uiCardFrame, CostColor(cost));

        public static Image Icon(string name, Transform parent, Sprite sprite)
        {
            var image = Ui.Image(name, parent, sprite != null ? Color.white : new Color(1f, 1f, 1f, 0.18f), sprite);
            image.rectTransform.sizeDelta = new Vector2(24, 24);
            image.preserveAspect = true;
            return image;
        }

        public static Color CostColor(int cost) => CostColors[Mathf.Clamp(cost, 1, 5)];

        private static Image Sliced(string name, Transform parent, Sprite sprite, Color fallback)
        {
            var image = Ui.Image(name, parent, sprite != null ? Color.white : fallback, sprite);
            image.type = sprite != null ? Image.Type.Sliced : Image.Type.Simple;
            image.preserveAspect = false;
            return image;
        }

        private static Color Parse(string html)
        {
            ColorUtility.TryParseHtmlString(html, out Color color);
            return color;
        }
    }
}
