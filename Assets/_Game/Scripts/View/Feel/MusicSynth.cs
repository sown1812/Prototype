using System;
using UnityEngine;

namespace Game.View
{
    public enum MusicId
    {
        None,
        Prep,
        Battle,
    }

    /// <summary>
    /// Nhạc nền sinh bằng code: dây gảy Karplus–Strong (gần tiếng đàn tranh) trên thang ngũ cung,
    /// giai điệu tất định theo seed để vòng lặp luôn giống nhau. Battle thêm trống.
    /// </summary>
    public static class MusicSynth
    {
        private const int Rate = SfxSynth.Rate;
        // Ngũ cung trải 2 quãng tám: C D F G A.
        private static readonly float[] Scale = { 261.63f, 293.66f, 349.23f, 392.00f, 440.00f, 523.25f, 587.33f, 698.46f, 783.99f, 880.00f };

        public static AudioClip Build(MusicId id)
        {
            bool battle = id == MusicId.Battle;
            float bpm = battle ? 116f : 80f;
            int bars = 8;
            float beat = 60f / bpm;
            int steps = bars * 8;               // nốt móc đơn
            float step = beat / 2f;
            int length = Mathf.CeilToInt(steps * step * Rate);
            var mix = new float[length];
            var rng = new System.Random(battle ? 7 : 3);

            // Giai điệu: đi bậc trên thang, thỉnh thoảng nghỉ; mỗi 2 ô nhịp lặp lại motif có biến tấu.
            int degree = 4;
            var motif = new int[16];
            for (int i = 0; i < motif.Length; i++)
            {
                degree = Mathf.Clamp(degree + rng.Next(-2, 3), 0, Scale.Length - 1);
                motif[i] = rng.NextDouble() < (battle ? 0.15 : 0.3) ? -1 : degree;
            }
            for (int s = 0; s < steps; s++)
            {
                int note = motif[s % motif.Length];
                if (s >= 32 && note >= 0 && s % 4 == 3) note = Mathf.Clamp(note + (rng.Next(2) == 0 ? 1 : -1), 0, Scale.Length - 1);
                if (note < 0) continue;
                float dur = (s % 4 == 0 ? 2.5f : 1.5f) * step;
                Pluck(mix, (int)(s * step * Rate), Scale[note], dur + 0.6f, battle ? 0.32f : 0.28f, rng);
            }

            // Bè trầm: chủ âm mỗi ô nhịp (C hoặc G).
            for (int bar = 0; bar < bars; bar++)
            {
                float root = bar % 4 == 2 ? 98.00f : 130.81f;
                Pluck(mix, (int)(bar * 8 * step * Rate), root, 8 * step, 0.35f, rng, 0.996f);
                if (battle) Pluck(mix, (int)((bar * 8 + 4) * step * Rate), root, 4 * step, 0.25f, rng, 0.994f);
            }

            if (battle)
            {
                for (int s = 0; s < steps; s++)
                {
                    int at = (int)(s * step * Rate);
                    if (s % 4 == 0) Drum(mix, at, 0.55f);
                    else if (s % 2 == 0) Hat(mix, at, 0.12f, rng);
                    if (s % 8 == 6) Drum(mix, at, 0.3f);
                }
            }

            // Chuẩn hoá + chống tách ở điểm lặp.
            float peak = 0.0001f;
            foreach (var v in mix) peak = Mathf.Max(peak, Mathf.Abs(v));
            float gain = 0.8f / peak;
            for (int i = 0; i < length; i++) mix[i] *= gain;
            int fade = Rate / 50;
            for (int i = 0; i < fade; i++)
            {
                mix[i] *= i / (float)fade;
                mix[length - 1 - i] *= i / (float)fade;
            }

            var clip = AudioClip.Create("music_" + id, length, 1, Rate, false);
            clip.SetData(mix, 0);
            return clip;
        }

        /// <summary>Karplus–Strong: bộ đệm nhiễu lặp qua bộ lọc trung bình → tiếng dây gảy.</summary>
        private static void Pluck(float[] mix, int start, float freq, float seconds, float gain, System.Random rng, float damping = 0.993f)
        {
            int period = Mathf.Max(2, Mathf.RoundToInt(Rate / freq));
            var buf = new float[period];
            for (int i = 0; i < period; i++) buf[i] = (float)(rng.NextDouble() * 2.0 - 1.0);
            int count = Mathf.Min((int)(seconds * Rate), mix.Length - start);
            int idx = 0;
            for (int i = 0; i < count; i++)
            {
                int next = (idx + 1) % period;
                float v = buf[idx];
                buf[idx] = (v + buf[next]) * 0.5f * damping;
                idx = next;
                float release = i > count - 400 ? (count - i) / 400f : 1f;
                mix[start + i] += v * gain * release;
            }
        }

        private static void Drum(float[] mix, int start, float gain)
        {
            int count = Mathf.Min(Rate / 4, mix.Length - start);
            for (int i = 0; i < count; i++)
            {
                float t = i / (float)Rate;
                mix[start + i] += SfxSynth.Sine(SfxSynth.Phase(t, 120f, 45f, 0.2f)) * SfxSynth.Env(t, 0.002f, 0.09f) * gain;
            }
        }

        private static void Hat(float[] mix, int start, float gain, System.Random rng)
        {
            int count = Mathf.Min(Rate / 20, mix.Length - start);
            float prev = 0f;
            for (int i = 0; i < count; i++)
            {
                float n = (float)(rng.NextDouble() * 2.0 - 1.0);
                float hp = n - prev;
                prev = n;
                mix[start + i] += hp * SfxSynth.Env(i / (float)Rate, 0.001f, 0.012f) * gain;
            }
        }
    }
}
