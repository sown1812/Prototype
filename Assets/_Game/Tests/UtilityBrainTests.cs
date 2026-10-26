using System.Collections.Generic;
using System.Linq;
using Game.Logic.Tft;
using NUnit.Framework;

namespace Game.Logic.Tests
{
    public class UtilityBrainTests
    {
        private readonly TftCatalog _cat = TftCatalog.Default;
        private readonly UidSource _uids = new UidSource();

        /// <summary>Đội ngẫu nhiên 8 tướng khác nhau, xếp theo vai trò như bot.</summary>
        private CombatSetup RandomTeam(IRandom rng, int star)
        {
            var pool = _cat.Champions.ToList();
            var team = new List<ChampionInstance>();
            for (int k = 0; k < 8; k++)
            {
                int i = rng.Next(pool.Count);
                team.Add(new ChampionInstance(_uids.Next(), pool[i], star));
                pool.RemoveAt(i);
            }
            team = team.OrderBy(c => c.Def.Role == Role.Tank ? 0 : c.Def.Role == Role.Assassin ? 1 : 2).ToList();
            var cells = TftBot.Layout(team);
            var s = new CombatSetup();
            for (int k = 0; k < team.Count; k++) s.Add(team[k], cells[k]);
            return s;
        }

        [Test]
        public void UtilityBrain_IsDeterministic_AndNeverStacksUnits()
        {
            var rng = new SeededRandom(5);
            for (int game = 0; game < 10; game++)
            {
                var a = RandomTeam(rng, 2);
                var b = RandomTeam(rng, 2);
                var r1 = CombatSimulator.Run(a, b, new UtilityBrain(), new RuleBrain(), new SeededRandom(game));
                var r2 = CombatSimulator.Run(a, b, new UtilityBrain(), new RuleBrain(), new SeededRandom(game));
                CollectionAssert.AreEqual(r1.Events.Select(e => e.ToString()), r2.Events.Select(e => e.ToString()));
                // Chỉ phe dùng UtilityBrain (phe A) có sự kiện Decision.
                Assert.IsTrue(r1.Events.Any(e => e.Type == CombatEventType.Decision));
                Assert.IsTrue(r1.Events.Where(e => e.Type == CombatEventType.Decision).All(e => r1.Events.Any(s =>
                    s.Type == CombatEventType.Spawn && s.Source == e.Source && a.Entries.Any(x => x.Uid == s.Source))));

                var pos = new Dictionary<int, Cell>();
                foreach (var e in r1.Events)
                {
                    if (e.Type == CombatEventType.Spawn || e.Type == CombatEventType.Move)
                    {
                        pos[e.Source] = e.To;
                        Assert.AreEqual(1, pos.Values.Count(c => c == e.To), $"chồng ô tại {e.To} lúc {e.TimeMs}");
                    }
                    if (e.Type == CombatEventType.Death) pos.Remove(e.Target);
                }
            }
        }

        /// <summary>40 cặp đội × 4 trận đối xứng (đổi đội, đổi phe): L1 phải thắng L0 rõ ràng (đo đầy đủ ~58%).</summary>
        [Test]
        public void UtilityBrain_BeatsRuleBrain_OnSymmetricSet()
        {
            var rng = new SeededRandom(2026);
            double score = 0;
            int games = 0;
            for (int p = 0; p < 40; p++)
            {
                var x = RandomTeam(rng, 2);
                var y = RandomTeam(rng, 2);
                foreach (var (mine, theirs) in new[] { (x, y), (y, x) })
                {
                    var asA = CombatSimulator.Run(mine, theirs, new UtilityBrain(), new RuleBrain(), new SeededRandom(p * 4 + games % 4), false);
                    score += asA.Winner == 0 ? 1 : asA.Winner < 0 ? 0.5 : 0;
                    var asB = CombatSimulator.Run(theirs, mine, new RuleBrain(), new UtilityBrain(), new SeededRandom(p * 4 + games % 4 + 1), false);
                    score += asB.Winner == 1 ? 1 : asB.Winner < 0 ? 0.5 : 0;
                    games += 2;
                }
            }
            Assert.Greater(score / games, 0.52, $"UtilityBrain {score}/{games}");
        }
    }
}
