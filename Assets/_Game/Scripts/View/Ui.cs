using System;
using UnityEngine;
using UnityEngine.UI;

namespace Game.View
{
    /// <summary>Hàm tiện ích dựng uGUI bằng code (không cần prefab).</summary>
    public static class Ui
    {
        private static Font _font;

        public static Font Font
        {
            get
            {
                if (_font == null) _font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                return _font;
            }
        }

        public static readonly Color Dark = new Color(0.13f, 0.12f, 0.16f);
        public static readonly Color Panel = new Color(0.2f, 0.19f, 0.25f, 0.92f);
        public static readonly Color Slot = new Color(1f, 1f, 1f, 0.12f);
        public static readonly Color Highlight = new Color(1f, 0.85f, 0.2f);
        public static readonly Color AttackColor = new Color(0.95f, 0.55f, 0.15f);
        public static readonly Color HealthColor = new Color(0.9f, 0.2f, 0.25f);
        public static readonly Color Gold = new Color(1f, 0.82f, 0.2f);
        public static readonly Color Good = new Color(0.4f, 0.9f, 0.4f);
        public static readonly Color Bad = new Color(1f, 0.35f, 0.35f);

        public static RectTransform Rect(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.layer = 5; // UI
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            return rt;
        }

        /// <summary>Đặt RectTransform theo anchor tâm (anchor = pivot = (ax, ay)).</summary>
        public static RectTransform Place(this RectTransform rt, float ax, float ay, Vector2 pos, Vector2 size)
        {
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(ax, ay);
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            return rt;
        }

        public static RectTransform Stretch(this RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
            return rt;
        }

        public static Image Image(string name, Transform parent, Color color, Sprite sprite = null)
        {
            var img = Rect(name, parent).gameObject.AddComponent<Image>();
            img.color = color;
            if (sprite != null)
            {
                img.sprite = sprite;
                img.type = sprite.border.sqrMagnitude > 0 ? UnityEngine.UI.Image.Type.Sliced : UnityEngine.UI.Image.Type.Simple;
                img.preserveAspect = sprite.border.sqrMagnitude <= 0;
            }
            return img;
        }

        public static Text Text(string name, Transform parent, string value, int size, Color color, TextAnchor anchor = TextAnchor.MiddleCenter)
        {
            var t = Rect(name, parent).gameObject.AddComponent<Text>();
            t.font = Font;
            t.text = value;
            t.fontSize = size;
            t.color = color;
            t.alignment = anchor;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.raycastTarget = false;
            return t;
        }

        public static Button Button(string name, Transform parent, string label, Color color, Action onClick, Sprite sprite = null)
        {
            var img = Image(name, parent, color, sprite);
            // Nút nhỏ hơn viền 9-slice của sprite bị bóp dẹt → kéo giãn nguyên hình.
            img.type = UnityEngine.UI.Image.Type.Simple;
            img.preserveAspect = false;
            var btn = img.gameObject.AddComponent<Button>();
            btn.targetGraphic = img;
            if (onClick != null) btn.onClick.AddListener(() => onClick());
            var t = Text("Label", img.transform, label, 30, Color.white);
            t.rectTransform.Stretch();
            t.fontStyle = FontStyle.Bold;
            Outline(t);
            return btn;
        }

        public static void Outline(Graphic g)
        {
            var o = g.gameObject.AddComponent<Outline>();
            o.effectColor = new Color(0, 0, 0, 0.8f);
            o.effectDistance = new Vector2(2, -2);
        }

        public static void SetLabel(this Button b, string label)
        {
            var t = b.GetComponentInChildren<Text>();
            if (t != null) t.text = label;
        }
    }
}
