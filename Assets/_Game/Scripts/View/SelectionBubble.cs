using UnityEngine;
using UnityEngine.UI;

namespace Game.View
{
    /// <summary>Thông tin của ô đang chọn; bám cạnh ô, tránh mép màn và không chặn mua/kéo thả.</summary>
    public sealed class SelectionBubble : MonoBehaviour
    {
        private const float Gap = 26f;
        private const float Padding = 22f;
        private RectTransform _root;
        private RectTransform _parent;
        private RectTransform _footer;
        private RectTransform _target;
        private RectTransform[] _obstacles;
        private RectTransform _pointer;
        private Text _title;
        private Text _meta;
        private Text _description;
        private float _topInset;
        private readonly Vector3[] _corners = new Vector3[4];

        public static SelectionBubble Create(RectTransform parent, RectTransform footer, float topInset, RectTransform[] obstacles)
        {
            var panel = Ui.WoodSurface("UnitDetails", parent);
            panel.color = new Color(0.18f, 0.12f, 0.075f, 1f);
            panel.raycastTarget = false;
            panel.rectTransform.Place(0.5f, 0.5f, Vector2.zero, new Vector2(410, 220));
            Ui.Elevate(panel, 7f);
            // Lớp vẽ riêng trên cùng: các HUD dựng SAU bong bóng (danh sách người chơi của màn TFT) không còn
            // vẽ đè lên nó. Không thêm GraphicRaycaster – bong bóng vốn không nhận chạm.
            var layer = panel.gameObject.AddComponent<Canvas>();
            layer.overrideSorting = true;
            layer.sortingOrder = 50;
            var group = panel.gameObject.AddComponent<CanvasGroup>();
            group.blocksRaycasts = false;
            group.interactable = false;
            var bubble = panel.gameObject.AddComponent<SelectionBubble>();
            bubble._root = panel.rectTransform;
            bubble._parent = parent;
            bubble._footer = footer;
            bubble._topInset = topInset;
            bubble._obstacles = obstacles;
            var pointerRect = Ui.Rect("Pointer", panel.transform);
            var pointer = pointerRect.gameObject.AddComponent<BubblePointer>();
            pointer.color = panel.color;
            pointer.raycastTarget = false;
            pointerRect.Place(0.5f, 0.5f, Vector2.zero, new Vector2(28, 18));
            bubble._pointer = pointerRect;
            // Viền vàng pixel cho khớp các panel khác; ui_frame rỗng ruột nên chỉ vẽ phần gờ.
            // Ngoài màn TFT thì TftArt.Ui trả null và SkinPanel để Image trong suốt, nên các màn SAP cũ
            // giữ nguyên bong bóng gỗ trơn như trước.
            var frame = Game.View.Tft.PixelUi.SkinPanel(
                Ui.Image("Frame", panel.transform, Color.white), Game.View.Tft.TftArt.Ui("ui_frame"), Color.clear);
            frame.raycastTarget = false;
            frame.rectTransform.Stretch();
            frame.rectTransform.offsetMin = new Vector2(-6, -6);
            frame.rectTransform.offsetMax = new Vector2(6, 6);
            // U0: cỡ chữ theo vai trò. Bong bóng cũng dùng được vì nó chỉ hiện trong các màn TFT.
            bubble._title = Game.View.Tft.PixelUi.Label("Name", panel.transform, "", Game.View.Tft.PixelUi.TextRole.BlockTitle, Ui.OnWood, TextAnchor.UpperLeft);
            bubble._meta = Game.View.Tft.PixelUi.Label("Meta", panel.transform, "", Game.View.Tft.PixelUi.TextRole.Caption, Ui.Gold, TextAnchor.UpperLeft);
            bubble._description = Game.View.Tft.PixelUi.Label("Info", panel.transform, "", Game.View.Tft.PixelUi.TextRole.Body, Ui.OnWood, TextAnchor.UpperLeft);
            bubble.Hide();
            return bubble;
        }

        public void Show(RectTransform target, string title, string meta, string description)
        {
            _target = target;
            _title.text = title;
            _meta.text = meta;
            _description.text = KeepGroupsWhole(description);
            gameObject.SetActive(true);
            transform.SetAsLastSibling();
            FitContent();
            Position();
        }

        /// <summary>
        /// Dòng chỉ số có dạng "HP 402 · AD 85 · AS 0.75". Unity xuống dòng ở mọi khoảng trắng nên nó cắt
        /// giữa nhãn và số ("AS" một dòng, "0.75" dòng sau). Thay khoảng trắng BÊN TRONG mỗi cụm bằng
        /// khoảng trắng không ngắt, chỉ để lại chỗ ngắt ở dấu "·".
        /// </summary>
        private static string KeepGroupsWhole(string text)
        {
            if (string.IsNullOrEmpty(text) || text.IndexOf('·') < 0) return text;
            var builder = new System.Text.StringBuilder(text.Length);
            foreach (string line in text.Split('\n'))
            {
                if (builder.Length > 0) builder.Append('\n');
                string[] groups = line.Split('·');
                for (int i = 0; i < groups.Length; i++)
                {
                    if (i > 0) builder.Append(" · ");
                    builder.Append(groups[i].Trim().Replace(' ', '\u00A0'));
                }
            }
            return builder.ToString();
        }

        /// <summary>Vùng bong bóng nên né (bảng/HUD dựng sau khi tạo bong bóng).</summary>
        public void SetObstacles(RectTransform[] obstacles) => _obstacles = obstacles;

        public void Hide()
        {
            _target = null;
            gameObject.SetActive(false);
        }

