using NUnit.Framework;

namespace Game.Logic.Tests
{
    /// <summary>Tham số cân bằng: Ability.Value/Count, Economy, IAgent.</summary>
    public class BalanceParamsTests
    {
        private sealed class CountingAgent : IAgent
        {
            public int Calls;
            public void Act(ShopLogic shop) => Calls++;
        }

        [Test]
        public void AbilityValueAndCount_ChangeEffect()
        {
            var abilities = AbilityRegistry.CreateDefault();
            abilities.Get(AbilityIds.SellGold).Value = 3;
            abilities.Get(AbilityIds.SellHealthTwo).Count = 1;

            var p = new PlayerState { Gold = 0 };
            var shop = new ShopLogic(p, T.Pool(), new SeededRandom(1), abilities);
            p.Board[0] = T.Unit(1, 1, AbilityIds.SellGold);
            shop.Sell(0);
            Assert.AreEqual(GameRules.SellValue + 3, p.Gold);

            var a = T.Unit(1, 1);
            var b = T.Unit(1, 1);
            p.Board[0] = T.Unit(1, 1, AbilityIds.SellHealthTwo);
            p.Board[1] = a;
            p.Board[2] = b;
            shop.Sell(0);
            Assert.AreEqual(2 + 1, a.Health + b.Health);
            StringAssert.Contains("+3", abilities.Get(AbilityIds.SellGold).Description);
        }

        [Test]
        public void Economy_OverridesShopCostsAndLossDamage()
        {
            var eco = new Economy { GoldPerRound = 7, UnitCost = 2, RerollCost = 2, SellValue = 0, LossDamage = new[] { 4 } };
            var p = new PlayerState();
            var shop = new ShopLogic(p, T.Pool(), new SeededRandom(1)) { Economy = eco };
            shop.StartRound();
            Assert.AreEqual(7, p.Gold);
            shop.Buy(0, 0);
            shop.Reroll();
            shop.Sell(0);
            Assert.AreEqual(7 - 2 - 2, p.Gold);
            Assert.AreEqual(4, eco.LossDamageForRound(9));
            Assert.AreEqual(GameRules.LossDamageForRound(3), new Economy().LossDamageForRound(3));
        }

        [Test]
        public void Match_UsesAgentAndEconomy()
        {
            var match = new Match(T.Pool(), new SeededRandom(5), null) { Economy = new Economy { GoldPerRound = 4 } };
            var a = match.AddPlayer("a", "A", true);
            var b = match.AddPlayer("b", "B", true);
            var agent = new CountingAgent();
            a.Agent = agent;
            b.Agent = agent;
            match.Start();
            Assert.AreEqual(4, a.State.Gold);
            match.ResolveRound();
            Assert.AreEqual(2, agent.Calls);
        }
    }
}
