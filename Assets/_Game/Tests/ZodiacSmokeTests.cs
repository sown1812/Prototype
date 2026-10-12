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
        public void Bot_BuildsTeam_Settings_AndDailySeed()
        {
            var bot = new BotPlayer(T.Pool(), new SeededRandom(3), AbilityRegistry.CreateDefault());
            bot.StartGame();
            bot.PlayTurn();
            Assert.Greater(bot.State.UnitCount, 0);
            Assert.Less(bot.State.Gold, GameRules.UnitCost, "Bot tiêu gần hết vàng");
            Assert.AreNotSame(bot.State.Board[0], bot.SnapshotBoard()[0]);

            var blitz = new GameLoop(T.Pool(), new SeededRandom(1), null, GameSettings.Blitz());
            blitz.StartGame();
            Assert.AreEqual(5, blitz.Player.Hp);
            Assert.AreEqual(GameSettings.DailySeed(2026, 10, 12), GameSettings.DailySeed(2026, 10, 12));
            Assert.AreNotEqual(GameSettings.DailySeed(2026, 10, 12), GameSettings.DailySeed(2026, 10, 13));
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
