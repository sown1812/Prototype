using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace Game.View
{
    /// <summary>
    /// Hiệu ứng hạt trên uGUI (không cần ParticleSystem / camera). Mọi hạt tự huỷ.
    /// Toạ độ là anchoredPosition trong parent (anchor giữa).
    /// </summary>
    public sealed class Vfx : MonoBehaviour
    {
        private static Vfx _runner;

        private static Vfx Runner
        {
            get
            {
                if (_runner == null)
                {
                    var go = new GameObject("VfxRunner");
                    if (Application.isPlaying) DontDestroyOnLoad(go);
                    _runner = go.AddComponent<Vfx>();
                }
                return _runner;
            }
        }

        public static void Run(IEnumerator routine) => Runner.StartCoroutine(routine);

        private static Image Particle(RectTransform parent, VfxShape shape, Color color, Vector2 pos, float size)
        {
            var img = Ui.Image("Vfx", parent, color, VfxTextures.Get(shape));
            img.type = Image.Type.Simple;
            img.preserveAspect = false;
            img.raycastTarget = false;
            img.rectTransform.Place(0.5f, 0.5f, pos, new Vector2(size, size));
            return img;
        }

        /// <summary>Tia lửa bắn ra, xoay theo hướng bay, có trọng lực.</summary>
        public static void Sparks(RectTransform parent, Vector2 pos, Color color, int count = 12, float speed = 520f)
        {
            if (parent == null) return;
            for (int i = 0; i < count; i++)
            {
                float a = Random.Range(0f, Mathf.PI * 2f);
                var vel = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * Random.Range(speed * 0.4f, speed);
                var img = Particle(parent, VfxShape.Spark, color, pos, Random.Range(26f, 44f));
                Run(Fly(img, vel, Random.Range(0.25f, 0.45f), 1100f, true, 0f, 1f, 0.2f));
            }
        }

        /// <summary>Sao lấp lánh bay lên và xoay (buff, lên cấp).</summary>
        public static void Stars(RectTransform parent, Vector2 pos, Color color, int count = 8)
        {
            if (parent == null) return;
            for (int i = 0; i < count; i++)
            {
                var vel = new Vector2(Random.Range(-160f, 160f), Random.Range(160f, 360f));
                var img = Particle(parent, VfxShape.Star, color, pos + Random.insideUnitCircle * 30f, Random.Range(22f, 40f));
                Run(Fly(img, vel, Random.Range(0.6f, 0.9f), -120f, false, Random.Range(-360f, 360f), 1f, 0.3f));
            }
        }

        /// <summary>Khói bung ra rồi tan (bị hạ, triệu hồi, bán).</summary>
        public static void Smoke(RectTransform parent, Vector2 pos, Color color, int count = 7)
        {
            if (parent == null) return;
            for (int i = 0; i < count; i++)
            {
                var vel = Random.insideUnitCircle * 140f + Vector2.up * 60f;
                var img = Particle(parent, VfxShape.Smoke, color, pos + Random.insideUnitCircle * 20f, Random.Range(60f, 100f));
                Run(Fly(img, vel, Random.Range(0.5f, 0.8f), -60f, false, Random.Range(-90f, 90f), 0.6f, 1.8f));
            }
        }

        /// <summary>Vòng sóng xung kích lan ra.</summary>
        public static void Shockwave(RectTransform parent, Vector2 pos, Color color, float size = 260f, float duration = 0.35f)
        {
            if (parent == null) return;
            var img = Particle(parent, VfxShape.Ring, color, pos, size);
            Run(Fly(img, Vector2.zero, duration, 0f, false, 0f, 0.2f, 1.3f));
        }

        /// <summary>Mảnh băng (đóng băng shop).</summary>
        public static void IceShards(RectTransform parent, Vector2 pos, int count = 10)
        {
            if (parent == null) return;
            var ice = new Color(0.7f, 0.92f, 1f, 0.95f);
            for (int i = 0; i < count; i++)
            {
                float a = Random.Range(0f, Mathf.PI * 2f);
                var vel = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * Random.Range(180f, 380f);
                var img = Particle(parent, VfxShape.Shard, ice, pos, Random.Range(20f, 36f));
                Run(Fly(img, vel, Random.Range(0.35f, 0.55f), 600f, true, 0f, 1f, 0.5f));
            }
            Shockwave(parent, pos, new Color(0.7f, 0.92f, 1f, 0.8f), 200f, 0.3f);
        }

        /// <summary>Đồng xu bay vòng cung từ from tới to (vd bán quân → ô vàng trên HUD), đã quy đổi về cùng parent.</summary>
        public static void Coins(RectTransform parent, Vector2 from, Vector2 to, int count = 5, System.Action onArrive = null)
        {
            if (parent == null) return;
            for (int i = 0; i < count; i++)
            {
                var img = Particle(parent, VfxShape.Coin, Ui.Gold, from + Random.insideUnitCircle * 24f, 34f);
                Run(Arc(img, to, 0.45f + i * 0.06f, Random.Range(120f, 220f), i == count - 1 ? onArrive : null));
            }
        }

        /// <summary>Chớp toàn màn hình (thắng/thua, đòn mạnh).</summary>
        public static void ScreenFlash(RectTransform canvasRoot, Color color, float duration = 0.25f)
        {
            if (canvasRoot == null) return;
            var img = Ui.Image("ScreenFlash", canvasRoot, color);
            img.raycastTarget = false;
            img.rectTransform.Stretch();
            FullBleed.Apply(img.rectTransform); // cha thường là SafeArea: không có dòng này thì chừa lại dải tai thỏ
            img.transform.SetAsLastSibling();
            Run(FadeOut(img, duration));
        }

        /// <summary>Rung một RectTransform (field trận hoặc root canvas) rồi trả về vị trí cũ.</summary>
        public static void Shake(RectTransform rt, float strength, float duration)
        {
            if (rt == null) return;
            Run(ShakeRoutine(rt, strength, duration));
        }

        /// <summary>Khựng hình ngắn khi đánh mạnh (hit-stop).</summary>
        public static void HitStop(float seconds = 0.06f)
        {
            if (Time.timeScale < 1f) return;
            Run(HitStopRoutine(seconds));
        }

        /// <summary>Đổi toạ độ một RectTransform bất kỳ sang anchoredPosition trong parent.</summary>
        public static Vector2 PosIn(RectTransform parent, RectTransform target)
        {
            if (parent == null || target == null) return Vector2.zero;
            var world = target.TransformPoint(target.rect.center);
            Vector2 local = parent.InverseTransformPoint(world);
            return local - parent.rect.center;
        }

        // ---------- coroutine ----------

        private static IEnumerator Fly(Image img, Vector2 vel, float life, float gravity, bool alignToVelocity,
            float spin, float startScale, float endScale)
        {
            var rt = img.rectTransform;
            var c = img.color;
            float a0 = c.a;
            for (float t = 0; t < life; t += Time.deltaTime)
            {
                if (img == null) yield break;
                vel += Vector2.down * (gravity * Time.deltaTime);
                rt.anchoredPosition += vel * Time.deltaTime;
                float k = t / life;
                rt.localScale = Vector3.one * Mathf.Lerp(startScale, endScale, k);
                if (alignToVelocity && vel.sqrMagnitude > 1f) rt.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(vel.y, vel.x) * Mathf.Rad2Deg);
                else rt.localRotation = Quaternion.Euler(0, 0, spin * t);
                c.a = a0 * (1f - k * k);
                img.color = c;
                yield return null;
            }
            if (img != null) Destroy(img.gameObject);
        }

        private static IEnumerator Arc(Image img, Vector2 to, float duration, float height, System.Action onArrive)
        {
            var rt = img.rectTransform;
            Vector2 from = rt.anchoredPosition;
            for (float t = 0; t < duration; t += Time.deltaTime)
            {
                if (img == null) yield break;
                float k = t / duration;
                float e = k * k * (3f - 2f * k);
                rt.anchoredPosition = Vector2.Lerp(from, to, e) + Vector2.up * (Mathf.Sin(k * Mathf.PI) * height);
                rt.localScale = Vector3.one * (1f - 0.4f * k) * (0.85f + 0.15f * Mathf.Abs(Mathf.Sin(t * 20f)));
                yield return null;
            }
            if (img != null) Destroy(img.gameObject);
            onArrive?.Invoke();
        }

        private static IEnumerator FadeOut(Image img, float duration)
        {
            var c = img.color;
            float a0 = c.a;
            for (float t = 0; t < duration; t += Time.unscaledDeltaTime)
            {
                if (img == null) yield break;
                c.a = a0 * (1f - t / duration);
                img.color = c;
                yield return null;
            }
            if (img != null) Destroy(img.gameObject);
        }

        private static IEnumerator ShakeRoutine(RectTransform rt, float strength, float duration)
        {
            Vector2 home = rt.anchoredPosition;
            for (float t = 0; t < duration; t += Time.unscaledDeltaTime)
            {
                if (rt == null) yield break;
                float k = 1f - t / duration;
                rt.anchoredPosition = home + Random.insideUnitCircle * (strength * k);
                yield return null;
            }
            if (rt != null) rt.anchoredPosition = home;
        }

        private static IEnumerator HitStopRoutine(float seconds)
        {
            Time.timeScale = 0.05f;
            yield return new WaitForSecondsRealtime(seconds);
            Time.timeScale = 1f;
        }
    }
}
