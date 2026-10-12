using System.Collections.Generic;

namespace Game.Logic
{
    public enum ShopResult
    {
        Ok,
        NotEnoughGold,
        InvalidIndex,
        ShopSlotEmpty,
        BoardSlotOccupied,
        BoardSlotEmpty,
        SameSlot,
        /// <summary>Gộp vào quân đã đạt cấp tối đa.</summary>
        MaxLevel,
        /// <summary>Gộp hai quân khác loại.</summary>
        NotSameUnit,
    }

    /// <summary>Một lần kỹ năng kích hoạt trong pha chuẩn bị (để View hiển thị).</summary>
    public readonly struct AbilityActivation
    {
        public string AbilityId { get; }
        public int BoardIndex { get; }

        public AbilityActivation(string abilityId, int boardIndex)
        {
            AbilityId = abilityId;
            BoardIndex = boardIndex;
        }
    }

    /// <summary>Luật pha chuẩn bị: mua, bán, reroll, đổi chỗ. Không throw – trả ShopResult.</summary>
    public sealed class ShopLogic : IShopActions
    {
        private readonly List<AbilityActivation> _lastActivations = new List<AbilityActivation>();

        public PlayerState State { get; }
        public IReadOnlyList<UnitDef> Pool { get; }
        public IReadOnlyList<FoodDef> FoodPool { get; set; } = FoodCatalog.All;
        /// <summary>Kho quân chung (chế độ online). Null = shop vô hạn như chơi đơn.</summary>
        public SharedUnitPool SharedPool { get; set; }
        public IRandom Random { get; }
        public AbilityRegistry Abilities { get; }
        public Economy Economy { get; set; } = new Economy();

        /// <summary>Kỹ năng đã kích hoạt trong lần gọi Buy/Sell gần nhất.</summary>
        public IReadOnlyList<AbilityActivation> LastActivations => _lastActivations;

        /// <summary>Ô bàn cờ vừa lên cấp trong lần gọi gần nhất (-1 nếu không).</summary>
        public int LastLevelUpIndex { get; private set; } = -1;

        public ShopLogic(PlayerState state, IReadOnlyList<UnitDef> pool, IRandom random, AbilityRegistry abilities = null)
        {
            State = state;
            Pool = pool ?? new List<UnitDef>();
            Random = random;
            Abilities = abilities;
        }

        /// <summary>Sang vòng mới: Round+1, vàng đặt lại GoldPerRound, reroll shop miễn phí.</summary>
        public void StartRound()
        {
            BeginAction();
            State.Round++;
            State.Gold = Economy.GoldPerRound;
            RollShop();
            RunBoardTrigger(AbilityTrigger.OnStartTurn);
        }

        /// <summary>Kết thúc pha chuẩn bị: kích hoạt OnEndTurn của các con trên bàn (GameLoop gọi trước trận).</summary>
        public void EndTurn()
        {
            BeginAction();
            RunBoardTrigger(AbilityTrigger.OnEndTurn);
        }

        private void RunBoardTrigger(AbilityTrigger trigger)
        {
            if (Abilities == null) return;
            var ctx = new ShopContext(State, Random);
            for (int i = 0; i < GameRules.BoardSize; i++)
            {
                var u = State.Board[i];
                if (u == null) continue;
                var ability = Abilities.Get(u.Def.AbilityId);
                if (ability == null || ability.Trigger != trigger) continue;
                if (trigger == AbilityTrigger.OnStartTurn) ability.OnStartTurn(ctx, u, i);
                else ability.OnEndTurn(ctx, u, i);
                _lastActivations.Add(new AbilityActivation(ability.Id, i));
            }
        }

        /// <summary>Mua quân shop đặt vào ô trống, hoặc gộp vào quân cùng loại trên ô đó (+1/+1, +1 exp).</summary>
        public ShopResult Buy(int shopIndex, int boardIndex)
        {
            BeginAction();
            var check = CheckBuy(shopIndex, boardIndex);
            if (check != ShopResult.Ok) return check;

            var def = State.Shop[shopIndex];
            var existing = State.Board[boardIndex];
            State.Gold -= Economy.UnitCost;
            State.Shop[shopIndex] = null;
            State.ShopFrozen[shopIndex] = false;

            UnitInstance unit;
            if (existing != null)
            {
                unit = existing;
                unit.AddBuff(1, 1);
                unit.Copies++;
                if (unit.AddExp(1)) LastLevelUpIndex = boardIndex;
            }
            else
            {
                unit = new UnitInstance(def);
                State.Board[boardIndex] = unit;
            }

            var ability = Abilities != null ? Abilities.Get(def.AbilityId) : null;
            if (ability != null && ability.Trigger == AbilityTrigger.OnBuy)
            {
                ability.OnBuy(new ShopContext(State, Random), unit, boardIndex);
                _lastActivations.Add(new AbilityActivation(ability.Id, boardIndex));
            }
            return ShopResult.Ok;
        }

