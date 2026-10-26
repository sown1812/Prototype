using System.Collections.Generic;

namespace Game.Logic.Tft
{
    /// <summary>Thu nhập, lãi, chuỗi thắng/thua và giá bán (GAME_DESIGN_TFT.md mục 2).</summary>
    public static class TftEconomy
    {
        public static int Interest(int gold) => System.Math.Min(System.Math.Max(gold, 0) / TftRules.InterestPer, TftRules.MaxInterest);

        public static int StreakBonus(int streak)
        {
            int s = System.Math.Abs(streak);
            return s >= 5 ? 3 : s == 4 ? 2 : s >= 2 ? 1 : 0;
        }

        /// <summary>Vàng nhận đầu vòng: cơ bản + lãi trên số vàng đang giữ + chuỗi + thắng PvP vòng trước.</summary>
        public static int RoundIncome(TftPlayer p, bool wonLastPvp) =>
            TftRules.BaseIncome + Interest(p.Gold) + StreakBonus(p.Streak) + (wonLastPvp ? 1 : 0);

        /// <summary>Cập nhật chuỗi sau một trận PvP (hoà tính là thua).</summary>
        public static void RecordPvp(TftPlayer p, bool won) =>
            p.Streak = won ? (p.Streak > 0 ? p.Streak + 1 : 1) : (p.Streak < 0 ? p.Streak - 1 : -1);

        /// <summary>1★ = giá; 2★ = 3 × giá − 1; 3★ = 9 × giá − 1 (tướng giá 1 không bị trừ 1).</summary>
        public static int SellValue(int cost, int star)
        {
            int v = ChampionPool.CopiesFor(star) * cost;
            return star > 1 && cost > 1 ? v - 1 : v;
        }
    }

    /// <summary>
    /// Mọi thao tác của một người chơi trong pha chuẩn bị. Không throw – trả <see cref="ShopResult"/>.
    /// View chỉ gọi các hàm này rồi vẽ lại theo <see cref="TftPlayer"/>.
    /// </summary>
    public sealed class TftShop
    {
        private readonly TftPlayer _p;
        private readonly ChampionPool _pool;
        private readonly IRandom _random;
        private readonly TftCatalog _catalog;
        private readonly UidSource _uids;

        public TftPlayer Player => _p;
        /// <summary>Match tắt khi đang giao tranh.</summary>
        public bool AllowActions { get; set; } = true;

        public TftShop(TftPlayer player, ChampionPool pool, IRandom random, TftCatalog catalog, UidSource uids)
        {
            _p = player;
            _pool = pool;
            _random = random;
            _catalog = catalog;
            _uids = uids;
        }

        // ---------------- Thao tác người chơi ----------------

        public ShopResult Buy(int slot)
        {
            if (!AllowActions) return ShopResult.Fail(ShopError.NotPrepPhase);
            if (slot < 0 || slot >= _p.Shop.Length) return ShopResult.Fail(ShopError.InvalidSlot);
            var def = _p.Shop[slot];
            if (def == null) return ShopResult.Fail(ShopError.Empty);
            if (_p.Gold < def.Cost) return ShopResult.Fail(ShopError.NotEnoughGold);

            int bench = _p.FirstFreeBench();
            // Hàng chờ đầy vẫn được mua nếu bản này hoàn thành một lần gộp 2★.
            if (bench < 0 && CountOwned(def.Id, 1) < 2) return ShopResult.Fail(ShopError.BenchFull);

            _p.Gold -= def.Cost;
            _p.Shop[slot] = null; // bản này đã rút khỏi kho lúc bày ra
            var ups = new List<StarUp>();
            if (bench >= 0)
            {
                _p.Put(Location.Bench(bench), new ChampionInstance(_uids.Next(), def));
            }
            else
            {
                var pair = Owned(def.Id, 1);
                RemoveInto(pair[1].Where, pair[1].Champion, pair[0].Champion);
                pair[0].Champion.Star = 2;
                ups.Add(new StarUp(pair[0].Champion.Uid, 2, pair[0].Where));
            }
            CombineAll(def.Id, ups);
            return ShopResult.Success(ups);
        }

