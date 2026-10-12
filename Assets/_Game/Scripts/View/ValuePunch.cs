using UnityEngine;

namespace Game.View
{
    /// <summary>Restartable emphasis for a HUD value.</summary>
    public sealed class ValuePunch : MonoBehaviour
    {
        public void Play()
        {
            StopAllCoroutines();
            transform.localScale = Vector3.one;
            StartCoroutine(Fx.Punch(transform));
        }

        private void OnDisable()
        {
            StopAllCoroutines();
            transform.localScale = Vector3.one;
        }
    }
}
