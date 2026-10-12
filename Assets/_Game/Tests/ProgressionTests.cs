using System.Collections.Generic;
using NUnit.Framework;

namespace Game.Logic.Tests
{
    /// <summary>Gộp quân / cấp / đóng băng shop / kỹ năng nhân theo cấp.</summary>
    public class ProgressionTests
    {
        private PlayerState _p;
        private ShopLogic _shop;
        private UnitDef _ant;

        [SetUp]
        public void SetUp()
        {
            _ant = T.Def("ant", 2, 2);
            _p = new PlayerState();
            _shop = new ShopLogic(_p, new List<UnitDef> { _ant }, new SeededRandom(1), AbilityRegistry.CreateDefault());
            _shop.StartRound();
        }

        [Test]
        public void Level_FromExp()
        {
            Assert.AreEqual(1, UnitInstance.LevelForExp(0));
            Assert.AreEqual(1, UnitInstance.LevelForExp(1));
            Assert.AreEqual(2, UnitInstance.LevelForExp(GameRules.ExpForLevel2));
            Assert.AreEqual(3, UnitInstance.LevelForExp(GameRules.ExpForLevel3));
        }

        [Test]
        public void AddExp_ReportsLevelUp_AndClamps()
        {
            var u = new UnitInstance(_ant);
            Assert.IsFalse(u.AddExp(1));
            Assert.IsTrue(u.AddExp(1));
            Assert.AreEqual(2, u.Level);
            u.AddExp(100);
            Assert.AreEqual(GameRules.ExpForLevel3, u.Exp);
            Assert.IsTrue(u.IsMaxLevel);
            Assert.AreEqual(GameRules.ExpForLevel3, u.Clone().Exp);
            Assert.AreEqual(0, new UnitInstance(_ant, 1, 1, -3).Exp);
        }

        [Test]
        public void Buy_OntoSameUnit_Merges()
        {
            _shop.Buy(0, 0);
            Assert.AreEqual(ShopResult.Ok, _shop.Buy(1, 0));
            var u = _p.Board[0];
            Assert.AreEqual(3, u.Attack);
            Assert.AreEqual(3, u.Health);
            Assert.AreEqual(1, u.Exp);
            Assert.AreEqual(-1, _shop.LastLevelUpIndex);
            Assert.AreEqual(ShopResult.Ok, _shop.Buy(2, 0));
            Assert.AreEqual(2, u.Level);
            Assert.AreEqual(0, _shop.LastLevelUpIndex);
            Assert.AreEqual(GameRules.GoldPerRound - 3 * GameRules.UnitCost, _p.Gold);
        }

        [Test]
        public void CheckBuy_DoesNotChangeState()
        {
            Assert.AreEqual(ShopResult.Ok, _shop.CheckBuy(0, 0));
            Assert.IsNull(_p.Board[0]);
            Assert.AreEqual(GameRules.GoldPerRound, _p.Gold);
            _shop.Buy(0, 0);
            Assert.AreEqual(ShopResult.Ok, _shop.CheckBuy(1, 0), "Cùng loại → gộp được");
            Assert.AreEqual(ShopResult.ShopSlotEmpty, _shop.CheckBuy(0, 1));
            Assert.AreEqual(ShopResult.InvalidIndex, _shop.CheckBuy(0, -1));
            _p.Gold = 0;
            Assert.AreEqual(ShopResult.NotEnoughGold, _shop.CheckBuy(1, 1));
        }

        [Test]
        public void Buy_OntoDifferentUnit_Fails()
        {
            _p.Board[0] = T.Unit(1, 1, "", "other");
            Assert.AreEqual(ShopResult.BoardSlotOccupied, _shop.Buy(0, 0));
        }

        [Test]
        public void Buy_OntoMaxLevel_Fails()
        {
            _p.Board[0] = new UnitInstance(_ant, 2, 2, GameRules.ExpForLevel3);
            int gold = _p.Gold;
            Assert.AreEqual(ShopResult.MaxLevel, _shop.Buy(0, 0));
            Assert.AreEqual(gold, _p.Gold);
        }