        private Rect Viewport()
        {
            var area = _parent.rect;
            // Also support previews/tests before their canvas has received a layout pass.
            if (area.width < 320 || area.height < 320)
            {
                var reference = ScreenLayout.Portrait ? ScreenLayout.PortraitReference
                    : ScreenLayout.Compact ? ScreenLayout.CompactReference : ScreenLayout.DesktopReference;
                area = new Rect(-reference / 2, reference);
            }
            float bottom = _footer != null ? Bounds(_footer).yMax + 16 : area.yMin + 16;
            return Rect.MinMaxRect(area.xMin + 18, bottom, area.xMax - 18, area.yMax - _topInset);
        }

        private void FitContent()
        {
            float width = Mathf.Min(ScreenLayout.Portrait ? 420 : 410, Viewport().width);
            _root.sizeDelta = new Vector2(width, 240);
            float inner = width - 2 * Padding;
            SetTextRect(_title, Padding, inner, 44);
            float titleHeight = Mathf.Max(38, _title.preferredHeight);
            SetTextRect(_title, Padding, inner, titleHeight);
            float metaTop = Padding + titleHeight + 2;
            SetTextRect(_meta, metaTop, inner, 28);
            float descriptionTop = metaTop + 36;
            SetTextRect(_description, descriptionTop, inner, 100);
            float descriptionHeight = _description.preferredHeight + 4;
            _root.sizeDelta = new Vector2(width, descriptionTop + descriptionHeight + Padding);
            SetTextRect(_description, descriptionTop, inner, descriptionHeight);
        }

        private static void SetTextRect(Text text, float top, float width, float height)
        {
            text.rectTransform.Place(0, 1, new Vector2(Padding, -top), new Vector2(width, height));
        }

        private void LateUpdate()
        {
            if (_target == null || !_target.gameObject.activeInHierarchy) { Hide(); return; }
            // Screen size and safe area can change while the same item remains selected.
            if (!Mathf.Approximately(_root.rect.width, Mathf.Min(ScreenLayout.Portrait ? 420 : 410, Viewport().width))) FitContent();
            Position();
        }

        private Rect Bounds(RectTransform rect)
        {
            rect.GetWorldCorners(_corners);
            Vector2 min = _parent.InverseTransformPoint(_corners[0]);
            Vector2 max = min;
            for (int i = 1; i < 4; i++)
            {
                Vector2 point = _parent.InverseTransformPoint(_corners[i]);
                min = Vector2.Min(min, point);
                max = Vector2.Max(max, point);
            }
            return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
        }

        private void Position()
        {
            if (_target == null) return;
            var target = Bounds(_target);
            var viewport = Viewport();
            var size = _root.rect.size;
            var half = size / 2;
            var best = Vector2.zero;
            float bestScore = float.PositiveInfinity;
            // Prefer above/below; shifting to either edge can keep adjacent pets visible.
            for (int side = 0; side < 4; side++)
                for (int alignment = 0; alignment < (side < 2 ? 3 : 1); alignment++)
                {
                    float x = alignment == 0 ? target.center.x : alignment == 1 ? target.xMin + half.x : target.xMax - half.x;
                    var desired = side == 0 ? new Vector2(x, target.yMax + Gap + half.y)
                        : side == 1 ? new Vector2(x, target.yMin - Gap - half.y)
                        : side == 2 ? new Vector2(target.xMax + Gap + half.x, target.center.y)
                        : new Vector2(target.xMin - Gap - half.x, target.center.y);
                    var center = new Vector2(Mathf.Clamp(desired.x, viewport.xMin + half.x, viewport.xMax - half.x),
                        Mathf.Clamp(desired.y, viewport.yMin + half.y, viewport.yMax - half.y));
                    var candidate = new Rect(center - half, size);
                    float score = Overlap(candidate, target) * 1000 + (desired - center).sqrMagnitude * 0.1f + side * 12;
                    if (_obstacles != null)
                        foreach (var obstacle in _obstacles)
                            if (obstacle != null && obstacle.gameObject.activeInHierarchy && !obstacle.IsChildOf(_target))
                                score += Overlap(candidate, Bounds(obstacle));
                    if (score >= bestScore) continue;
                    bestScore = score;
                    best = center;
                }
            _root.anchoredPosition = best - _parent.rect.center;
            var offset = target.center - best;
            float pointerX = Mathf.Clamp(offset.x, -half.x + 28, half.x - 28);
            float pointerY = Mathf.Clamp(offset.y, -half.y + 28, half.y - 28);
            if (target.yMax <= best.y - half.y + 1)
            {
                _pointer.anchoredPosition = new Vector2(pointerX, -half.y - 8);
                _pointer.localRotation = Quaternion.identity;
            }
            else if (target.yMin >= best.y + half.y - 1)
            {
                _pointer.anchoredPosition = new Vector2(pointerX, half.y + 8);
                _pointer.localRotation = Quaternion.Euler(0, 0, 180);
            }
            else
            {
                _pointer.anchoredPosition = new Vector2(offset.x > 0 ? half.x + 8 : -half.x - 8, pointerY);
                _pointer.localRotation = Quaternion.Euler(0, 0, offset.x > 0 ? 90 : -90);
            }
        }

        private static float Overlap(Rect a, Rect b)
            => Mathf.Max(0, Mathf.Min(a.xMax, b.xMax) - Mathf.Max(a.xMin, b.xMin))
                * Mathf.Max(0, Mathf.Min(a.yMax, b.yMax) - Mathf.Max(a.yMin, b.yMin));
    }
}
