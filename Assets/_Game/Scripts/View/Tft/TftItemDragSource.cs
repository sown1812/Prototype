using UnityEngine;
using UnityEngine.EventSystems;

namespace Game.View.Tft
{
    public sealed class TftItemDragSource : MonoBehaviour, IBeginDragHandler, IEndDragHandler
    {
        public int Slot { get; set; }
        public TftPrepController Controller { get; set; }

        public void OnBeginDrag(PointerEventData eventData) => Controller?.BeginItemDrag(Slot);
        public void OnEndDrag(PointerEventData eventData) => Controller?.EndItemDrag(Slot, eventData.position);
    }
}
