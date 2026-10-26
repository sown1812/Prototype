using System.Linq;
using Game.Logic.Tft;
using NUnit.Framework;

namespace Game.Logic.Tests
{
    public class TftShopTests
    {
        private TftCatalog _cat;
        private ChampionPool _pool;
        private TftPlayer _p;
        private TftShop _shop;
        private UidSource _uids;

        private ChampionDef Knight => _cat.FindChampion("shield_knight");

        [SetUp]
        public void SetUp()
        {
            _cat = TftCatalog.Default;
            _pool = new ChampionPool(_cat);
            _uids = new UidSource();
            _p = new TftPlayer(0, "me") { Gold = 100 };
            _shop = new TftShop(_p, _pool, new SeededRandom(7), _cat, _uids);
        }

        private void Offer(ChampionDef def, int slot = 0)
        {
            Assert.IsTrue(_pool.Take(def));
            _p.Shop[slot] = def;
        }

        private ChampionInstance Give(ChampionDef def, Location at, int star = 1)
        {
            var c = new ChampionInstance(_uids.Next(), def, star);
            _p.Put(at, c);
            return c;
        }

        [Test]
        public void Pool_StartsFull_AndLevelOneDrawsOnlyCostOne()
        {
            Assert.AreEqual(29, _pool.Remaining("shield_knight"));
            Assert.AreEqual(10, _pool.Remaining("gunner"));
            var rng = new SeededRandom(3);
            for (int i = 0; i < 200; i++) Assert.AreEqual(1, _pool.Draw(1, rng).Cost);
            Assert.AreEqual(8 * 29 - 200, _pool.RemainingOfCost(1));
        }

        [Test]
        public void Buy_PaysPutsOnBench_AndFailsWithoutGold()
        {
            Offer(Knight);
            var r = _shop.Buy(0);
            Assert.IsTrue(r.Ok);
            Assert.AreEqual(99, _p.Gold);
            Assert.IsNull(_p.Shop[0]);
            Assert.AreEqual(Knight, _p.Bench[0].Def);

            Assert.AreEqual(ShopError.Empty, _shop.Buy(0).Error);
            _p.Gold = 0;
            Offer(Knight, 1);
            Assert.AreEqual(ShopError.NotEnoughGold, _shop.Buy(1).Error);
        }

        [Test]
        public void ThreeCopies_CombineInto2Star_KeepingBoardCopyAndItems()
        {
            var onBoard = Give(Knight, Location.Board(new Cell(3, 0)));
            var benched = Give(Knight, Location.Bench(0));
            _p.ItemBench[0] = _cat.FindItem("sword");
            Assert.IsTrue(_shop.Equip(0, Location.Bench(0)).Ok);

            Offer(Knight);
            var r = _shop.Buy(0);
            Assert.IsTrue(r.Ok);
            Assert.AreEqual(1, r.StarUps.Count);
            Assert.AreEqual(onBoard.Uid, r.StarUps[0].Uid);
            Assert.AreEqual(2, onBoard.Star);
            Assert.AreEqual(1, _p.AllChampions().Count());
            Assert.AreEqual("sword", onBoard.Items.Single().Id, "trang bị của con bị gộp chuyển sang con giữ lại");
        }

        [Test]
        public void NineCopies_ChainTo3Star()
        {
            Give(Knight, Location.Bench(0), star: 2);
            Give(Knight, Location.Bench(1), star: 2);
            Give(Knight, Location.Bench(2));
            Give(Knight, Location.Bench(3));
            Offer(Knight);
            var r = _shop.Buy(0);
            CollectionAssert.AreEqual(new[] { 2, 3 }, r.StarUps.Select(s => s.NewStar).ToArray());
            Assert.AreEqual(3, _p.AllChampions().Single().Champion.Star);
        }

        [Test]
        public void FullBench_AllowsBuyOnlyWhenItCompletesACombine()
        {
            var archer = _cat.FindChampion("royal_archer");
            for (int i = 0; i < TftRules.BenchSize; i++) Give(i < 2 ? Knight : archer, Location.Bench(i));
            Offer(_cat.FindChampion("sprite"), 1);
            Assert.AreEqual(ShopError.BenchFull, _shop.Buy(1).Error);

            Offer(Knight);
            var r = _shop.Buy(0);
            Assert.IsTrue(r.Ok);
            Assert.AreEqual(2, _p.Bench[0].Star);
            Assert.IsNull(_p.Bench[1]);
        }

        [Test]
        public void Sell_RefundsByStar_AndReturnsCopiesToPool()
        {
            var lich = _cat.FindChampion("lich");
            Assert.IsTrue(_pool.Take(lich) && _pool.Take(lich) && _pool.Take(lich));
            Give(lich, Location.Bench(0), star: 2);
            int before = _pool.Remaining("lich");
            var r = _shop.Sell(Location.Bench(0));
            Assert.AreEqual(3 * 4 - 1, r.GoldGained);
            Assert.AreEqual(before + 3, _pool.Remaining("lich"));
            Assert.AreEqual(3, TftEconomy.SellValue(1, 2));
        }

        [Test]
        public void Move_RespectsBoardLimit_AndSwaps()
        {
            _p.Level = 1;
            var a = Give(Knight, Location.Bench(0));
            var b = Give(Knight, Location.Bench(1));
            Assert.IsTrue(_shop.Move(Location.Bench(0), Location.Board(new Cell(0, 0))).Ok);
            Assert.AreEqual(ShopError.BoardFull, _shop.Move(Location.Bench(1), Location.Board(new Cell(1, 0))).Error);
            Assert.IsTrue(_shop.Move(Location.Bench(1), Location.Board(new Cell(0, 0))).Ok, "đổi chỗ không làm tăng số tướng");
            Assert.AreSame(b, _p.At(Location.Board(new Cell(0, 0))));
            Assert.AreSame(a, _p.Bench[1]);
            Assert.AreEqual(ShopError.InvalidSlot, _shop.Move(Location.Bench(1), Location.Board(new Cell(0, 4))).Error);
        }

