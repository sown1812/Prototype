using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Game.View
{
    public enum DragOrigin { Shop, Food, Board }

    /// <summary>Pointer transport only; actions and eligibility belong to PrepController / Logic.</summary>
    public sealed class PrepDragSource : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        private Action<PointerEventData> _begin;
        private Action<PointerEventData> _move;
        private Action _end;
        public void Configure(Action<PointerEventData> begin, Action<PointerEventData> move, Action end)
        { _begin = begin; _move = move; _end = end; }
        public void OnBeginDrag(PointerEventData data) { if (data.button == PointerEventData.InputButton.Left) _begin?.Invoke(data); }
        public void OnDrag(PointerEventData data) { if (data.button == PointerEventData.InputButton.Left) _move?.Invoke(data); }
        public void OnEndDrag(PointerEventData data) => _end?.Invoke();
    }
}
