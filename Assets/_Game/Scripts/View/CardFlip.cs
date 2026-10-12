using UnityEngine;

namespace Game.View
{
    public sealed class CardFlip : MonoBehaviour
    {
        public void Play(float delay)
        {
            StopAllCoroutines();
            transform.localScale = Vector3.one;
            StartCoroutine(Fx.Flip((RectTransform)transform, delay));
        }
        private void OnDisable()
        {
            StopAllCoroutines();
            transform.localScale = Vector3.one;
        }
    }
}
