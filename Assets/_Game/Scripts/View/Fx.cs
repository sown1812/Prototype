using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace Game.View
{
    /// <summary>Hiệu ứng UI: hạt nổ, đạn bay vòng cung, rung, nhảy.</summary>
    public static class Fx
    {
        public static void Clear(Transform parent)
        {
            if (parent == null) return;
            foreach (var effect in parent.GetComponentsInChildren<FxTransient>(true)) UnityEngine.Object.Destroy(effect.gameObject);
        }

        public static CanvasGroup FrozenFrame(RectTransform parent)
        {
            var root = Ui.Rect("IceBorder", parent).Stretch();
            var group = root.gameObject.AddComponent<CanvasGroup>();
            group.blocksRaycasts = false;
            group.interactable = false;
            group.alpha = 0;
            for (int i = 0; i < 4; i++)
            {
                var edge = Ui.Image("IceEdge", root, new Color(0.3f, 0.78f, 1f, 0.9f));
                edge.raycastTarget = false;
                var rt = edge.rectTransform;
                bool vertical = i < 2;
                rt.anchorMin = vertical ? new Vector2(i, 0) : new Vector2(0, i - 2);
                rt.anchorMax = vertical ? new Vector2(i, 1) : new Vector2(1, i - 2);
                rt.sizeDelta = vertical ? new Vector2(4, 0) : new Vector2(0, 4);
            }
            return group;
        }

        public static IEnumerator Flip(RectTransform card, float delay)
        {
            if (delay > 0) yield return new WaitForSeconds(delay);
            if (card == null) yield break;
            Vector3 home = card.localScale;
            for (float t = 0; t < 0.3f; t += Time.deltaTime)
            {
                if (card == null) yield break;
                card.localScale = new Vector3(home.x * Mathf.Abs(1 - 2 * t / 0.3f), home.y, home.z);
                yield return null;
            }
            if (card != null) card.localScale = home;
        }

        /// <summary>Nổ các hạt tròn bay ra rồi mờ dần.</summary>
        public static void Burst(MonoBehaviour host, RectTransform parent, Vector2 pos, Color color, int count = 10, float speed = 380f, float life = 0.5f, Func<float> speedScale = null)
        {
            if (host == null || !host.isActiveAndEnabled) return;
            for (int i = 0; i < count; i++)
            {
                var img = Ui.Ellipse("Particle", parent, color);
                img.raycastTarget = false;
                img.gameObject.AddComponent<FxTransient>();
                float size = UnityEngine.Random.Range(10f, 22f);
                img.rectTransform.Place(0.5f, 0.5f, pos, new Vector2(size, size));
                float angle = UnityEngine.Random.Range(0f, Mathf.PI * 2f);
                var vel = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * UnityEngine.Random.Range(speed * 0.5f, speed);
                host.StartCoroutine(Particle(img, vel, life * UnityEngine.Random.Range(0.7f, 1.2f), speedScale));
            }
        }

        private static IEnumerator Particle(Image img, Vector2 vel, float life, Func<float> speedScale)
        {
            var rt = img.rectTransform;
            var c = img.color;
            for (float t = 0; t < life; t += Time.deltaTime * (speedScale?.Invoke() ?? 1f))
            {
                if (img == null) yield break;
                vel += Vector2.down * (900f * Time.deltaTime * (speedScale?.Invoke() ?? 1f));
                rt.anchoredPosition += vel * Time.deltaTime * (speedScale?.Invoke() ?? 1f);
                float k = 1f - t / life;
                c.a = k;
                img.color = c;
                rt.localScale = Vector3.one * (0.4f + 0.6f * k);
                yield return null;
            }
            if (img != null) UnityEngine.Object.Destroy(img.gameObject);
        }

        /// <summary>Đạn tròn bay vòng cung từ from tới to.</summary>
        public static IEnumerator Projectile(RectTransform parent, Vector2 from, Vector2 to, Color color, float duration, float arc = 160f, Func<float> speedScale = null)
        {
            var img = Ui.Ellipse("Projectile", parent, color);
            img.raycastTarget = false;
            img.gameObject.AddComponent<FxTransient>();
            img.rectTransform.Place(0.5f, 0.5f, from, new Vector2(28, 28));
            Ui.Outline(img);
            for (float t = 0; t < duration; t += Time.deltaTime * (speedScale?.Invoke() ?? 1f))
            {
                if (img == null) yield break;
                float k = t / duration;
                img.rectTransform.anchoredPosition = Vector2.Lerp(from, to, k) + Vector2.up * (Mathf.Sin(k * Mathf.PI) * arc);
                img.rectTransform.localRotation = Quaternion.Euler(0, 0, k * 720f);
                yield return null;
            }
            UnityEngine.Object.Destroy(img.gameObject);
        }

        /// <summary>Nhảy vòng cung từ vị trí hiện tại tới to (dùng cho tấn công / tiến lên).</summary>
        public static IEnumerator Hop(RectTransform rt, Vector2 to, float duration, float height, Func<float> speedScale = null)
        {
            if (rt == null) yield break;
            Vector2 from = rt.anchoredPosition;
            for (float t = 0; t < duration; t += Time.deltaTime * (speedScale?.Invoke() ?? 1f))
            {
                if (rt == null) yield break;
                float k = t / duration;
                rt.anchoredPosition = Vector2.Lerp(from, to, k) + Vector2.up * (Mathf.Sin(k * Mathf.PI) * height);
                yield return null;
            }
            if (rt != null) rt.anchoredPosition = to;
        }

        /// <summary>Rung ngang quanh vị trí hiện tại.</summary>
        public static IEnumerator Shake(RectTransform rt, float strength, float duration, Func<float> speedScale = null)
        {
            if (rt == null) yield break;
            Vector2 home = rt.anchoredPosition;
            for (float t = 0; t < duration; t += Time.deltaTime * (speedScale?.Invoke() ?? 1f))
            {
                if (rt == null) yield break;
                float k = 1f - t / duration;
                rt.anchoredPosition = home + new Vector2(UnityEngine.Random.Range(-1f, 1f), UnityEngine.Random.Range(-0.5f, 0.5f)) * (strength * k);
                yield return null;
            }
            if (rt != null) rt.anchoredPosition = home;
        }

        /// <summary>Phóng to rồi về 1 (nhấn mạnh con số/biểu tượng).</summary>
        public static IEnumerator Punch(Transform tr, float scale = 1.35f, float duration = 0.22f, Func<float> speedScale = null)
        {
            if (tr == null) yield break;
            Vector3 home = tr.localScale;
            for (float t = 0; t < duration; t += Time.deltaTime * (speedScale?.Invoke() ?? 1f))
            {
                if (tr == null) yield break;
                float k = t / duration;
                tr.localScale = home * (1f + (scale - 1f) * Mathf.Sin(k * Mathf.PI));
                yield return null;
            }
            if (tr != null) tr.localScale = home;
        }
    }
}
