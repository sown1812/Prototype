using NUnit.Framework;

namespace Game.Logic.Tests
{
    public class GameLoopTests
    {
        [Test]
        public void OpponentGenerator_UnitCountAndBonusScale()
        {
            Assert.AreEqual(2, OpponentGenerator.UnitCountForRound(1));
            Assert.AreEqual(3, OpponentGenerator.UnitCountForRound(2));
            Assert.AreEqual(GameRules.BoardSize, OpponentGenerator.UnitCountForRound(20));
            Assert.AreEqual(0, OpponentGenerator.BonusPointsForRound(1));
            Assert.Greater(OpponentGenerator.BonusPointsForRound(5), OpponentGenerator.BonusPointsForRound(2));
        }

        [Test]
        public void OpponentGenerator_Generate_RespectsCountTierAndBonus()
        {
            var gen = new OpponentGenerator(T.Pool());
            var board = gen.Generate(1, new SeededRandom(3));
            int count = 0;
            foreach (var u in board)
            {
                if (u == null) continue;
                count++;
                Assert.AreEqual(1, u.Def.Tier);
                Assert.AreEqual(0, u.BuffAttack + u.BuffHealth);
            }
            Assert.AreEqual(2, count);

            var late = gen.Generate(9, new SeededRandom(3));
            int buffs = 0;
            foreach (var u in late) if (u != null) buffs += u.BuffAttack + u.BuffHealth;
            Assert.AreEqual(OpponentGenerator.BonusPointsForRound(9), buffs);
        }

        [Test]
        public void OpponentGenerator_SameSeed_SameBoard_EmptyPoolEmptyBoard()
        {
            var gen = new OpponentGenerator(T.Pool());
            var a = gen.Generate(6, new SeededRandom(11));
            var b = gen.Generate(6, new SeededRandom(11));
            for (int i = 0; i < a.Length; i++)
                Assert.AreEqual(a[i]?.ToString(), b[i]?.ToString());

            var empty = new OpponentGenerator(null).Generate(3, new SeededRandom(1));
            foreach (var u in empty) Assert.IsNull(u);
        }

        [Test]
        public void StartGame_EntersPrepRound1()
        {
            var loop = new GameLoop(T.Pool(), new SeededRandom(1));
            Assert.AreEqual(GamePhase.NotStarted, loop.Phase);
            loop.StartGame();
            Assert.AreEqual(GamePhase.Prep, loop.Phase);
            Assert.AreEqual(1, loop.Player.Round);
            Assert.AreEqual(GameRules.GoldPerRound, loop.Player.Gold);
            Assert.IsNotNull(loop.Shop);
        }

        [Test]
        public void EndTurn_WithEmptyBoard_LosesHp()
        {
            var loop = new GameLoop(T.Pool(), new SeededRandom(1));
            loop.StartGame();
            var r = loop.EndTurn();
            Assert.IsNotNull(r);
            Assert.AreEqual(GamePhase.Battle, loop.Phase);
            Assert.AreEqual(RoundOutcome.Loss, loop.LastOutcome);
            Assert.AreEqual(GameRules.StartHp - GameRules.LossDamageForRound(1), loop.Player.Hp);
            Assert.IsNull(loop.EndTurn(), "Không EndTurn hai lần");
        }

        [Test]
        public void EndTurn_StrongBoard_Wins()
        {
            var loop = new GameLoop(T.Pool(), new SeededRandom(1));
            loop.StartGame();
            loop.Player.Board[0] = T.Unit(50, 50);
            loop.EndTurn();
            Assert.AreEqual(RoundOutcome.Win, loop.LastOutcome);
            Assert.AreEqual(1, loop.Player.Wins);
            Assert.IsNotNull(loop.LastOpponent);
        }

        [Test]
        public void EndTurn_Draw_NoHpLoss()
        {
            var loop = new GameLoop(new System.Collections.Generic.List<UnitDef> { T.Def("z", 0, 5) }, new SeededRandom(1), null, new GameSettings { BotOpponent = false });
            loop.StartGame();
            loop.Player.Board[0] = T.Unit(0, 5);
            loop.EndTurn();
            Assert.AreEqual(RoundOutcome.Draw, loop.LastOutcome);
            Assert.AreEqual(GameRules.StartHp, loop.Player.Hp);
        }

        [Test]
        public void NextRound_AdvancesRound_OnlyFromBattle()
        {
            var loop = new GameLoop(T.Pool(), new SeededRandom(1));
            Assert.IsFalse(loop.NextRound());
            loop.StartGame();
            Assert.IsFalse(loop.NextRound());
            loop.EndTurn();
            Assert.IsTrue(loop.NextRound());
            Assert.AreEqual(GamePhase.Prep, loop.Phase);
            Assert.AreEqual(2, loop.Player.Round);
            Assert.AreEqual(GameRules.GoldPerRound, loop.Player.Gold);
        }

        [Test]
        public void LosingAllHp_GameOver()
        {
            var loop = new GameLoop(T.Pool(), new SeededRandom(1));
            loop.StartGame();
            int rounds = 0;
            while (loop.Phase != GamePhase.GameOver && rounds < 100)
            {
                loop.EndTurn();
                loop.NextRound();
                rounds++;
            }
            Assert.AreEqual(GamePhase.GameOver, loop.Phase);
            Assert.IsTrue(loop.IsDefeat);
            Assert.IsFalse(loop.IsVictory);
            Assert.AreEqual(0, loop.Player.Hp);
            Assert.AreEqual(6, rounds, "10 máu, mất 1,1,2,2,3,3");
        }

        [Test]
        public void WinningTenRounds_Victory()
        {
            var loop = new GameLoop(T.Pool(), new SeededRandom(1));
            loop.StartGame();
            int rounds = 0;
            while (loop.Phase != GamePhase.GameOver && rounds < 100)
            {
                loop.Player.Board[0] = T.Unit(999, 999);
                loop.EndTurn();
                loop.NextRound();
                rounds++;
            }
            Assert.IsTrue(loop.IsVictory);
            Assert.IsTrue(loop.IsFinished);
            Assert.AreEqual(GameRules.WinsToVictory, rounds);
        }
    }
}