        public ShopResult Sell(Location from)
        {
            if (!AllowActions) return ShopResult.Fail(ShopError.NotPrepPhase);
            if (!IsValid(from)) return ShopResult.Fail(ShopError.InvalidSlot);
            var c = _p.At(from);
            if (c == null) return ShopResult.Fail(ShopError.Empty);

            int value = TftEconomy.SellValue(c.Def.Cost, c.Star);
            _p.Gold += value;
            foreach (var item in c.Items) StashItem(item);
            c.ClearItems();
            _p.Put(from, null);
            _pool.Return(c.Def, ChampionPool.CopiesFor(c.Star));
            return ShopResult.Success(goldGained: value);
        }

        public ShopResult Reroll()
        {
            if (!AllowActions) return ShopResult.Fail(ShopError.NotPrepPhase);
            if (_p.Gold < TftRules.RerollCost) return ShopResult.Fail(ShopError.NotEnoughGold);
            _p.Gold -= TftRules.RerollCost;
            _p.ShopLocked = false;
            RollShop();
            return ShopResult.Success();
        }

        public ShopResult BuyXp()
        {
            if (!AllowActions) return ShopResult.Fail(ShopError.NotPrepPhase);
            if (_p.Level >= TftRules.MaxLevel) return ShopResult.Fail(ShopError.MaxLevel);
            if (_p.Gold < TftRules.XpBuyCost) return ShopResult.Fail(ShopError.NotEnoughGold);
            _p.Gold -= TftRules.XpBuyCost;
            AddXp(TftRules.XpBuyAmount);
            return ShopResult.Success();
        }

        public ShopResult ToggleLock()
        {
            _p.ShopLocked = !_p.ShopLocked;
            return ShopResult.Success();
        }

        /// <summary>Đưa tướng tới vị trí khác; ô đích có tướng thì đổi chỗ. Không cho vượt giới hạn số tướng trên sân.</summary>
        public ShopResult Move(Location from, Location to)
        {
            if (!AllowActions) return ShopResult.Fail(ShopError.NotPrepPhase);
            if (!IsValid(from) || !IsValid(to)) return ShopResult.Fail(ShopError.InvalidSlot);
            var a = _p.At(from);
            if (a == null) return ShopResult.Fail(ShopError.Empty);
            if (from.Equals(to)) return ShopResult.Success();
            var b = _p.At(to);
            bool addsToBoard = from.Kind == LocationKind.Bench && to.Kind == LocationKind.Board && b == null;
            if (addsToBoard && _p.BoardCount >= _p.BoardLimit) return ShopResult.Fail(ShopError.BoardFull);

            _p.Put(from, b);
            _p.Put(to, a);
            return ShopResult.Success();
        }

        /// <summary>Lắp trang bị từ hàng trang bị. Thành phần gặp thành phần đã lắp thì tự ghép.</summary>
        public ShopResult Equip(int itemBenchIndex, Location target)
        {
            if (!AllowActions) return ShopResult.Fail(ShopError.NotPrepPhase);
            if (itemBenchIndex < 0 || itemBenchIndex >= _p.ItemBench.Length || !IsValid(target))
                return ShopResult.Fail(ShopError.InvalidSlot);
            var item = _p.ItemBench[itemBenchIndex];
            var c = _p.At(target);
            if (item == null || c == null) return ShopResult.Fail(ShopError.Empty);

            if (item.IsComponent)
            {
                for (int i = 0; i < c.Items.Count; i++)
                {
                    var combined = _catalog.Combine(c.Items[i], item);
                    if (combined == null) continue;
                    c.ReplaceItem(i, combined);
                    _p.ItemBench[itemBenchIndex] = null;
                    return ShopResult.Success(combined: combined);
                }
            }
            if (c.ItemsFull) return ShopResult.Fail(ShopError.ItemSlotsFull);
            c.AddItem(item);
            _p.ItemBench[itemBenchIndex] = null;
            return ShopResult.Success();
        }

