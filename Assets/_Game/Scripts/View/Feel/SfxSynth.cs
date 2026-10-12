using System;
using System.Collections.Generic;
using UnityEngine;

namespace Game.View
{
    public enum SfxId
    {
        Click, Buy, Coin, Reroll, Freeze, Merge, LevelUp, Food, Error, Ready, Tick,
        Attack, Hit, HitHeavy, Faint, Buff, Ability, Projectile, Summon,
        Win, Lose, Draw, MatchFound, Victory, Defeat,
    }

    /// <summary>
    /// Tổng hợp hiệu ứng âm thanh bằng code (không cần file). Có thể thay bằng AudioClip thật qua AudioService.Override.
    /// </summary>
    public static class SfxSynth
    {
        public const int Rate = 44100;
        private static readonly Dictionary<SfxId, AudioClip> Cache = new Dictionary<SfxId, AudioClip>();

        // Ngũ cung (Cung–Thương–Giốc–Chủy–Vũ ≈ C D F G A).
        public const float C4 = 261.63f, D4 = 293.66f, F4 = 349.23f, G4 = 392.00f, A4 = 440.00f;
        public static float Oct(float f, int octaves) => f * Mathf.Pow(2f, octaves);

        public static AudioClip Get(SfxId id)
        {
            if (!Cache.TryGetValue(id, out var clip) || clip == null)
            {
                clip = Build(id);
                Cache[id] = clip;
            }
            return clip;
        }

