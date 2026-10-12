using NUnit.Framework;

namespace Game.Logic.Tests
{
    public class ModelTests
    {
        [Test]
        public void Sample_TestRunnerWorks()
        {
            Assert.Pass();
        }

        [Test]
        public void UnitDef_StoresValues_AndNullAbilityBecomesEmpty()
        {
            var d = new UnitDef("ant", "Kiến", 2, 1, 1, null);
            Assert.AreEqual("ant", d.Id);
            Assert.AreEqual("Kiến", d.Name);
            Assert.AreEqual(2, d.Attack);
            Assert.AreEqual(1, d.Health);
            Assert.AreEqual(1, d.Tier);
            Assert.AreEqual("", d.AbilityId);
            StringAssert.Contains("Kiến", d.ToString());
        }

        [Test]
        public void UnitInstance_StartsWithDefStats_AndTracksBuff()
        {
            var u = new UnitInstance(T.Def("x", 2, 3));
            Assert.AreEqual(2, u.Attack);
            Assert.AreEqual(3, u.Health);
            u.AddBuff(1, 2);
            Assert.AreEqual(3, u.Attack);
            Assert.AreEqual(5, u.Health);
            Assert.AreEqual(1, u.BuffAttack);
            Assert.AreEqual(2, u.BuffHealth);
            StringAssert.Contains("3/5", u.ToString());
        }

        [Test]
        public void UnitInstance_Clone_IsIndependent()
        {
            var u = new UnitInstance(T.Def("x", 2, 3), 4, 6);
            var c = u.Clone();
            c.AddBuff(1, 1);
            Assert.AreEqual(4, u.Attack);
            Assert.AreEqual(6, u.Health);
            Assert.AreSame(u.Def, c.Def);
        }

        [Test]
        public void PlayerState_New_IsEmpty()
        {
            var p = new PlayerState();
            Assert.AreEqual(0, p.Gold);
            Assert.AreEqual(GameRules.StartHp, p.Hp);
            Assert.AreEqual(0, p.Round);
            Assert.AreEqual(0, p.Wins);
            Assert.AreEqual(GameRules.BoardSize, p.Board.Length);
            Assert.AreEqual(GameRules.ShopSize, p.Shop.Length);
            Assert.AreEqual(0, p.UnitCount);
            Assert.IsTrue(p.IsAlive);
        }

        [Test]
        public void PlayerState_IndexValidation()
        {
            Assert.IsTrue(PlayerState.IsValidBoardIndex(0));
            Assert.IsTrue(PlayerState.IsValidBoardIndex(4));
            Assert.IsFalse(PlayerState.IsValidBoardIndex(5));
            Assert.IsFalse(PlayerState.IsValidBoardIndex(-1));
            Assert.IsTrue(PlayerState.IsValidShopIndex(2));
            Assert.IsFalse(PlayerState.IsValidShopIndex(GameRules.ShopSize));
        }

        [Test]
        public void PlayerState_UnitCount_And_IsAlive()
        {
            var p = new PlayerState();
            p.Board[1] = T.Unit(1, 1);
            p.Board[3] = T.Unit(1, 1);
            Assert.AreEqual(2, p.UnitCount);
            p.Hp = 0;
            Assert.IsFalse(p.IsAlive);
        }

        [Test]
        public void SeededRandom_SameSeed_SameSequence()
        {
            var a = new SeededRandom(42);
            var b = new SeededRandom(42);
            Assert.AreEqual(42, a.Seed);
            for (int i = 0; i < 20; i++)
            {
                Assert.AreEqual(a.Next(100), b.Next(100));
                Assert.AreEqual(a.Range(5, 10), b.Range(5, 10));
            }
        }

        [Test]
        public void SeededRandom_RespectsBounds()
        {
            var r = new SeededRandom(1);
            for (int i = 0; i < 200; i++)
            {
                int n = r.Next(3);
                Assert.That(n, Is.InRange(0, 2));
                int m = r.Range(-2, 2);
                Assert.That(m, Is.InRange(-2, 1));
            }
            Assert.AreEqual(0, r.Next(0));
            Assert.AreEqual(7, r.Range(7, 7));
        }

        [Test]
        public void GameRules_MaxTierForRound()
        {
            Assert.AreEqual(1, GameRules.MaxTierForRound(0));
            Assert.AreEqual(1, GameRules.MaxTierForRound(1));
            Assert.AreEqual(1, GameRules.MaxTierForRound(2));
            Assert.AreEqual(2, GameRules.MaxTierForRound(3));
            Assert.AreEqual(3, GameRules.MaxTierForRound(5));
            Assert.AreEqual(GameRules.MaxTier, GameRules.MaxTierForRound(50));
        }
    }
}
