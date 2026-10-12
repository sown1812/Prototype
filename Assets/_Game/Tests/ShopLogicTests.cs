using NUnit.Framework;

namespace Game.Logic.Tests
{
    public class ShopLogicTests
    {
        private PlayerState _p;
        private ShopLogic _shop;

        [SetUp]
        public void SetUp()
        {
            _p = new PlayerState();
            _shop = new ShopLogic(_p, T.Pool(), new SeededRandom(1), AbilityRegistry.CreateDefault());
            _shop.StartRound();
        }

        [Test]
        public void StartRound_SetsGold_IncrementsRound_FillsShop()
        {
            Assert.AreEqual(1, _p.Round);
            Assert.AreEqual(GameRules.GoldPerRound, _p.Gold);
            for (int i = 0; i < GameRules.ShopSize; i++)
            {
                var d = _p.Shop[i];
                if (i >= GameRules.PetSlotsForRound(1)) { Assert.IsNull(d, "Ô chưa mở"); continue; }
                Assert.IsNotNull(d);
                Assert.AreEqual(1, d.Tier, "Vòng 1 chỉ có tier 1");
            }
            Assert.IsNotNull(_p.FoodShop[0]);
            Assert.IsNull(_p.FoodShop[1], "Vòng 1 chỉ có 1 ô đồ ăn");
            _p.Gold = 2;
            _shop.StartRound();
            Assert.AreEqual(2, _p.Round);
            Assert.AreEqual(GameRules.GoldPerRound, _p.Gold);
        }

        [Test]
        public void Buy_Ok_PlacesUnit_SpendsGold_EmptiesShopSlot()
        {
            var def = _p.Shop[0];
            Assert.AreEqual(ShopResult.Ok, _shop.Buy(0, 2));
            Assert.AreSame(def, _p.Board[2].Def);
            Assert.AreEqual(GameRules.GoldPerRound - GameRules.UnitCost, _p.Gold);
            Assert.IsNull(_p.Shop[0]);
        }

        [Test]
        public void Buy_Fails_NotEnoughGold()
        {
            _p.Gold = GameRules.UnitCost - 1;
            Assert.AreEqual(ShopResult.NotEnoughGold, _shop.Buy(0, 0));
            Assert.IsNull(_p.Board[0]);
            Assert.IsNotNull(_p.Shop[0]);
        }

        [Test]
        public void Buy_Fails_SlotOccupied()
        {
            _p.Board[0] = T.Unit(1, 1, "", "not-in-shop");
            int gold = _p.Gold;
            Assert.AreEqual(ShopResult.BoardSlotOccupied, _shop.Buy(1, 0));
            Assert.AreEqual(gold, _p.Gold);
        }

        [Test]
        public void Buy_Fails_ShopSlotEmpty()
        {
            _shop.Buy(0, 0);
            Assert.AreEqual(ShopResult.ShopSlotEmpty, _shop.Buy(0, 1));
        }

        [Test]
        public void Buy_Fails_InvalidIndex()
        {
            Assert.AreEqual(ShopResult.InvalidIndex, _shop.Buy(-1, 0));
            Assert.AreEqual(ShopResult.InvalidIndex, _shop.Buy(GameRules.ShopSize, 0));
            Assert.AreEqual(ShopResult.InvalidIndex, _shop.Buy(0, 5));
        }

        [Test]
        public void Sell_Ok_RemovesUnit_GivesGold()
        {
            _p.Board[1] = T.Unit(1, 1);
            int gold = _p.Gold;
            Assert.AreEqual(ShopResult.Ok, _shop.Sell(1));
            Assert.IsNull(_p.Board[1]);
            Assert.AreEqual(gold + GameRules.SellValue, _p.Gold);
        }

        [Test]
        public void Sell_Fails_EmptyOrInvalid()
        {
            Assert.AreEqual(ShopResult.BoardSlotEmpty, _shop.Sell(0));
            Assert.AreEqual(ShopResult.InvalidIndex, _shop.Sell(9));
        }

        [Test]
        public void Reroll_Ok_CostsGold()
        {
            Assert.AreEqual(ShopResult.Ok, _shop.Reroll());
            Assert.AreEqual(GameRules.GoldPerRound - GameRules.RerollCost, _p.Gold);
            for (int i = 0; i < GameRules.PetSlotsForRound(1); i++) Assert.IsNotNull(_p.Shop[i]);
        }

        [Test]
        public void Reroll_RefillsBoughtSlots()
        {
            _shop.Buy(0, 0);
            _shop.Reroll();
            Assert.IsNotNull(_p.Shop[0]);
        }

        [Test]
        public void Reroll_Fails_NotEnoughGold()
        {
            _p.Gold = 0;
            var before = _p.Shop[0];
            Assert.AreEqual(ShopResult.NotEnoughGold, _shop.Reroll());
            Assert.AreSame(before, _p.Shop[0]);
        }

        [Test]
        public void Swap_Ok_SwapsAndMoves()
        {
            var a = T.Unit(1, 1);
            var b = T.Unit(2, 2);
            _p.Board[0] = a;
            _p.Board[1] = b;
            Assert.AreEqual(ShopResult.Ok, _shop.Swap(0, 1));
            Assert.AreSame(b, _p.Board[0]);
            Assert.AreSame(a, _p.Board[1]);

            Assert.AreEqual(ShopResult.Ok, _shop.Swap(1, 4));
            Assert.IsNull(_p.Board[1]);
            Assert.AreSame(a, _p.Board[4]);
        }

        [Test]
        public void Swap_Fails_Cases()
        {
            Assert.AreEqual(ShopResult.BoardSlotEmpty, _shop.Swap(0, 1));
            _p.Board[0] = T.Unit(1, 1);
            Assert.AreEqual(ShopResult.SameSlot, _shop.Swap(0, 0));
            Assert.AreEqual(ShopResult.InvalidIndex, _shop.Swap(0, 7));
        }

        [Test]
        public void RollShop_RespectsTierByRound()
        {
            _p.Round = 5;
            bool sawHigh = false;
            for (int i = 0; i < 50; i++)
            {
                _shop.RollShop();
                foreach (var d in _p.Shop) if (d != null && d.Tier > 1) sawHigh = true;
            }
            Assert.IsTrue(sawHigh);
        }

        [Test]
        public void RollShop_EmptyPool_LeavesNulls()
        {
            var shop = new ShopLogic(new PlayerState(), null, new SeededRandom(1));
            shop.StartRound();
            foreach (var d in shop.State.Shop) Assert.IsNull(d);
        }

        [Test]
        public void Candidates_FiltersByTier()
        {
            Assert.AreEqual(2, ShopLogic.Candidates(T.Pool(), 1).Count);
            Assert.AreEqual(4, ShopLogic.Candidates(T.Pool(), 3).Count);
            Assert.AreEqual(0, ShopLogic.Candidates(null, 3).Count);
        }

        [Test]
        public void LastActivations_ClearedOnPlainAction()
        {
            _p.Board[0] = T.Unit(1, 1, AbilityIds.SellGold);
            _shop.Sell(0);
            Assert.AreEqual(1, _shop.LastActivations.Count);
            _shop.Reroll();
            Assert.AreEqual(0, _shop.LastActivations.Count);
        }
    }
}