        /// <summary>Kiểm tra Buy có hợp lệ không mà không thay đổi trạng thái.</summary>
        public ShopResult CheckBuy(int shopIndex, int boardIndex)
        {
            if (!PlayerState.IsValidShopIndex(shopIndex) || !PlayerState.IsValidBoardIndex(boardIndex)) return ShopResult.InvalidIndex;
            var def = State.Shop[shopIndex];
            if (def == null) return ShopResult.ShopSlotEmpty;
            var existing = State.Board[boardIndex];
            if (existing != null)
            {
                if (existing.Def.Id != def.Id) return ShopResult.BoardSlotOccupied;
                if (existing.IsMaxLevel) return ShopResult.MaxLevel;
            }
            if (State.Gold < Economy.UnitCost) return ShopResult.NotEnoughGold;
            return ShopResult.Ok;
        }

        /// <summary>
        /// Gộp quân ở ô from vào quân cùng loại ở ô to: chỉ số = max mỗi bên +1, exp = tổng +1. Ô from trống sau đó.
        /// </summary>
        public ShopResult Merge(int from, int to)
        {
            BeginAction();
            if (!PlayerState.IsValidBoardIndex(from) || !PlayerState.IsValidBoardIndex(to)) return ShopResult.InvalidIndex;
            if (from == to) return ShopResult.SameSlot;
            var a = State.Board[from];
            var b = State.Board[to];
            if (a == null || b == null) return ShopResult.BoardSlotEmpty;
            if (a.Def.Id != b.Def.Id) return ShopResult.NotSameUnit;
            if (a.IsMaxLevel || b.IsMaxLevel) return ShopResult.MaxLevel;

            int atk = (a.Attack > b.Attack ? a.Attack : b.Attack) + 1;
            int hp = (a.Health > b.Health ? a.Health : b.Health) + 1;
            var merged = new UnitInstance(b.Def, atk, hp, b.Exp + a.Exp + 1) { Copies = a.Copies + b.Copies };
            if (merged.Level > b.Level) LastLevelUpIndex = to;
            State.Board[to] = merged;
            State.Board[from] = null;
            return ShopResult.Ok;
        }

        /// <summary>Kéo quân từ ô from sang ô to: gộp nếu cùng loại và gộp được, ngược lại đổi chỗ.</summary>
        public ShopResult MoveOrMerge(int from, int to)
        {
            if (PlayerState.IsValidBoardIndex(from) && PlayerState.IsValidBoardIndex(to) && from != to)
            {
                var a = State.Board[from];
                var b = State.Board[to];
                if (a != null && b != null && a.Def.Id == b.Def.Id && !a.IsMaxLevel && !b.IsMaxLevel)
                    return Merge(from, to);
            }
            return Swap(from, to);
        }

        /// <summary>Mua đồ ăn ở ô foodIndex cho con ở boardIndex ăn.</summary>
        public ShopResult BuyFood(int foodIndex, int boardIndex)
        {
            BeginAction();
            if (!PlayerState.IsValidFoodIndex(foodIndex) || !PlayerState.IsValidBoardIndex(boardIndex)) return ShopResult.InvalidIndex;
            var food = State.FoodShop[foodIndex];
            if (food == null) return ShopResult.ShopSlotEmpty;
            var target = State.Board[boardIndex];
            if (target == null) return ShopResult.BoardSlotEmpty;
            if (State.Gold < Economy.FoodCost) return ShopResult.NotEnoughGold;

            State.Gold -= Economy.FoodCost;
            State.FoodShop[foodIndex] = null;
            State.FoodFrozen[foodIndex] = false;
            if (FoodCatalog.Apply(food, State, target, Random)) LastLevelUpIndex = boardIndex;
            return ShopResult.Ok;
        }

        /// <summary>Bật/tắt đóng băng ô đồ ăn.</summary>
        public ShopResult ToggleFoodFreeze(int foodIndex)
        {
            BeginAction();
            if (!PlayerState.IsValidFoodIndex(foodIndex)) return ShopResult.InvalidIndex;
            if (State.FoodShop[foodIndex] == null) return ShopResult.ShopSlotEmpty;
            State.FoodFrozen[foodIndex] = !State.FoodFrozen[foodIndex];
            return ShopResult.Ok;
        }

