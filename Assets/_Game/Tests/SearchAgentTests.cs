using NUnit.Framework;

namespace Game.Logic.Tests
{
    public class SearchAgentTests
    {
        [Test]
        public void GhostPool_SamplesNearestRoundAndSkipsEmptyBoards()
        {
            var pool = new GhostPool();
            pool.Add(3, T.Board());
            pool.Add(3, T.Board(T.Unit(2, 2)));
            Assert.AreEqual(1, pool.Count);
            var sample = pool.Sample(5, 4, new SeededRandom(1));
            Assert.AreEqual(4, sample.Count);
            Assert.AreEqual(2, sample[0][0].Attack);
            Assert.IsEmpty(new GhostPool().Sample(1, 4, new SeededRandom(1)));
        }

        [Test]
        public void SearchAgent_SpendsGoldOnUnits_WithAndWithoutGhosts()
        {
            var ghosts = new GhostPool();
            ghosts.Add(1, T.Board(T.Unit(2, 2), T.Unit(1, 3)));
            foreach (var g in new[] { ghosts, null })
            {
                var p = new PlayerState();
                var shop = new ShopLogic(p, T.Pool(), new SeededRandom(4), AbilityRegistry.CreateDefault());
                shop.StartRound();
                new SearchAgent(g) { Samples = 4 }.Act(shop);
                Assert.GreaterOrEqual(p.UnitCount, 1);
                Assert.Less(p.Gold, GameRules.UnitCost);
            }
        }
    }
}
