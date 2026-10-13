using NUnit.Framework;

namespace Game.Logic.Tests
{
    public class SeededRandomTests
    {
        [Test]
        public void SameSeed_SameSequence_InRange()
        {
            var a = new SeededRandom(7);
            var b = new SeededRandom(7);
            for (int i = 0; i < 1000; i++)
            {
                int x = a.Next(10);
                Assert.AreEqual(x, b.Next(10));
                Assert.That(x, Is.InRange(0, 9));
                Assert.That(a.Range(3, 6), Is.EqualTo(b.Range(3, 6)).And.InRange(3, 5));
            }
            Assert.AreEqual(0, a.Next(0));
        }

        [Test]
        public void ConsecutiveSeeds_AreNotCorrelated()
        {
            // System.Random(seed) cho Next(10) thứ hai của seed liên tiếp là cấp số cộng – RNG mới không được như vậy.
            int[] counts = new int[10];
            int sameAsPrevPlus3 = 0, prev = -1;
            for (int s = 0; s < 10000; s++)
            {
                var r = new SeededRandom(1000 + s);
                r.Next(int.MaxValue);
                int v = r.Next(10);
                counts[v]++;
                if (prev >= 0 && v == (prev + 3) % 10) sameAsPrevPlus3++;
                prev = v;
            }
            foreach (int c in counts) Assert.That(c, Is.InRange(850, 1150));
            Assert.That(sameAsPrevPlus3, Is.InRange(850, 1150));
        }
    }
}
