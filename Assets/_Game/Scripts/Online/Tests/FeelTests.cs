using System;
using System.Diagnostics;
using Game.View;
using NUnit.Framework;

namespace Game.Online.Tests
{
    /// <summary>Âm thanh/hiệu ứng tổng hợp bằng code: không câm, không vỡ tiếng, sinh đủ nhanh.</summary>
    public class FeelTests
    {
        [Test]
        public void AllSfx_AreAudibleAndNotClipping()
        {
            foreach (SfxId id in Enum.GetValues(typeof(SfxId)))
            {
                var clip = SfxSynth.Get(id);
                Assert.IsNotNull(clip, id.ToString());
                Assert.Greater(clip.length, 0.02f, id.ToString());
                var data = new float[clip.samples];
                clip.GetData(data, 0);
                float peak = 0f;
                foreach (var v in data) peak = Math.Max(peak, Math.Abs(v));
                Assert.Greater(peak, 0.05f, id + " quá nhỏ");
                Assert.LessOrEqual(peak, 1f, id + " vỡ tiếng");
            }
        }

        [Test]
        public void Music_BuildsLoopsQuickly()
        {
            foreach (var id in new[] { MusicId.Prep, MusicId.Battle })
            {
                var sw = Stopwatch.StartNew();
                var clip = MusicSynth.Build(id);
                sw.Stop();
                Assert.That(clip.length, Is.InRange(8f, 60f), id.ToString());
                Assert.Less(sw.ElapsedMilliseconds, 3000, id + " sinh quá chậm");
            }
        }

        [Test]
        public void VfxTextures_AllShapesBuild()
        {
            foreach (VfxShape s in Enum.GetValues(typeof(VfxShape)))
                Assert.IsNotNull(VfxTextures.Get(s), s.ToString());
        }
    }
}