        [Test]
        public void Equip_CombinesComponents_AndCapsAtThreeItems()
        {
            var c = Give(Knight, Location.Bench(0));
            _p.ItemBench[0] = _cat.FindItem("sword");
            _p.ItemBench[1] = _cat.FindItem("bow");
            _shop.Equip(0, Location.Bench(0));
            var r = _shop.Equip(1, Location.Bench(0));
            Assert.AreEqual("windblade", r.CombinedItem.Id);
            Assert.AreEqual(1, c.Items.Count);

            _p.ItemBench[0] = _cat.FindItem("greatblade");
            _p.ItemBench[1] = _cat.FindItem("stormbow");
            _p.ItemBench[2] = _cat.FindItem("wizard_hat");
            _shop.Equip(0, Location.Bench(0));
            _shop.Equip(1, Location.Bench(0));
            Assert.AreEqual(ShopError.ItemSlotsFull, _shop.Equip(2, Location.Bench(0)).Error);
        }

        [Test]
        public void Economy_InterestStreakIncome_AndXpLevelsUp()
        {
            _p.Gold = 57;
            _p.Streak = -4;
            Assert.AreEqual(5 + 5 + 2, TftEconomy.RoundIncome(_p, wonLastPvp: false));
            TftEconomy.RecordPvp(_p, won: true);
            Assert.AreEqual(1, _p.Streak);

            _p.Level = 3;
            _p.Xp = 0;
            _p.Gold = 8;
            Assert.IsTrue(_shop.BuyXp().Ok);
            Assert.IsTrue(_shop.BuyXp().Ok);
            Assert.AreEqual(4, _p.Level, "6 EXP để lên 4, dư 2");
            Assert.AreEqual(2, _p.Xp);
        }

        [Test]
        public void Traits_CountUniqueChampionsOnBoardOnly_ActiveFirst()
        {
            Give(Knight, Location.Board(new Cell(0, 0)));
            Give(Knight, Location.Board(new Cell(1, 0)));                          // trùng tướng: không tính thêm
            Give(_cat.FindChampion("royal_archer"), Location.Board(new Cell(2, 0)));
            Give(_cat.FindChampion("dwarf_guard"), Location.Board(new Cell(3, 0)));
            Give(_cat.FindChampion("court_mage"), Location.Bench(0));             // hàng chờ: không tính

            var traits = TraitCounter.Count(_p);
            var byId = traits.ToDictionary(t => t.Trait.Id);
            Assert.AreEqual(2, byId["kingdom"].Count);
            Assert.AreEqual(2, byId["guardian"].Count);
            Assert.IsTrue(byId["kingdom"].IsActive);
            Assert.AreEqual(4, byId["kingdom"].NextThreshold);
            Assert.IsFalse(byId.ContainsKey("mage"));
            Assert.IsTrue(traits.TakeWhile(t => t.IsActive).Count() == traits.Count(t => t.IsActive), "đang kích hoạt đứng trước");
            Assert.AreEqual(1, byId["dwarf"].Count);
        }

        [Test]
        public void Reroll_ReturnsOfferedChampionsToPool()
        {
            _p.Level = 1;
            _shop.RollShop();
            int left = _pool.RemainingOfCost(1);
            Assert.AreEqual(8 * 29 - 5, left);
            Assert.IsTrue(_shop.Reroll().Ok);
            Assert.AreEqual(left, _pool.RemainingOfCost(1));
            Assert.AreEqual(98, _p.Gold);
        }

        [Test]
        public void Checks_PredictActions_WithoutChangingState()
        {
            _p.Level = 1;
            Give(Knight, Location.Board(new Cell(3, 3)));
            var bench = Give(_cat.FindChampion("royal_archer"), Location.Bench(0));
            Assert.AreEqual(ShopError.BoardFull, _shop.CheckMove(Location.Bench(0), Location.Board(new Cell(0, 0))));
            Assert.AreEqual(ShopError.None, _shop.CheckMove(Location.Bench(0), Location.Board(new Cell(3, 3))), "đổi chỗ vẫn được");
            Assert.AreEqual(_shop.CheckMove(Location.Bench(0), Location.Board(new Cell(0, 0))),
                _shop.Move(Location.Bench(0), Location.Board(new Cell(0, 0))).Error);

            _p.ItemBench[0] = _cat.FindItem("sword");
            _p.ItemBench[1] = _cat.FindItem("bow");
            Assert.AreEqual(ShopError.None, _shop.CheckEquip(0, Location.Bench(0)));
            Assert.IsTrue(_shop.Equip(0, Location.Bench(0)).Ok);
            Assert.AreEqual("windblade", _shop.PreviewCombine(_p.ItemBench[1], bench).Id);
            Assert.AreEqual("windblade", _shop.Equip(1, Location.Bench(0)).CombinedItem.Id);

            Assert.AreEqual(TftEconomy.SellValue(1, 1), _shop.SellValue(Location.Bench(0)));
            Assert.AreEqual(0, _shop.SellValue(Location.Bench(5)));
            int gold = _p.Gold;
            Assert.AreEqual(ShopError.None, _shop.CheckReroll());
            Assert.AreEqual(gold, _p.Gold);
        }
    }
}
