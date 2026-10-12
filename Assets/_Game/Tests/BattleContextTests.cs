using System.Collections.Generic;
using NUnit.Framework;

namespace Game.Logic.Tests
{
    public class BattleContextTests
    {
        private List<BattleUnit> _a;
        private List<BattleUnit> _b;
        private BattleContext _ctx;

        [SetUp]
        public void SetUp()
        {
            _a = new List<BattleUnit>
            {
                new BattleUnit(0, BattleSide.A, T.Def("a0", 1, 1), 1, 1),
                new BattleUnit(1, BattleSide.A, T.Def("a1", 1, 1), 1, 1),
                new BattleUnit(2, BattleSide.A, T.Def("a2", 1, 1), 1, 1),
            };
            _b = new List<BattleUnit> { new BattleUnit(100, BattleSide.B, T.Def("b0", 1, 1), 1, 1) };
            _ctx = new BattleContext(_a, _b, new FixedRandom(0));
        }

        [Test]
        public void AliveAlliesEnemies()
        {
            _a[1].IsDead = true;
            Assert.AreEqual(2, _ctx.Alive(BattleSide.A).Count);
            Assert.AreEqual(1, _ctx.Allies(_a[0]).Count);
            Assert.AreEqual(2, _ctx.Allies(_a[0], true).Count);
            Assert.AreEqual(1, _ctx.Enemies(_a[0]).Count);
            Assert.AreSame(_a, _ctx.RawSide(BattleSide.A));
            Assert.AreEqual(BattleSide.B, BattleContext.Opposite(BattleSide.A));
            Assert.AreEqual(BattleSide.A, BattleContext.Opposite(BattleSide.B));
        }

        [Test]
        public void UnitBehindAndAhead_SkipDead()
        {
            _a[1].IsDead = true;
            Assert.AreSame(_a[2], _ctx.UnitBehind(_a[0]));
            Assert.AreSame(_a[0], _ctx.UnitAhead(_a[2]));
            Assert.IsNull(_ctx.UnitBehind(_a[2]));
            Assert.IsNull(_ctx.UnitAhead(_a[0]));
            Assert.AreSame(_a[2], _ctx.UnitBehind(_a[1]), "Con đã chết vẫn tìm được con phía sau");
        }

        [Test]
        public void PickRandom_NoDuplicates_Capped()
        {
            var picked = _ctx.PickRandom(_a, 5);
            Assert.AreEqual(3, picked.Count);
            CollectionAssert.AllItemsAreUnique(picked);
        }

        [Test]
        public void DealDamage_And_Buff_RecordEvents_IgnoreDeadOrNull()
        {
            _ctx.DealDamage(_a[0], _b[0], 1);
            Assert.AreEqual(0, _b[0].Health);
            _ctx.Buff(null, _a[1], 2, 3);
            Assert.AreEqual(3, _a[1].Attack);
            Assert.AreEqual(4, _a[1].Health);
            Assert.AreEqual(2, _ctx.Events.Count);
            Assert.AreEqual(-1, _ctx.Events[1].SourceId);

            _a[2].IsDead = true;
            _ctx.DealDamage(null, _a[2], 5);
            _ctx.Buff(null, _a[2], 1, 1);
            _ctx.DealDamage(null, null, 5);
            _ctx.Buff(null, _a[0], 0, 0);
            _ctx.DealDamage(null, _a[0], 0);
            Assert.AreEqual(2, _ctx.Events.Count);
        }

        [Test]
        public void BattleUnit_AbilityId_FromDef()
        {
            var u = new BattleUnit(5, BattleSide.A, T.Def("x", 1, 1, 1, "abc"), 3, 4);
            Assert.AreEqual("abc", u.AbilityId);
            var s = new BattleUnitSnapshot(u);
            Assert.AreEqual(5, s.Id);
            Assert.AreEqual(3, s.Attack);
            Assert.AreEqual(4, s.Health);
        }
    }
}
