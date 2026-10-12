using System.Collections.Generic;
using NUnit.Framework;

namespace Game.Logic.Tests
{
    public class AbilityTests
    {
        private AbilityRegistry _abilities;

        [SetUp]
        public void SetUp() => _abilities = AbilityRegistry.CreateDefault();

        private BattleResult Run(UnitInstance[] a, UnitInstance[] b, IRandom rng = null) =>
            BattleSimulator.Run(a, b, rng ?? new SeededRandom(1), _abilities);

        private static BattleEvent FirstBuff(BattleResult r)
        {
            foreach (var e in r.Events) if (e.Type == BattleEventType.Buff) return e;
            return null;
        }

        [Test]
        public void Registry_HasAllAbilities_AndDescriptions()
        {
            int n = 0;
            foreach (var a in _abilities.All)
            {
                n++;
                Assert.IsNotEmpty(a.Description);
                Assert.AreNotEqual(AbilityTrigger.None, a.Trigger);
                Assert.AreSame(a, _abilities.Get(a.Id));
            }
            Assert.AreEqual(30, n);
            Assert.IsNull(_abilities.Get(""));
            Assert.IsNull(_abilities.Get(null));
            Assert.IsNull(_abilities.Get("nope"));
            Assert.IsTrue(_abilities.Has(AbilityIds.SellGold));
            Assert.IsFalse(_abilities.Has("nope"));
        }

        [Test]
        public void Registry_Register_IgnoresNull_ReplacesSameId()
        {
            var r = new AbilityRegistry();
            r.Register(null);
            r.Register(new SellGold());
            r.Register(new SellGold());
            int n = 0;
            foreach (var _ in r.All) n++;
            Assert.AreEqual(1, n);
        }

        [Test]
        public void FaintAttackBehind_BuffsUnitBehind()
        {
            var r = Run(T.Board(T.Unit(1, 1, AbilityIds.FaintAttackBehind), T.Unit(1, 1)), T.Board(T.Unit(1, 10)));
            var buff = FirstBuff(r);
            Assert.IsNotNull(buff);
            Assert.AreEqual(1, buff.TargetId);
            Assert.AreEqual(2, buff.AttackDelta);
            Assert.AreEqual(3, buff.Attack);
        }

        [Test]
        public void FaintAttackBehind_NoOneBehind_NoBuff()
        {
            var r = Run(T.Board(T.Unit(1, 1, AbilityIds.FaintAttackBehind)), T.Board(T.Unit(1, 10)));
            Assert.AreEqual(1, T.Count(r.Events, BattleEventType.AbilityTrigger));
            Assert.AreEqual(0, T.Count(r.Events, BattleEventType.Buff));
        }

        [Test]
        public void FaintHealthBehind_GivesThreeHealth()
        {
            var r = Run(T.Board(T.Unit(1, 1, AbilityIds.FaintHealthBehind), T.Unit(1, 1)), T.Board(T.Unit(1, 10)));
            var buff = FirstBuff(r);
            Assert.AreEqual(1, buff.TargetId);
            Assert.AreEqual(3, buff.HealthDelta);
            Assert.AreEqual(4, buff.Health);
        }

        [Test]
        public void FaintBuffTwoBehind_BuffsTwo()
        {
            var r = Run(T.Board(T.Unit(1, 1, AbilityIds.FaintBuffTwoBehind), T.Unit(1, 1), T.Unit(1, 1), T.Unit(1, 1)),
                T.Board(T.Unit(1, 50)));
            var targets = new List<int>();
            foreach (var e in r.Events)
                if (e.Type == BattleEventType.Buff) targets.Add(e.TargetId);
            CollectionAssert.AreEqual(new[] { 1, 2 }, targets);
        }

        [Test]
        public void FaintDamageAll_HitsBothSides_ChainKills()
        {
            // A0 chết → 2 sát thương lên A1 (2 máu) và B0 → cả hai chết.
            var r = Run(T.Board(T.Unit(1, 1, AbilityIds.FaintDamageAll), T.Unit(1, 2)), T.Board(T.Unit(1, 3)));
            Assert.AreEqual(BattleOutcome.Draw, r.Winner);
            Assert.AreEqual(3, T.Count(r.Events, BattleEventType.Die));
        }

        [Test]
        public void StartSnipeRandom_DamagesOneEnemy_BeforeCombat()
        {
            var r = Run(T.Board(T.Unit(1, 5, AbilityIds.StartSnipeRandom)), T.Board(T.Unit(1, 1), T.Unit(1, 1)), new FixedRandom(1));
            Assert.AreEqual(BattleEventType.AbilityTrigger, r.Events[0].Type);
            Assert.AreEqual(BattleEventType.Damage, r.Events[1].Type);
            Assert.AreEqual(BattleSimulator.SideBIdOffset + 1, r.Events[1].TargetId);
            Assert.AreEqual(BattleEventType.Die, r.Events[2].Type);
        }

        [Test]
        public void StartSnipeLast_HitsLastEnemyForThree()
        {
            var r = Run(T.Board(T.Unit(1, 5, AbilityIds.StartSnipeLast)), T.Board(T.Unit(1, 9), T.Unit(1, 9), T.Unit(1, 9)));
            Assert.AreEqual(BattleSimulator.SideBIdOffset + 2, r.Events[1].TargetId);
            Assert.AreEqual(3, r.Events[1].Amount);
        }