        private static AudioClip Build(SfxId id)
        {
            switch (id)
            {
                case SfxId.Click:
                    return Make("sfx_click", 0.05f, (t, n) => Sine(t, 1100f) * Env(t, 0.002f, 0.02f) * 0.5f + n * Env(t, 0.001f, 0.006f) * 0.2f);
                case SfxId.Buy:
                    return Make("sfx_buy", 0.22f, (t, n) => Notes(t, new[] { Oct(C4, 1), Oct(G4, 1) }, 0.08f, Tri) * 0.55f);
                case SfxId.Coin:
                    return Make("sfx_coin", 0.32f, (t, n) => (t < 0.07f ? Square(t, 1318f) : Square(t, 1760f)) * Env(t, 0.002f, 0.12f) * 0.28f);
                case SfxId.Reroll:
                    return Make("sfx_reroll", 0.32f, Whoosh(0.32f, 600f, 3200f, 0.5f));
                case SfxId.Freeze:
                    return Make("sfx_freeze", 0.6f, (t, n) =>
                        (Sine(t, 2093f) * Env(t, 0.001f, 0.25f) + Sine(t - 0.05f, 2637f) * Env(t - 0.05f, 0.001f, 0.25f)
                         + Sine(t - 0.1f, 3136f) * Env(t - 0.1f, 0.001f, 0.3f)) * 0.22f + n * Env(t, 0.001f, 0.05f) * 0.1f);
                case SfxId.Merge:
                    return Make("sfx_merge", 0.28f, (t, n) => Tri(Phase(t, 300f, 900f, 0.25f)) * Env(t, 0.005f, 0.22f) * 0.5f);
                case SfxId.LevelUp:
                    return Make("sfx_levelup", 0.75f, (t, n) =>
                        Notes(t, new[] { Oct(C4, 1), Oct(D4, 1), Oct(F4, 1), Oct(G4, 1), Oct(A4, 1), Oct(C4, 2) }, 0.07f, Tri) * 0.45f
                        + Sine(t, Oct(C4, 3)) * Env(t - 0.42f, 0.001f, 0.25f) * 0.15f);
                case SfxId.Food:
                    return Make("sfx_food", 0.26f, (t, n) =>
                        LowNoise(n) * (Env(t, 0.002f, 0.04f) + Env(t - 0.12f, 0.002f, 0.04f)) * 0.5f);
                case SfxId.Error:
                    return Make("sfx_error", 0.26f, (t, n) => Square(t, 170f) * (t < 0.1f || (t > 0.13f && t < 0.23f) ? 1f : 0f) * 0.18f);
                case SfxId.Ready:
                    return Make("sfx_ready", 0.3f, (t, n) => Notes(t, new[] { Oct(G4, 1), Oct(C4, 2) }, 0.1f, Sine) * 0.5f);
                case SfxId.Tick:
                    return Make("sfx_tick", 0.04f, (t, n) => (Sine(t, 1000f) * 0.5f + n * 0.3f) * Env(t, 0.001f, 0.012f));
                case SfxId.Attack:
                    return Make("sfx_attack", 0.18f, Whoosh(0.18f, 2500f, 500f, 0.45f));
                case SfxId.Hit:
                    return Make("sfx_hit", 0.16f, (t, n) => Sine(Phase(t, 160f, 55f, 0.12f)) * Env(t, 0.001f, 0.08f) * 0.8f + n * Env(t, 0.001f, 0.02f) * 0.35f);
                case SfxId.HitHeavy:
                    return Make("sfx_hit_heavy", 0.34f, (t, n) =>
                        Mathf.Clamp(Sine(Phase(t, 120f, 38f, 0.3f)) * 1.6f, -1f, 1f) * Env(t, 0.001f, 0.18f) * 0.8f + LowNoise(n) * Env(t, 0.001f, 0.08f) * 0.5f);
                case SfxId.Faint:
                    return Make("sfx_faint", 0.4f, (t, n) => Sine(Phase(t, 420f, 90f, 0.35f)) * Env(t, 0.005f, 0.2f) * 0.4f + LowNoise(n) * Env(t, 0.01f, 0.15f) * 0.35f);
                case SfxId.Buff:
                    return Make("sfx_buff", 0.35f, (t, n) =>
                        (Sine(t, 1568f) * Env(t, 0.001f, 0.08f) + Sine(t - 0.07f, 2093f) * Env(t - 0.07f, 0.001f, 0.08f)
                         + Sine(t - 0.14f, 2637f) * Env(t - 0.14f, 0.001f, 0.12f)) * 0.25f);
                case SfxId.Ability:
                    return Make("sfx_ability", 0.6f, (t, n) => (Sine(t, 880f) + Sine(t, 1760f) * 0.5f + Sine(t, 2640f) * 0.25f) * Env(t, 0.002f, 0.28f) * 0.25f);
                case SfxId.Projectile:
                    return Make("sfx_projectile", 0.16f, (t, n) => Sine(Phase(t, 1400f, 500f, 0.15f)) * Env(t, 0.002f, 0.08f) * 0.35f);
                case SfxId.Summon:
                    return Make("sfx_summon", 0.3f, (t, n) => Sine(Phase(t, 220f, 760f, 0.1f)) * Env(t, 0.002f, 0.08f) * 0.5f
                                                             + Sine(t, 2349f) * Env(t - 0.1f, 0.001f, 0.1f) * 0.15f);
                case SfxId.Win:
                    return Make("sfx_win", 0.9f, (t, n) => Notes(t, new[] { G4, Oct(C4, 1), Oct(D4, 1), Oct(G4, 1) }, 0.12f, Tri, 0.45f) * 0.45f);
                case SfxId.Lose:
                    return Make("sfx_lose", 1.0f, (t, n) => Notes(t, new[] { A4, F4, D4, C4 }, 0.2f, Sine, 0.5f) * 0.45f);
                case SfxId.Draw:
                    return Make("sfx_draw", 0.5f, (t, n) => Notes(t, new[] { G4, G4 }, 0.18f, Tri) * 0.35f);
                case SfxId.MatchFound:
                    return Make("sfx_gong", 1.6f, (t, n) => (Sine(t, 110f) + Sine(t, 163f) * 0.6f + Sine(t, 247f) * 0.4f + Sine(t, 331f) * 0.2f)
                                                          * Env(t, 0.004f, 0.7f) * 0.3f);
                case SfxId.Victory:
                    return Make("sfx_victory", 1.6f, (t, n) =>
                        Notes(t, new[] { Oct(C4, 1), Oct(D4, 1), Oct(F4, 1), Oct(G4, 1), Oct(A4, 1), Oct(C4, 2), Oct(C4, 2) }, 0.11f, Tri, 0.8f) * 0.4f
                        + Sine(t, 110f) * Env(t, 0.004f, 0.8f) * 0.2f);
                default: // Defeat
                    return Make("sfx_defeat", 1.6f, (t, n) => Notes(t, new[] { A4, G4, F4, D4, C4 }, 0.24f, Sine, 0.6f) * 0.4f);
            }
        }

