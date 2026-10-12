using NUnit.Framework;

namespace Game.Logic.Tests
{
    public class BattleSimulatorTests
    {
        [Test]
        public void SideA_Wins()
        {
            var r = BattleSimulator.Run(T.Board(T.Unit(3, 3)), T.Board(T.Unit(1, 2)), new SeededRandom(1));
            Assert.AreEqual(BattleOutcome.SideAWins, r.Winner);
            Assert.AreEqual(1, r.Turns);
            Assert.AreEqual(BattleEventType.BattleEnd, r.Events[r.Events.Count - 1].Type);
        }

        [Test]
        public void SideB_Wins()
        {
            var r = BattleSimulator.Run(T.Board(T.Unit(1, 2)), T.Board(T.Unit(2, 5)), new SeededRandom(1));
            Assert.AreEqual(BattleOutcome.SideBWins, r.Winner);
        }

        [Test]
        public void MutualKill_IsDraw()
        {
            var r = BattleSimulator.Run(T.Board(T.Unit(2, 2)), T.Board(T.Unit(2, 2)), new SeededRandom(1));
            Assert.AreEqual(BattleOutcome.Draw, r.Winner);
            Assert.AreEqual(2, T.Count(r.Events, BattleEventType.Die));
        }

        [Test]
        public void EmptyBoards()
        {
            Assert.AreEqual(BattleOutcome.Draw, BattleSimulator.Run(T.Board(), T.Board(), new SeededRandom(1)).Winner);
            Assert.AreEqual(BattleOutcome.SideAWins, BattleSimulator.Run(T.Board(T.Unit(1, 1)), T.Board(), new SeededRandom(1)).Winner);
            Assert.AreEqual(BattleOutcome.SideBWins, BattleSimulator.Run(null, T.Board(T.Unit(1, 1)), new SeededRandom(1)).Winner);
        }

        [Test]
        public void NextUnitStepsUp_AfterFrontDies()
        {
            var a = T.Board(T.Unit(1, 1), T.Unit(5, 5));
            var b = T.Board(T.Unit(1, 4));
            var r = BattleSimulator.Run(a, b, new SeededRandom(1));
            Assert.AreEqual(BattleOutcome.SideAWins, r.Winner);
            Assert.AreEqual(2, r.Turns);
            // Lượt 2 phải là con thứ hai (id 1) đánh.
            int attacks = 0;
            foreach (var e in r.Events)
            {
                if (e.Type != BattleEventType.Attack) continue;
                attacks++;
                if (attacks == 2) Assert.AreEqual(1, e.SourceId);
            }
        }

        [Test]
        public void EmptySlots_AreSkipped_IdsFollowSlot()
        {
            var a = new UnitInstance[GameRules.BoardSize];
            a[3] = T.Unit(5, 5);
            var r = BattleSimulator.Run(a, T.Board(T.Unit(1, 1)), new SeededRandom(1));
            Assert.AreEqual(BattleOutcome.SideAWins, r.Winner);
            Assert.AreEqual(1, r.StartA.Count);
            Assert.AreEqual(3, r.StartA[0].Id);
            Assert.AreEqual(BattleSimulator.SideBIdOffset, r.StartB[0].Id);
        }

        [Test]
        public void DoesNotModifyOriginalBoards()
        {
            var a = T.Board(T.Unit(2, 3));
            var b = T.Board(T.Unit(2, 3));
            BattleSimulator.Run(a, b, new SeededRandom(1), AbilityRegistry.CreateDefault());
            Assert.AreEqual(3, a[0].Health);
            Assert.AreEqual(3, b[0].Health);
        }

        [Test]
        public void ZeroAttack_HitsTurnLimit_Draw()
        {
            var r = BattleSimulator.Run(T.Board(T.Unit(0, 5)), T.Board(T.Unit(0, 5)), new SeededRandom(1));
            Assert.AreEqual(BattleOutcome.Draw, r.Winner);
            Assert.AreEqual(GameRules.MaxBattleTurns, r.Turns);
        }

        [Test]
        public void DamageEvents_ReportRemainingHealth()
        {
            var r = BattleSimulator.Run(T.Board(T.Unit(1, 5)), T.Board(T.Unit(2, 10)), new SeededRandom(1));
            foreach (var e in r.Events)
            {
                if (e.Type != BattleEventType.Damage || e.TargetId != 0) continue;
                Assert.AreEqual(2, e.Amount);
                Assert.AreEqual(3, e.Health);
                break;
            }
        }

        [Test]
        public void SameSeed_SameResult()
        {
            var abilities = AbilityRegistry.CreateDefault();
            UnitInstance[] MakeA() => T.Board(T.Unit(2, 3, AbilityIds.StartSnipeRandom), T.Unit(3, 2, AbilityIds.StartSnipeRandom), T.Unit(1, 4));
            UnitInstance[] MakeB() => T.Board(T.Unit(2, 2), T.Unit(2, 2), T.Unit(2, 2), T.Unit(1, 1));
            var r1 = BattleSimulator.Run(MakeA(), MakeB(), new SeededRandom(7), abilities);
            var r2 = BattleSimulator.Run(MakeA(), MakeB(), new SeededRandom(7), abilities);
            Assert.AreEqual(r1.Winner, r2.Winner);
            Assert.AreEqual(r1.Events.Count, r2.Events.Count);
            for (int i = 0; i < r1.Events.Count; i++)
                Assert.AreEqual(r1.Events[i].ToString(), r2.Events[i].ToString());
        }

        [Test]
        public void Snapshots_CaptureStartStats()
        {
            var r = BattleSimulator.Run(T.Board(T.Unit(2, 3)), T.Board(T.Unit(4, 5), T.Unit(1, 1)), new SeededRandom(1));
            Assert.AreEqual(1, r.StartA.Count);
            Assert.AreEqual(2, r.StartB.Count);
            Assert.AreEqual(BattleSide.B, r.StartB[1].Side);
            Assert.AreEqual(4, r.StartB[0].Attack);
            Assert.AreEqual(5, r.StartB[0].Health);
        }

        [Test]
        public void BattleEvent_ToString_CoversAllTypes()
        {
            Assert.IsNotEmpty(BattleEvent.AttackEvent(0, 100).ToString());
            Assert.IsNotEmpty(BattleEvent.DamageEvent(0, 100, 2, 1, 1).ToString());
            Assert.IsNotEmpty(BattleEvent.DieEvent(0).ToString());
            Assert.IsNotEmpty(BattleEvent.AbilityEvent(0, "x").ToString());
            Assert.IsNotEmpty(BattleEvent.BuffEvent(0, 1, 1, 1, 2, 2).ToString());
            Assert.IsNotEmpty(BattleEvent.EndEvent(BattleOutcome.Draw).ToString());
            Assert.AreEqual("", BattleEvent.AbilityEvent(0, null).AbilityId);
        }
    }
}
