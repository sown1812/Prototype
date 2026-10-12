using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Game.View
{
    public sealed class PrepDropTarget : MonoBehaviour, IDropHandler
    {
        private Action _drop;
        public void Configure(Action drop) => _drop = drop;
        public void OnDrop(PointerEventData data) { if (data.button == PointerEventData.InputButton.Left) _drop?.Invoke(); }
    }
}
