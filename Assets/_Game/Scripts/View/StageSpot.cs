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
        private static readonly Color Wood = new Color(0.56f, 0.38f, 0.22f);
        private static readonly Color WoodEdge = new Color(0.27f, 0.16f, 0.08f, 0.95f);
        private static readonly Color EmptyWood = new Color(1f, 1f, 1f, 0.30f);
        private static readonly Color SelectedGlow = new Color(1f, 0.84f, 0.30f, 0.75f);
        private static readonly Color TargetGlow = new Color(0.55f, 0.95f, 0.50f, 0.65f);

        private Image _pedestal;
        private Image _top;
        private Image _glow;

        /// <param name="feetY">Độ cao chân quân trong ô (toạ độ tâm ô).</param>
        public static StageSpot Attach(Image slot, float feetY)
        {
            slot.color = Color.clear; // vẫn nhận bấm/kéo thả
            var spot = slot.gameObject.AddComponent<StageSpot>();
            spot._glow = Ui.Ellipse("Glow", slot.transform, SelectedGlow);
            spot._glow.rectTransform.Place(0.5f, 0.5f, new Vector2(0, feetY + 78), new Vector2(210, 230));
            spot._glow.enabled = false;
            spot._pedestal = Ui.Surface("Pedestal", slot.transform, Wood);
            spot._pedestal.rectTransform.Place(0.5f, 0.5f, new Vector2(0, feetY), new Vector2(150, 30));
            spot._pedestal.raycastTarget = false;
            var edge = spot._pedestal.gameObject.AddComponent<Outline>();
            edge.effectColor = WoodEdge;
            edge.effectDistance = new Vector2(2, -2);
            spot._top = Ui.Surface("PedestalTop", spot._pedestal.transform, new Color(1f, 1f, 1f, 0.22f));
            spot._top.rectTransform.Place(0.5f, 1, new Vector2(0, -3), new Vector2(136, 10));
            spot._top.raycastTarget = false;
            // Sau lưng mọi thứ khác trong ô (quân, chữ "Ô trống", băng).
            spot._pedestal.transform.SetAsFirstSibling();
            spot._glow.transform.SetAsFirstSibling();
            return spot;
        }

        public bool Glowing => _glow.enabled;

        public void Set(bool occupied, bool selected, bool targetable)
        {
            _pedestal.color = occupied ? Wood : EmptyWood;
            _top.enabled = occupied;
            _glow.enabled = selected || targetable;
            _glow.color = selected ? SelectedGlow : TargetGlow;
        }
    }
}
