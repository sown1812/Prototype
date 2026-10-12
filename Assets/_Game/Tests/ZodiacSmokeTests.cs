using System.Collections.Generic;
using NUnit.Framework;

namespace Game.Logic.Tests
{
    public class ZodiacSmokeTests
    {
        [Test]
        public void AllAbilities_RandomBattlesAndShop_NoCrash()
        {
            var reg = AbilityRegistry.CreateDefault();
            var defs = new List<UnitDef>();
            int k = 0;
            foreach (var a in reg.All) defs.Add(new UnitDef("u" + k, "u" + k, 1 + k % 5, 2 + k % 6, 1 + k % 6, a.Id, k++ % 2 == 0));

            for (int seed = 1; seed <= 200; seed++)
            {
                var rng = new SeededRandom(seed);
                var loop = new GameLoop(defs, rng, reg);
                loop.StartGame();
                for (int round = 0; round < 12 && loop.Phase == GamePhase.Prep; round++)
                {
                    for (int i = 0; i < GameRules.BoardSize; i++) loop.Shop.Buy(rng.Next(GameRules.ShopSize), i);
                    loop.Shop.Sell(rng.Next(GameRules.BoardSize));
                    var r = loop.EndTurn();
                    Assert.IsNotNull(r);
                    Assert.AreEqual(BattleEventType.BattleEnd, r.Events[r.Events.Count - 1].Type);
                    loop.NextRound();
                }
            }
        }

        [Test]
        public void Bot_BuildsTeam()
        {
            var bot = new BotPlayer(T.Pool(), new SeededRandom(3), AbilityRegistry.CreateDefault());
            bot.StartGame();
            bot.PlayTurn();
            Assert.Greater(bot.State.UnitCount, 0);
            Assert.Less(bot.State.Gold, GameRules.UnitCost, "Bot tiêu gần hết vàng");
            Assert.AreNotSame(bot.State.Board[0], bot.SnapshotBoard()[0]);

        }

        [Test]
        public void Match_FourBots_PlaysToFinish_PoolConserved()
        {
            var defs = T.Pool();
            var match = new Match(defs, new SeededRandom(5), AbilityRegistry.CreateDefault());
            for (int i = 0; i < Match.MaxPlayers; i++) Assert.IsNotNull(match.AddPlayer("p" + i, "Bot " + i, true));
            Assert.IsNull(match.AddPlayer("x", "x", false), "Phòng đầy");
            int total = 0;
            foreach (var d in defs) total += SharedUnitPool.CopiesForTier(d.Tier);

            match.Start();
            int rounds = 0;
            while (match.Phase != MatchPhase.Finished && rounds < 50)
            {
                Assert.AreEqual(total, match.Pool.TotalRemaining + CopiesHeld(match), "Kho + bàn + shop luôn bằng tổng");
                match.ResolveRound();
                Assert.AreEqual(BattleEventType.BattleEnd, match.LastBattles[0].Result.Events[match.LastBattles[0].Result.Events.Count - 1].Type);
                match.NextRound();
                rounds++;
            }
            Assert.AreEqual(MatchPhase.Finished, match.Phase);
            var places = new HashSet<int>();
            foreach (var p in match.Players) places.Add(p.Placement);
            CollectionAssert.AreEquivalent(new[] { 1, 2, 3, 4 }, places);
        }

        private static int CopiesHeld(Match m)
        {
            int n = 0;
            foreach (var p in m.Players)
            {
                foreach (var u in p.State.Board) n += SharedUnitPool.CopiesIn(u);
                foreach (var d in p.State.Shop) if (d != null) n++;
            }
            return n;
        }

        [Test]
        public void FaintSummon_AndHurt_Fire()
        {
            var reg = AbilityRegistry.CreateDefault();
            var toad = new UnitDef("toad", "Cóc", 1, 1, 1, AbilityIds2.FaintSummonToad);
            var cat = new UnitDef("cat", "Mèo", 1, 10, 2, AbilityIds2.HurtAttackSelf, true);
            var r = BattleSimulator.Run(T.Board(new UnitInstance(toad)), T.Board(new UnitInstance(cat)), new SeededRandom(1), reg);
            int summons = 0, buffs = 0;
            foreach (var e in r.Events)
            {
                if (e.Type == BattleEventType.Summon) { summons++; Assert.AreEqual(SummonDefs.ToadBaby, e.Def); Assert.AreEqual(0, e.Index); }
                if (e.Type == BattleEventType.Buff && e.TargetId == BattleSimulator.SideBIdOffset) buffs++;
            }
            Assert.AreEqual(1, summons);
            Assert.GreaterOrEqual(buffs, 2, "Mèo tăng công mỗi lần bị đánh");
        }
    }
}
