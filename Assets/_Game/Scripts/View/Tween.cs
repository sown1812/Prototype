using System.Collections;
using UnityEngine;

namespace Game.View
{
    /// <summary>Tween tối giản bằng coroutine.</summary>
    public static class Tween
    {
        public static IEnumerator Move(RectTransform rt, Vector2 to, float duration)
        {
            if (rt == null) yield break;
            Vector2 from = rt.anchoredPosition;
            for (float t = 0; t < duration; t += Time.deltaTime)
            {
                if (rt == null) yield break;
                rt.anchoredPosition = Vector2.LerpUnclamped(from, to, Smooth(t / duration));
                yield return null;
            }
            if (rt != null) rt.anchoredPosition = to;
        }

        public static IEnumerator Scale(Transform tr, float to, float duration)
        {
            if (tr == null) yield break;
            float from = tr.localScale.x;
            for (float t = 0; t < duration; t += Time.deltaTime)
            {
                if (tr == null) yield break;
                tr.localScale = Vector3.one * Mathf.LerpUnclamped(from, to, Smooth(t / duration));
                yield return null;
            }
            if (tr != null) tr.localScale = Vector3.one * to;
        }

        public static IEnumerator Fade(CanvasGroup cg, float to, float duration)
        {
            if (cg == null) yield break;
            float from = cg.alpha;
            for (float t = 0; t < duration; t += Time.deltaTime)
            {
                if (cg == null) yield break;
                cg.alpha = Mathf.Lerp(from, to, t / duration);
                yield return null;
            }
            if (cg != null) cg.alpha = to;
        }

        private static float Smooth(float x) => x * x * (3f - 2f * x);
    }
}