        [Test]
        public void Merge_TakesMaxStatsPlusOne_SumsExp()
        {
            _p.Board[0] = new UnitInstance(_ant, 5, 2, 1);
            _p.Board[3] = new UnitInstance(_ant, 2, 4, 0);
            Assert.AreEqual(ShopResult.Ok, _shop.Merge(0, 3));
            Assert.IsNull(_p.Board[0]);
            var u = _p.Board[3];
            Assert.AreEqual(6, u.Attack);
            Assert.AreEqual(5, u.Health);
            Assert.AreEqual(2, u.Exp);
            Assert.AreEqual(3, _shop.LastLevelUpIndex);
        }

        [Test]
        public void Merge_FailureCases()
        {
            Assert.AreEqual(ShopResult.InvalidIndex, _shop.Merge(0, 9));
            Assert.AreEqual(ShopResult.SameSlot, _shop.Merge(1, 1));
            Assert.AreEqual(ShopResult.BoardSlotEmpty, _shop.Merge(0, 1));
            _p.Board[0] = new UnitInstance(_ant);
            _p.Board[1] = T.Unit(1, 1, "", "other");
            Assert.AreEqual(ShopResult.NotSameUnit, _shop.Merge(0, 1));
            _p.Board[1] = new UnitInstance(_ant, 1, 1, GameRules.ExpForLevel3);
            Assert.AreEqual(ShopResult.MaxLevel, _shop.Merge(0, 1));
        }

        [Test]
        public void MoveOrMerge_MergesSame_SwapsOtherwise()
        {
            _p.Board[0] = new UnitInstance(_ant);
            _p.Board[1] = new UnitInstance(_ant);
            Assert.AreEqual(ShopResult.Ok, _shop.MoveOrMerge(0, 1));
            Assert.IsNull(_p.Board[0]);
            Assert.AreEqual(1, _p.Board[1].Exp);

            var other = T.Unit(1, 1, "", "other");
            _p.Board[2] = other;
            Assert.AreEqual(ShopResult.Ok, _shop.MoveOrMerge(2, 1));
            Assert.AreSame(other, _p.Board[1]);

            Assert.AreEqual(ShopResult.Ok, _shop.MoveOrMerge(1, 4));
            Assert.AreSame(other, _p.Board[4]);
            Assert.AreEqual(ShopResult.InvalidIndex, _shop.MoveOrMerge(1, 8));
        }

        [Test]
        public void Freeze_KeepsSlotOnReroll_AndRound()
        {
            var pool = T.Pool();
            var p = new PlayerState();
            var shop = new ShopLogic(p, pool, new SeededRandom(5));
            shop.StartRound();
            var kept = p.Shop[1];
            Assert.AreEqual(ShopResult.Ok, shop.ToggleFreeze(1));
            Assert.IsTrue(p.ShopFrozen[1]);
            for (int i = 0; i < 10; i++)
            {
                shop.Reroll();
                shop.StartRound();
                Assert.AreSame(kept, p.Shop[1]);
            }
            Assert.AreEqual(ShopResult.Ok, shop.ToggleFreeze(1));
            Assert.IsFalse(p.ShopFrozen[1]);
        }

        [Test]
        public void Freeze_Failures_AndBuyUnfreezes()
        {
            Assert.AreEqual(ShopResult.InvalidIndex, _shop.ToggleFreeze(5));
            _shop.ToggleFreeze(0);
            _shop.Buy(0, 0);
            Assert.IsFalse(_p.ShopFrozen[0]);
            Assert.AreEqual(ShopResult.ShopSlotEmpty, _shop.ToggleFreeze(0));
            _shop.Reroll();
            Assert.IsNotNull(_p.Shop[0]);
        }