        [Test]
        public void StartBuffAhead_GivesHalfAttackToUnitAhead()
        {
            var r = Run(T.Board(T.Unit(1, 1), T.Unit(4, 1, AbilityIds.StartBuffAhead)), T.Board(T.Unit(1, 1)));
            var buff = FirstBuff(r);
            Assert.AreEqual(0, buff.TargetId);
            Assert.AreEqual(2, buff.AttackDelta);
        }

        [Test]
        public void StartBuffAhead_MinimumOne_NoneAhead_NoBuff()
        {
            var r = Run(T.Board(T.Unit(1, 1), T.Unit(1, 1, AbilityIds.StartBuffAhead)), T.Board(T.Unit(1, 9)));
            Assert.AreEqual(1, FirstBuff(r).AttackDelta);
            var r2 = Run(T.Board(T.Unit(1, 1, AbilityIds.StartBuffAhead)), T.Board(T.Unit(1, 9)));
            Assert.IsNull(FirstBuff(r2));
        }

        [Test]
        public void StartOfBattle_OrderedByAttackDescending()
        {
            var r = Run(T.Board(T.Unit(1, 5, AbilityIds.StartSnipeLast)), T.Board(T.Unit(3, 5, AbilityIds.StartSnipeLast)));
            Assert.AreEqual(BattleSimulator.SideBIdOffset, r.Events[0].SourceId);
        }

        [Test]
        public void BuyBuffRandom_BuffsAnotherUnit()
        {
            var p = new PlayerState();
            var pool = new List<UnitDef> { T.Def("otter", 1, 1, 1, AbilityIds.BuyBuffRandom) };
            var shop = new ShopLogic(p, pool, new FixedRandom(0), _abilities);
            shop.StartRound();
            var friend = T.Unit(1, 1);
            p.Board[0] = friend;
            Assert.AreEqual(ShopResult.Ok, shop.Buy(0, 1));
            Assert.AreEqual(2, friend.Attack);
            Assert.AreEqual(2, friend.Health);
            Assert.AreEqual(1, p.Board[1].Attack, "Không tự buff bản thân");
            Assert.AreEqual(1, shop.LastActivations.Count);
            Assert.AreEqual(1, shop.LastActivations[0].BoardIndex);
        }

        [Test]
        public void BuyBuffRandom_Alone_NoEffect()
        {
            var p = new PlayerState();
            var pool = new List<UnitDef> { T.Def("otter", 1, 1, 1, AbilityIds.BuyBuffRandom) };
            var shop = new ShopLogic(p, pool, new SeededRandom(1), _abilities);
            shop.StartRound();
            Assert.AreEqual(ShopResult.Ok, shop.Buy(0, 0));
            Assert.AreEqual(1, p.Board[0].Attack);
        }

        [Test]
        public void SellGold_GivesExtraGold()
        {
            var p = new PlayerState { Gold = 0 };
            var shop = new ShopLogic(p, T.Pool(), new SeededRandom(1), _abilities);
            p.Board[0] = T.Unit(1, 1, AbilityIds.SellGold);
            shop.Sell(0);
            Assert.AreEqual(GameRules.SellValue + 1, p.Gold);
            Assert.AreEqual(AbilityIds.SellGold, shop.LastActivations[0].AbilityId);
        }

        [Test]
        public void SellHealthTwo_BuffsTwoOthers()
        {
            var p = new PlayerState();
            var shop = new ShopLogic(p, T.Pool(), new SeededRandom(3), _abilities);
            var a = T.Unit(1, 1);
            var b = T.Unit(1, 1);
            var c = T.Unit(1, 1);
            p.Board[0] = T.Unit(1, 1, AbilityIds.SellHealthTwo);
            p.Board[1] = a;
            p.Board[2] = b;
            p.Board[3] = c;
            shop.Sell(0);
            Assert.AreEqual(3 + 2, a.Health + b.Health + c.Health);
        }

        [Test]
        public void ShopAbilities_IgnoredWithoutRegistry()
        {
            var p = new PlayerState { Gold = 0 };
            var shop = new ShopLogic(p, T.Pool(), new SeededRandom(1));
            p.Board[0] = T.Unit(1, 1, AbilityIds.SellGold);
            shop.Sell(0);
            Assert.AreEqual(GameRules.SellValue, p.Gold);
        }

        [Test]
        public void BattleAbilities_DoNotFireOnShopAndViceVersa()
        {
            // SellGold không kích hoạt trong trận; FaintAttackBehind không kích hoạt khi bán.
            var r = Run(T.Board(T.Unit(1, 1, AbilityIds.SellGold)), T.Board(T.Unit(1, 1)));
            Assert.AreEqual(0, T.Count(r.Events, BattleEventType.AbilityTrigger));
            var p = new PlayerState();
            var shop = new ShopLogic(p, T.Pool(), new SeededRandom(1), _abilities);
            p.Board[0] = T.Unit(1, 1, AbilityIds.FaintAttackBehind);
            shop.Sell(0);
            Assert.AreEqual(0, shop.LastActivations.Count);
        }
    }
}
