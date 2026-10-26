using System.Globalization;
using System.Linq;
using System.Text;
using Game.Logic.Tft;
using NUnit.Framework;

namespace Game.Logic.Tests
{
    public class RlBrainTests
    {
        /// <summary>JSON chính sách 2 lớp (tanh rồi tuyến tính) với trọng số giả ngẫu nhiên từ seed.</summary>
        private static string RandomPolicyJson(int hidden, int seed, out float[][] w1, out float[] b1, out float[][] w2, out float[] b2)
        {
            var rng = new SeededRandom(seed);
            float R() => (rng.Next(2001) - 1000) / 4000f;
            int n = CombatObs.ObsDim, m = CombatObs.ActionCount;
            w1 = Enumerable.Range(0, hidden).Select(_ => Enumerable.Range(0, n).Select(__ => R()).ToArray()).ToArray();
            b1 = Enumerable.Range(0, hidden).Select(_ => R()).ToArray();
            w2 = Enumerable.Range(0, m).Select(_ => Enumerable.Range(0, hidden).Select(__ => R()).ToArray()).ToArray();
            b2 = Enumerable.Range(0, m).Select(_ => R()).ToArray();
            string Arr(float[] a) => "[" + string.Join(",", a.Select(v => v.ToString("R", CultureInfo.InvariantCulture))) + "]";
            var sb = new StringBuilder();
            sb.Append($"{{\"obsDim\": {n}, \"actionCount\": {m}, \"layers\": [");
            sb.Append($"{{\"in\": {n}, \"out\": {hidden}, \"act\": \"tanh\", \"w\": {Arr(w1.SelectMany(r => r).ToArray())}, \"b\": {Arr(b1)}}},");
            sb.Append($"{{\"in\": {hidden}, \"out\": {m}, \"act\": \"none\", \"w\": {Arr(w2.SelectMany(r => r).ToArray())}, \"b\": {Arr(b2)}}}");
            sb.Append("]}");
            return sb.ToString();
        }

        [Test]
        public void Policy_ParsesJson_AndForwardMatchesReference()
        {
            var policy = RlPolicy.FromJson(RandomPolicyJson(16, 3, out var w1, out var b1, out var w2, out var b2));
            var obs = Enumerable.Range(0, CombatObs.ObsDim).Select(i => (i % 7 - 3) / 3f).ToArray();
            var logits = new float[CombatObs.ActionCount];
            policy.Forward(obs, logits, new float[policy.MaxWidth], new float[policy.MaxWidth]);

            var h = w1.Select((row, o) => (float)System.Math.Tanh(row.Select((w, i) => w * obs[i]).Sum() + b1[o])).ToArray();
            for (int a = 0; a < logits.Length; a++)
                Assert.AreEqual(w2[a].Select((w, i) => w * h[i]).Sum() + b2[a], logits[a], 1e-4);

            Assert.Throws<System.FormatException>(() => RlPolicy.FromJson("{\"obsDim\": 3, \"actionCount\": 2, \"layers\": []}"));
        }

        [Test]
        public void RlBrain_WithRandomWeights_FinishesBattles_AndActs()
        {
            var policy = RlPolicy.FromJson(RandomPolicyJson(32, 9, out _, out _, out _, out _));
            var cat = TftCatalog.Default;
            var uids = new UidSource();
            CombatSetup Team(params string[] ids)
            {
                var s = new CombatSetup();
                for (int i = 0; i < ids.Length; i++) s.Add(new ChampionInstance(uids.Next(), cat.FindChampion(ids[i]), 2), new Cell(i % 7, 3 - i / 7));
                return s;
            }
            string[] ids = { "shield_knight", "werewolf", "panther", "royal_archer", "court_mage", "sprite", "night_blade", "gunner" };
            for (int seed = 1; seed <= 5; seed++)
            {
                var a = Team(ids);
                var r = CombatSimulator.Run(a, Team(ids.Reverse().ToArray()), new RlBrain(policy), new RuleBrain(), new SeededRandom(seed));
                Assert.AreEqual(CombatEventType.End, r.Events.Last().Type);
                Assert.LessOrEqual(r.DurationMs, CombatSimulator.TimeLimitMs);
                // Phe A (RL) có ra đòn hoặc di chuyển – không đứng im cả trận.
                var sideA = a.Entries.Select(e => e.Uid).ToHashSet();
                Assert.IsTrue(r.Events.Any(e => (e.Type == CombatEventType.Attack || e.Type == CombatEventType.Move) && sideA.Contains(e.Source)));
            }
            Assert.Throws<System.ArgumentException>(() => new RlBrain(RlPolicy.FromJson(
                "{\"obsDim\": 2, \"actionCount\": 1, \"layers\": [{\"in\": 2, \"out\": 1, \"act\": \"none\", \"w\": [1, 2], \"b\": [0]}]}")));
        }
    }
}
