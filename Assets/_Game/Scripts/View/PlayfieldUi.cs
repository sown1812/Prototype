using System;
using UnityEngine;
using UnityEngine.UI;

namespace Game.View
{
    /// <summary>Small, opaque controls with crisp outlines for the playable field.</summary>
    public static class PlayfieldUi
    {
        public const float TopInset = 154f;
        public static readonly Color Ink = new Color32(35, 43, 31, 255);
        public static readonly Color Cream = new Color32(255, 248, 221, 255);
        public static readonly Color Amber = new Color32(255, 190, 53, 255);

        public static Image Frame(string name, Transform parent, Color color)
        {
            var frame = Ui.Surface(name, parent, color);
            var line = frame.gameObject.AddComponent<Outline>();
            line.effectColor = Ink;
            line.effectDistance = new Vector2(2, -2);
            Bevel(frame.transform, 0.32f);
            return frame;
        }

        public static Button Button(string name, Transform parent, Color color, Action action, Sprite face = null)
        {
            var button = Ui.Button(name, parent, "", color, action, face);
            var line = button.gameObject.AddComponent<Outline>();
            line.effectColor = Ink;
            line.effectDistance = face != null ? new Vector2(1, -1) : new Vector2(3, -3);
            var text = button.GetComponentInChildren<Text>();
            text.color = Ink;
            text.resizeTextMinSize = 19;
            text.resizeTextMaxSize = 32;
            return button;
        }

        public static Text Sign(string name, Transform parent, Func<string> text, int size, Sprite wood = null)
        {
            var title = Ui.Plate(name, parent, text, size);
            title.color = Ink;
            var plate = title.transform.parent.GetComponent<Image>();
            if (wood != null)
            {
                // Ảnh tấm ván có lề trong suốt (~22% trên, ~25% dưới) và hai đầu chạm khắc: kéo giãn nguyên ảnh
                // rồi đệm chữ vào phần ván phẳng ở giữa, tránh 9-slice đè chữ lên mép/đinh.
                // Ván là con bỏ qua layout: Image Simple trên chính viên sẽ báo kích thước gốc của ảnh cho ContentSizeFitter.
                plate.color = Color.clear;
                var board = Ui.Image("Wood", plate.transform, Color.white, wood);
                board.type = Image.Type.Simple;
                board.preserveAspect = false;
                board.raycastTarget = false;
                board.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
                board.rectTransform.Stretch();
                board.transform.SetAsFirstSibling();
                Ui.Elevate(board, 4);
                var layout = plate.GetComponent<HorizontalLayoutGroup>();
                layout.padding = new RectOffset(size * 8 / 5, size * 8 / 5, size * 4 / 5, size * 9 / 10);
                return title;
            }
            plate.color = new Color32(236, 175, 80, 255);
            var edge = plate.gameObject.AddComponent<Outline>();
            edge.effectColor = new Color32(133, 88, 37, 255);
            edge.effectDistance = new Vector2(2, -2);
            return title;
        }

        private static void Bevel(Transform frame, float strength)
        {
            var highlight = Ui.Surface("RimLight", frame, new Color(1, 1, 1, strength));
            highlight.rectTransform.anchorMin = new Vector2(0, 1);
            highlight.rectTransform.anchorMax = Vector2.one;
            highlight.rectTransform.offsetMin = new Vector2(12, -4);
            highlight.rectTransform.offsetMax = new Vector2(-12, -1);
            highlight.raycastTarget = false;
            var shade = Ui.Surface("RimShade", frame, new Color(0.12f, 0.08f, 0.03f, strength * 0.5f));
            shade.rectTransform.anchorMin = Vector2.zero;
            shade.rectTransform.anchorMax = Vector2.right;
            shade.rectTransform.offsetMin = new Vector2(12, 1);
            shade.rectTransform.offsetMax = new Vector2(-12, 4);
            shade.raycastTarget = false;
        }
    }
}