        // ---------- công cụ ----------

        private delegate float SampleFn(float t, float noise);

        private static AudioClip Make(string name, float seconds, SampleFn fn)
        {
            int count = Mathf.CeilToInt(seconds * Rate);
            var data = new float[count];
            var rng = new System.Random(name.GetHashCode());
            for (int i = 0; i < count; i++)
            {
                float t = i / (float)Rate;
                float n = (float)(rng.NextDouble() * 2.0 - 1.0);
                data[i] = Mathf.Clamp(fn(t, n), -1f, 1f);
            }
            // Fade 3ms cuối tránh tiếng tách.
            int fade = Mathf.Min(count, Rate * 3 / 1000);
            for (int i = 0; i < fade; i++) data[count - 1 - i] *= i / (float)fade;
            var clip = AudioClip.Create(name, count, 1, Rate, false);
            clip.SetData(data, 0);
            return clip;
        }

        /// <summary>Đường bao: tăng tuyến tính trong a giây rồi tắt dần theo hàm mũ với hằng số decay.</summary>
        public static float Env(float t, float attack, float decay)
        {
            if (t < 0f) return 0f;
            if (t < attack) return t / attack;
            return Mathf.Exp(-(t - attack) / decay);
        }

        public static float Sine(float t, float f) => Mathf.Sin(2f * Mathf.PI * f * t);
        public static float Sine(float phase) => Mathf.Sin(2f * Mathf.PI * phase);
        public static float Tri(float t, float f) => Tri(f * t);
        public static float Tri(float phase) { float p = phase - Mathf.Floor(phase); return 4f * Mathf.Abs(p - 0.5f) - 1f; }
        public static float Square(float t, float f) => Mathf.Sin(2f * Mathf.PI * f * t) >= 0f ? 1f : -1f;

        /// <summary>Pha của sóng quét tần số từ f0 tới f1 trong dur giây (tích phân để không bị méo).</summary>
        public static float Phase(float t, float f0, float f1, float dur)
        {
            float k = Mathf.Min(t, dur);
            float phase = f0 * k + (f1 - f0) * k * k / (2f * dur);
            if (t > dur) phase += f1 * (t - dur);
            return phase;
        }

        private static float _lp;
        private static float LowNoise(float n)
        {
            _lp += (n - _lp) * 0.25f;
            return _lp * 2f;
        }

        private static float Notes(float t, float[] freqs, float step, Func<float, float, float> wave, float lastDecay = 0.12f)
        {
            float sum = 0f;
            for (int i = 0; i < freqs.Length; i++)
            {
                float lt = t - i * step;
                if (lt < 0f) break;
                float decay = i == freqs.Length - 1 ? lastDecay : 0.09f;
                sum += wave(lt, freqs[i]) * Env(lt, 0.004f, decay);
            }
            return sum;
        }

        private static SampleFn Whoosh(float dur, float fStart, float fEnd, float gain)
        {
            float bp = 0f, low = 0f;
            return (t, n) =>
            {
                float k = Mathf.Clamp01(t / dur);
                float f = Mathf.Lerp(fStart, fEnd, k);
                float a = Mathf.Clamp01(2f * Mathf.PI * f / Rate);
                low += (n - low) * a;
                bp += ((n - low) - bp) * a;
                return bp * Mathf.Sin(k * Mathf.PI) * gain * 2.2f;
            };
        }
    }
}
