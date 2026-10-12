using System;
using System.Collections.Generic;
using UnityEngine;

namespace Game.View
{
    public enum VfxShape
    {
        Dot,
        Star,
        Ring,
        Spark,
        Smoke,
        Coin,
        Shard,
    }

    /// <summary>Sprite hạt hiệu ứng vẽ bằng code (trắng, tô màu bằng Image.color).</summary>
    public static class VfxTextures
    {
        private const int Size = 64;
        private static readonly Dictionary<VfxShape, Sprite> Cache = new Dictionary<VfxShape, Sprite>();

        public static Sprite Get(VfxShape shape)
        {
            if (Cache.TryGetValue(shape, out var s) && s != null) return s;
            s = Build(shape);
            Cache[shape] = s;
            return s;
        }

        private static Sprite Build(VfxShape shape)
        {
            switch (shape)
            {
                case VfxShape.Star: return Draw("vfx_star", (x, y) => StarAlpha(x, y));
                case VfxShape.Ring: return Draw("vfx_ring", (x, y) => Smooth(1f - Mathf.Abs(R(x, y) - 0.82f) / 0.1f));
                case VfxShape.Spark: return Draw("vfx_spark", (x, y) => Smooth(1f - Mathf.Abs(y) / 0.18f) * Smooth(1f - Mathf.Abs(x)));
                case VfxShape.Smoke:
                    var rng = new System.Random(5);
                    var bumps = new Vector3[7];
                    for (int i = 0; i < bumps.Length; i++)
                        bumps[i] = new Vector3((float)rng.NextDouble() - 0.5f, (float)rng.NextDouble() - 0.5f, 0.35f + (float)rng.NextDouble() * 0.25f);
                    return Draw("vfx_smoke", (x, y) =>
                    {
                        float a = 0f;
                        foreach (var b in bumps)
                        {
                            float d = Mathf.Sqrt((x - b.x) * (x - b.x) + (y - b.y) * (y - b.y)) / b.z;
                            a = Mathf.Max(a, 1f - d);
                        }
                        return Smooth(a) * 0.9f;
                    });
                case VfxShape.Coin: return Draw("vfx_coin", (x, y) => Smooth((1f - R(x, y)) * 6f) * (R(x, y) > 0.7f && R(x, y) < 0.78f ? 0.6f : 1f));
                case VfxShape.Shard: return Draw("vfx_shard", (x, y) => Smooth(1f - (Mathf.Abs(x) * 2.2f + Mathf.Abs(y)) ) * 1.2f);
                default: return Draw("vfx_dot", (x, y) => Smooth(1f - R(x, y)));
            }
        }

        private static float R(float x, float y) => Mathf.Sqrt(x * x + y * y);
        private static float Smooth(float v) { v = Mathf.Clamp01(v); return v * v * (3f - 2f * v); }

        private static float StarAlpha(float x, float y)
        {
            float angle = Mathf.Atan2(y, x);
            float r = R(x, y);
            float spikes = 0.45f + 0.5f * Mathf.Pow(Mathf.Abs(Mathf.Cos(angle * 2.5f)), 3f);
            return Smooth((spikes - r) * 8f);
        }

        private static Sprite Draw(string name, Func<float, float, float> alpha)
        {
            var tex = new Texture2D(Size, Size, TextureFormat.RGBA32, false) { name = name, wrapMode = TextureWrapMode.Clamp };
            var px = new Color[Size * Size];
            for (int j = 0; j < Size; j++)
                for (int i = 0; i < Size; i++)
                {
                    float x = (i + 0.5f) / Size * 2f - 1f;
                    float y = (j + 0.5f) / Size * 2f - 1f;
                    px[j * Size + i] = new Color(1f, 1f, 1f, Mathf.Clamp01(alpha(x, y)));
                }
            tex.SetPixels(px);
            tex.Apply(false, true);
            return Sprite.Create(tex, new Rect(0, 0, Size, Size), new Vector2(0.5f, 0.5f), 100f);
        }
    }
}
