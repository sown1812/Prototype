using System.Collections.Generic;
using System.Linq;
using Game.Logic.Tft;
using NUnit.Framework;

namespace Game.Logic.Tests
{
    public class TftMatchTests
    {
        private static TftMatch BotMatch(int seed) => new TftMatch(new TftMatchSettings { BotCount = 8 }, seed);

        /// <summary>Chạy hết ván; <paramref name="onCombat"/> xem kết quả trước khi áp, <paramref name="onRound"/> sau khi áp.</summary>
        private static void PlayToEnd(TftMatch m, System.Action<TftRoundReport> onCombat = null, System.Action<TftRoundReport> onRound = null)
        {
            while (m.Phase != TftPhase.Ended && m.Round < 80)
            {
                m.EndPrep();
                onCombat?.Invoke(m.LastReport);
                var report = m.FinishRound();
                onRound?.Invoke(report);
            }
        }

        [Test]
        public void BotMatch_Ends_WithUniquePlacements_AndIsDeterministic()
        {
            var m = BotMatch(11);
            PlayToEnd(m, r =>
            {
                foreach (var p in m.Players) Assert.LessOrEqual(p.BoardCount, p.Level);
            });
            Assert.IsNull(m.EndPrep());
            Assert.AreEqual(TftPhase.Ended, m.Phase);
            CollectionAssert.AreEquivalent(Enumerable.Range(1, 8), m.Players.Select(p => p.Placement));
            Assert.LessOrEqual(m.AliveCount, 1);

            var again = BotMatch(11);
            PlayToEnd(again);
            CollectionAssert.AreEqual(m.Players.Select(p => p.Placement), again.Players.Select(p => p.Placement));
            Assert.AreEqual(m.Round, again.Round);
        }

        [Test]
        public void Pvp_EveryoneFightsOnce_NoRematchWithinTwoRounds_GhostWhenOdd()
        {
            var m = BotMatch(5);
            var last = new Dictionary<int, List<int>>();
            PlayToEnd(m, r =>
            {
                if (r.IsPve) return;
                var alive = r.Combats.SelectMany(f => f.IsGhost ? new[] { f.PlayerA } : new[] { f.PlayerA, f.PlayerB }).ToList();
                Assert.AreEqual(alive.Count, alive.Distinct().Count(), "mỗi người đánh đúng một trận");
                Assert.AreEqual(alive.Count % 2 == 1 ? 1 : 0, r.Combats.Count(f => f.IsGhost));
                foreach (var f in r.Combats)
                {
                    if (f.IsGhost) Assert.AreEqual(0, f.DamageToB);
                    // Với ≥ 6 người luôn tránh được đối thủ của 2 vòng PvP gần nhất.
                    if (alive.Count >= 6 && !f.IsGhost && last.TryGetValue(f.PlayerA, out var prev))
                        CollectionAssert.DoesNotContain(prev, f.PlayerB);
                }
                foreach (var f in r.Combats)
                {
                    Push(last, f.PlayerA, f.IsGhost ? f.GhostOf : f.PlayerB);
                    if (!f.IsGhost) Push(last, f.PlayerB, f.PlayerA);
                }
            });
        }

        private static void Push(Dictionary<int, List<int>> d, int id, int opp)
        {
            if (!d.TryGetValue(id, out var l)) d[id] = l = new List<int>();
            l.Add(opp);
            if (l.Count > TftRules.AvoidRecentOpponents) l.RemoveAt(0);
        }

        [Test]
        public void LossDamage_IsStagePlusSurvivorStars_AndEliminationReturnsChampions()
        {
            var m = BotMatch(3);
            var pool = m.Pool;
            var hpBefore = new Dictionary<int, int>();
            PlayToEnd(m, r =>
            {
                foreach (var p in m.Players) hpBefore[p.Id] = p.Hp;
                foreach (var f in r.Combats)
                {
                    int stage = TftRules.StageDamage(r.Round);
                    if (f.Result.Winner == 0) Assert.AreEqual(0, f.DamageToA);
                    else Assert.AreEqual(stage + f.Result.SurvivorStarsB, f.DamageToA);
                    if (!f.IsPve && !f.IsGhost && f.Result.Winner != 1)
                        Assert.AreEqual(stage + f.Result.SurvivorStarsA, f.DamageToB);
                }
            }, r =>
            {
                foreach (var f in r.Combats)
                {
                    Assert.AreEqual(hpBefore[f.PlayerA] - f.DamageToA, m.PlayerById(f.PlayerA).Hp);
                    if (f.PlayerB >= 0) Assert.AreEqual(hpBefore[f.PlayerB] - f.DamageToB, m.PlayerById(f.PlayerB).Hp);
                }
                foreach (int id in r.Eliminated)
                {
                    var p = m.PlayerById(id);
                    Assert.AreEqual(0, p.AllChampions().Count());
                    Assert.IsTrue(p.Shop.All(s => s == null));
                }
            });

            // Hết ván: mọi bản tướng hoặc còn trong kho, hoặc đang ở tay/cửa hàng người thắng.
            var winner = m.Winner;
            foreach (var def in m.Catalog.Champions)
            {
                int held = winner.AllChampions().Where(e => e.Champion.Def == def).Sum(e => ChampionPool.CopiesFor(e.Champion.Star))
                           + winner.Shop.Count(s => s == def);
                Assert.AreEqual(TftRules.PoolSize(def.Cost), pool.Remaining(def.Id) + held, def.Id);
            }
        }

        [Test]
        public void PveRounds_GiveComponents_AndRoundOneStartsAtLevelOne()
        {
            var m = new TftMatch(new TftMatchSettings(), 9);
            Assert.AreEqual(1, m.Players[0].Level);
            Assert.AreEqual(TftRules.BaseIncome, m.Players[0].Gold);
            Assert.IsTrue(m.IsPveRound);
            Assert.AreEqual((1, 1), (m.Stage, m.StageRound));

            var combats = m.EndPrep();
            Assert.AreEqual(TftPhase.Combat, m.Phase);
            Assert.AreEqual(8, combats.Count);
            Assert.IsTrue(combats.All(f => f.IsPve));
            Assert.Greater(m.LastReport.CombatOf(0).Result.Events.Count, 0, "trận của người thật có nhật ký");
            Assert.IsFalse(m.ShopFor(0).Buy(0).Ok);

            var r = m.FinishRound();
            Assert.AreEqual(8, r.Loot.Count(l => l.Item != null && l.Item.IsComponent && l.Stashed));
            Assert.IsNotNull(m.Players[0].ItemBench[0]);
            Assert.AreEqual(TftPhase.Prep, m.Phase);
            Assert.AreEqual(2, m.Round);
            Assert.AreEqual((2, 6), (TftRules.StageOf(9), TftRules.StageRoundOf(9)));
        }
    }
}
