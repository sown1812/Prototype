using UnityEngine;

namespace Game.View
{
    public sealed class CardFlip : MonoBehaviour
    {
        private Vector3 _home = Vector3.zero;

        public void Play(float delay)
        {
            StopAllCoroutines();
            if (_home == Vector3.zero) _home = transform.localScale;
            transform.localScale = _home;
            StartCoroutine(Fx.Flip((RectTransform)transform, delay));
        }
        private void OnDisable()
        {
            StopAllCoroutines();
            if (_home != Vector3.zero) transform.localScale = _home;
        }
    }
}