        [Test]
        public void BattleUnit_CarriesLevel()
        {
            var a = T.Board(new UnitInstance(_ant, 1, 1, GameRules.ExpForLevel2));
            var r = BattleSimulator.Run(a, T.Board(), new SeededRandom(1));
            Assert.AreEqual(2, r.StartA[0].Level);
            Assert.AreEqual(1, new BattleUnit(0, BattleSide.A, _ant, 1, 1, 0).Level);
        }

        [Test]
        public void Ability_ScalesWithLevel()
        {
            var def = T.Def("ant", 1, 1, 1, AbilityIds.FaintAttackBehind);
            var a = T.Board(new UnitInstance(def, 1, 1, GameRules.ExpForLevel3), T.Unit(1, 1));
            var r = BattleSimulator.Run(a, T.Board(T.Unit(1, 20)), new SeededRandom(1), AbilityRegistry.CreateDefault());
            foreach (var e in r.Events)
            {
                if (e.Type != BattleEventType.Buff) continue;
                Assert.AreEqual(6, e.AttackDelta);
                return;
            }
            Assert.Fail("Không có buff");
        }

        [Test]
        public void SnipeRandom_Level2_HitsTwoEnemies()
        {
            var def = T.Def("mosquito", 1, 9, 1, AbilityIds.StartSnipeRandom);
            var a = T.Board(new UnitInstance(def, 1, 9, GameRules.ExpForLevel2));
            var r = BattleSimulator.Run(a, T.Board(T.Unit(1, 5), T.Unit(1, 5), T.Unit(1, 5)), new SeededRandom(2), AbilityRegistry.CreateDefault());
            var targets = new HashSet<int>();
            for (int i = 1; i < r.Events.Count && r.Events[i].Type == BattleEventType.Damage; i++) targets.Add(r.Events[i].TargetId);
            Assert.AreEqual(2, targets.Count);
        }

        [Test]
        public void SellGold_ScalesWithLevel()
        {
            _p.Gold = 0;
            _p.Board[0] = new UnitInstance(T.Def("pig", 1, 1, 1, AbilityIds.SellGold), 1, 1, GameRules.ExpForLevel2);
            _shop.Sell(0);
            Assert.AreEqual(GameRules.SellValue + 2, _p.Gold);
        }

        [Test]
        public void Food_BuyAndSlotsByRound()
        {
            _p.Board[0] = new UnitInstance(_ant);
            _p.FoodShop[0] = FoodCatalog.All[0]; // Táo
            Assert.AreEqual(ShopResult.Ok, _shop.BuyFood(0, 0));
            Assert.AreEqual(3, _p.Board[0].Attack);
            Assert.AreEqual(GameRules.GoldPerRound - GameRules.FoodCost, _p.Gold);
            Assert.AreEqual(ShopResult.ShopSlotEmpty, _shop.BuyFood(0, 0));
            _p.FoodShop[1] = FoodCatalog.All[2]; // Sô-cô-la
            Assert.AreEqual(ShopResult.BoardSlotEmpty, _shop.BuyFood(1, 3));
            _shop.BuyFood(1, 0);
            Assert.AreEqual(1, _p.Board[0].Exp);

            Assert.AreEqual(3, GameRules.PetSlotsForRound(1));
            Assert.AreEqual(5, GameRules.PetSlotsForRound(9));
            Assert.AreEqual(2, GameRules.FoodSlotsForRound(3));
            Assert.AreEqual(3, GameRules.LossDamageForRound(7));
        }

        [Test]
        public void Opponent_LevelsScaleWithRound()
        {
            Assert.AreEqual(0, OpponentGenerator.MaxExpForRound(3));
            Assert.Greater(OpponentGenerator.MaxExpForRound(8), 0);
            Assert.AreEqual(GameRules.ExpForLevel3, OpponentGenerator.MaxExpForRound(100));
            var gen = new OpponentGenerator(T.Pool());
            foreach (var u in gen.Generate(1, new SeededRandom(1)))
                if (u != null) Assert.AreEqual(0, u.Exp);
        }
    }
}