        /// <summary>Bật/tắt đóng băng ô shop.</summary>
        public ShopResult ToggleFreeze(int shopIndex)
        {
            BeginAction();
            if (!PlayerState.IsValidShopIndex(shopIndex)) return ShopResult.InvalidIndex;
            if (State.Shop[shopIndex] == null) return ShopResult.ShopSlotEmpty;
            State.ShopFrozen[shopIndex] = !State.ShopFrozen[shopIndex];
            return ShopResult.Ok;
        }

        public ShopResult Sell(int boardIndex)
        {
            BeginAction();
            if (!PlayerState.IsValidBoardIndex(boardIndex)) return ShopResult.InvalidIndex;
            var unit = State.Board[boardIndex];
            if (unit == null) return ShopResult.BoardSlotEmpty;

            State.Board[boardIndex] = null;
            State.Gold += Economy.SellValue;
            SharedPool?.Return(unit.Def, SharedUnitPool.CopiesIn(unit));

            var ability = Abilities != null ? Abilities.Get(unit.Def.AbilityId) : null;
            if (ability != null && ability.Trigger == AbilityTrigger.OnSell)
            {
                ability.OnSell(new ShopContext(State, Random), unit, boardIndex);
                _lastActivations.Add(new AbilityActivation(ability.Id, boardIndex));
            }
            return ShopResult.Ok;
        }

        public ShopResult Reroll()
        {
            BeginAction();
            if (State.Gold < Economy.RerollCost) return ShopResult.NotEnoughGold;
            State.Gold -= Economy.RerollCost;
            RollShop();
            return ShopResult.Ok;
        }

        /// <summary>Đổi chỗ hai ô bàn cờ; một trong hai ô được phép trống (= di chuyển).</summary>
        public ShopResult Swap(int a, int b)
        {
            BeginAction();
            if (!PlayerState.IsValidBoardIndex(a) || !PlayerState.IsValidBoardIndex(b)) return ShopResult.InvalidIndex;
            if (a == b) return ShopResult.SameSlot;
            if (State.Board[a] == null && State.Board[b] == null) return ShopResult.BoardSlotEmpty;
            var tmp = State.Board[a];
            State.Board[a] = State.Board[b];
            State.Board[b] = tmp;
            return ShopResult.Ok;
        }

        /// <summary>Lấp đầy ô pet + ô đồ ăn đang mở theo vòng, giữ ô đóng băng. Không tốn vàng.</summary>
        public void RollShop()
        {
            int maxTier = GameRules.MaxTierForRound(State.Round);
            var candidates = Candidates(Pool, maxTier);
            int petSlots = GameRules.PetSlotsForRound(State.Round);
            for (int i = 0; i < GameRules.ShopSize; i++)
            {
                if (State.ShopFrozen[i] && State.Shop[i] != null) continue;
                State.ShopFrozen[i] = false;
                if (SharedPool != null)
                {
                    SharedPool.Return(State.Shop[i]);
                    State.Shop[i] = i < petSlots ? SharedPool.Draw(maxTier, Random) : null;
                }
                else State.Shop[i] = i < petSlots && candidates.Count > 0 ? candidates[Random.Next(candidates.Count)] : null;
            }

            var foods = new List<FoodDef>();
            if (FoodPool != null)
                foreach (var f in FoodPool)
                    if (f != null && f.Tier <= maxTier) foods.Add(f);
            int foodSlots = GameRules.FoodSlotsForRound(State.Round);
            for (int i = 0; i < GameRules.FoodShopSize; i++)
            {
                if (State.FoodFrozen[i] && State.FoodShop[i] != null) continue;
                State.FoodFrozen[i] = false;
                State.FoodShop[i] = i < foodSlots && foods.Count > 0 ? foods[Random.Next(foods.Count)] : null;
            }
        }

        /// <summary>Trả mọi quân trên bàn + trong shop về kho chung (khi người chơi bị loại).</summary>
        public void ReturnAllToPool()
        {
            if (SharedPool == null) return;
            for (int i = 0; i < GameRules.BoardSize; i++)
            {
                SharedPool.Return(State.Board[i]?.Def, SharedUnitPool.CopiesIn(State.Board[i]));
                State.Board[i] = null;
            }
            for (int i = 0; i < GameRules.ShopSize; i++)
            {
                SharedPool.Return(State.Shop[i]);
                State.Shop[i] = null;
            }
        }

        private void BeginAction()
        {
            _lastActivations.Clear();
            LastLevelUpIndex = -1;
        }

        public static List<UnitDef> Candidates(IReadOnlyList<UnitDef> pool, int maxTier)
        {
            var list = new List<UnitDef>();
            if (pool == null) return list;
            foreach (var d in pool)
                if (d != null && d.Tier >= 1 && d.Tier <= maxTier) list.Add(d);
            return list;
        }
    }
}