        // ---------------- Dùng bởi TftMatch ----------------

        /// <summary>Trả các tướng đang bày về kho rồi rút 5 tướng mới theo cấp.</summary>
        public void RollShop()
        {
            for (int i = 0; i < _p.Shop.Length; i++)
            {
                if (_p.Shop[i] != null) _pool.Return(_p.Shop[i]);
                _p.Shop[i] = _pool.Draw(_p.Level, _random);
            }
        }

        /// <summary>Đầu vòng: cộng vàng, +2 EXP, làm mới cửa hàng nếu không khoá.</summary>
        public void StartRound(int income)
        {
            _p.Gold += income;
            AddXp(TftRules.XpPerRound);
            if (!_p.ShopLocked) RollShop();
        }

        public void AddXp(int amount)
        {
            if (_p.Level >= TftRules.MaxLevel) return;
            _p.Xp += amount;
            while (_p.Level < TftRules.MaxLevel && _p.Xp >= _p.XpToNext)
            {
                _p.Xp -= _p.XpToNext;
                _p.Level++;
            }
            if (_p.Level >= TftRules.MaxLevel) _p.Xp = 0;
        }

        /// <summary>Người chơi bị loại: trả mọi tướng (kể cả đang bày) về kho.</summary>
        public void ReturnAllToPool()
        {
            foreach (var (where, c) in new List<(Location, ChampionInstance)>(_p.AllChampions()))
            {
                _pool.Return(c.Def, ChampionPool.CopiesFor(c.Star));
                _p.Put(where, null);
            }
            for (int i = 0; i < _p.Shop.Length; i++)
            {
                _pool.Return(_p.Shop[i]);
                _p.Shop[i] = null;
            }
        }

        /// <summary>Đặt trang bị vào ô trống đầu tiên của hàng trang bị (rơi từ PvE). Hết chỗ thì false.</summary>
        public bool StashItem(ItemDef item)
        {
            int slot = _p.FirstFreeItemSlot();
            if (slot < 0) return false;
            _p.ItemBench[slot] = item;
            return true;
        }

        // ---------------- Nội bộ ----------------

        private bool IsValid(Location l) =>
            l.Kind == LocationKind.Bench ? l.Index >= 0 && l.Index < _p.Bench.Length : TftRules.InHalf(l.Cell);

        private List<(Location Where, ChampionInstance Champion)> Owned(string id, int star)
        {
            var list = new List<(Location, ChampionInstance)>();
            foreach (var e in _p.AllChampions())
                if (e.Champion.Def.Id == id && e.Champion.Star == star) list.Add(e);
            return list;
        }

        private int CountOwned(string id, int star) => Owned(id, star).Count;

        /// <summary>Gộp mọi bộ 3 cùng sao, từ 1★ lên. Con giữ lại là con đầu tiên theo thứ tự sân → hàng chờ.</summary>
        private void CombineAll(string id, List<StarUp> ups)
        {
            for (int star = 1; star < TftRules.MaxStar; star++)
            {
                List<(Location Where, ChampionInstance Champion)> same;
                while ((same = Owned(id, star)).Count >= 3)
                {
                    var keep = same[0];
                    RemoveInto(same[1].Where, same[1].Champion, keep.Champion);
                    RemoveInto(same[2].Where, same[2].Champion, keep.Champion);
                    keep.Champion.Star = star + 1;
                    ups.Add(new StarUp(keep.Champion.Uid, star + 1, keep.Where));
                }
            }
        }

        /// <summary>Bỏ tướng bị gộp; trang bị của nó chuyển sang con giữ lại, thừa thì về hàng trang bị.</summary>
        private void RemoveInto(Location where, ChampionInstance gone, ChampionInstance keep)
        {
            foreach (var item in gone.Items)
            {
                if (!keep.ItemsFull) keep.AddItem(item);
                else StashItem(item);
            }
            gone.ClearItems();
            _p.Put(where, null);
        }
    }
}
