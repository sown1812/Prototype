using UnityEngine;
using UnityEngine.UI;

namespace Game.View
{
    /// <summary>
    /// Chỗ đứng của một quân/món ở pha chuẩn bị (kiểu Super Auto Pets): bệ gỗ dưới chân thay cho thẻ giấy,
    /// vầng sáng phía sau khi đang chọn (vàng) hoặc thả được vào (xanh). Ô bấm phía trên giữ nguyên, chỉ trong suốt.
    /// </summary>
    public sealed class StageSpot : MonoBehaviour
    {
        private static readonly Color Wood = new Color32(202, 198, 164, 255);
        private static readonly Color WoodEdge = new Color32(126, 125, 94, 255);
        private static readonly Color EmptyWood = new Color32(190, 188, 154, 255);
        private static readonly Color SelectedGlow = new Color32(255, 235, 103, 255);
        private static readonly Color TargetGlow = new Color32(181, 239, 146, 255);

        private Image _pedestal;
        private Image _top;
        private Image _glow;
        private bool _illustrated;

        /// <param name="feetY">Độ cao chân quân trong ô (toạ độ tâm ô).</param>
        public static StageSpot Attach(Image slot, float feetY, Sprite stone = null)
        {
            slot.color = Color.clear; // vẫn nhận bấm/kéo thả
            var spot = slot.gameObject.AddComponent<StageSpot>();
            spot._illustrated = stone != null;
            spot._glow = Ui.Ellipse("Glow", slot.transform, SelectedGlow);
            spot._glow.rectTransform.Place(0.5f, 0.5f, new Vector2(0, feetY), new Vector2(174, 68));
            spot._glow.enabled = false;
            spot._pedestal = stone != null ? Ui.Image("Pedestal", slot.transform, Color.white, stone) : Ui.Surface("Pedestal", slot.transform, Wood);
            spot._pedestal.rectTransform.Place(0.5f, 0.5f, new Vector2(0, feetY - 3), new Vector2(166, 58));
            spot._pedestal.raycastTarget = false;
            if (stone == null)
            {
                var edge = spot._pedestal.gameObject.AddComponent<Outline>();
                edge.effectColor = WoodEdge;
                edge.effectDistance = new Vector2(2, -2);
            }
            Ui.Elevate(spot._pedestal, 4);
            spot._top = Ui.Surface("PedestalTop", spot._pedestal.transform, new Color(1f, 1f, 0.85f, 0.32f));
            spot._top.rectTransform.Place(0.5f, 1, new Vector2(0, -5), new Vector2(128, 5));
            spot._top.raycastTarget = false;
            // Sau lưng mọi thứ khác trong ô (quân, chữ "Ô trống", băng).
            spot._pedestal.transform.SetAsFirstSibling();
            spot._glow.transform.SetAsFirstSibling();
            return spot;
        }

        public bool Glowing => _glow.enabled;

        public void Set(bool occupied, bool selected, bool targetable)
        {
            _pedestal.color = _illustrated ? (occupied ? Color.white : new Color(0.88f, 0.92f, 0.84f)) : occupied ? Wood : EmptyWood;
            _top.enabled = occupied && !_illustrated;
            _glow.enabled = selected || targetable;
            _glow.color = selected ? SelectedGlow : TargetGlow;
        }
    }
}
