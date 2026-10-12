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
    public sealed class ShopLogic
    {
        private readonly List<AbilityActivation> _lastActivations = new List<AbilityActivation>();

        public PlayerState State { get; }
        public IReadOnlyList<UnitDef> Pool { get; }
        public IRandom Random { get; }
        public AbilityRegistry Abilities { get; }

        /// <summary>Kỹ năng đã kích hoạt trong lần gọi Buy/Sell gần nhất.</summary>
        public IReadOnlyList<AbilityActivation> LastActivations => _lastActivations;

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
            State.Round++;
            State.Gold = GameRules.GoldPerRound;
            RollShop();
        }

        public ShopResult Buy(int shopIndex, int boardIndex)
        {
            _lastActivations.Clear();
            if (!PlayerState.IsValidShopIndex(shopIndex) || !PlayerState.IsValidBoardIndex(boardIndex)) return ShopResult.InvalidIndex;
            var def = State.Shop[shopIndex];
            if (def == null) return ShopResult.ShopSlotEmpty;
            if (State.Board[boardIndex] != null) return ShopResult.BoardSlotOccupied;
            if (State.Gold < GameRules.UnitCost) return ShopResult.NotEnoughGold;

            State.Gold -= GameRules.UnitCost;
            State.Shop[shopIndex] = null;
            var unit = new UnitInstance(def);
            State.Board[boardIndex] = unit;

            var ability = Abilities != null ? Abilities.Get(def.AbilityId) : null;
            if (ability != null && ability.Trigger == AbilityTrigger.OnBuy)
            {
                ability.OnBuy(new ShopContext(State, Random), unit, boardIndex);
                _lastActivations.Add(new AbilityActivation(ability.Id, boardIndex));
            }
            return ShopResult.Ok;
        }

        public ShopResult Sell(int boardIndex)
        {
            _lastActivations.Clear();
            if (!PlayerState.IsValidBoardIndex(boardIndex)) return ShopResult.InvalidIndex;
            var unit = State.Board[boardIndex];
            if (unit == null) return ShopResult.BoardSlotEmpty;

            State.Board[boardIndex] = null;
            State.Gold += GameRules.SellValue;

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
            _lastActivations.Clear();
            if (State.Gold < GameRules.RerollCost) return ShopResult.NotEnoughGold;
            State.Gold -= GameRules.RerollCost;
            RollShop();
            return ShopResult.Ok;
        }

        /// <summary>Đổi chỗ hai ô bàn cờ; một trong hai ô được phép trống (= di chuyển).</summary>
        public ShopResult Swap(int a, int b)
        {
            _lastActivations.Clear();
            if (!PlayerState.IsValidBoardIndex(a) || !PlayerState.IsValidBoardIndex(b)) return ShopResult.InvalidIndex;
            if (a == b) return ShopResult.SameSlot;
            if (State.Board[a] == null && State.Board[b] == null) return ShopResult.BoardSlotEmpty;
            var tmp = State.Board[a];
            State.Board[a] = State.Board[b];
            State.Board[b] = tmp;
            return ShopResult.Ok;
        }

        /// <summary>Lấp đầy shop bằng đơn vị ngẫu nhiên có tier phù hợp vòng hiện tại. Không tốn vàng.</summary>
        public void RollShop()
        {
            var candidates = Candidates(Pool, GameRules.MaxTierForRound(State.Round));
            for (int i = 0; i < GameRules.ShopSize; i++)
                State.Shop[i] = candidates.Count > 0 ? candidates[Random.Next(candidates.Count)] : null;
        }

        public static List<UnitDef> Candidates(IReadOnlyList<UnitDef> pool, int maxTier)
        {
            var list = new List<UnitDef>();
            if (pool == null) return list;
            foreach (var d in pool)
                if (d != null && d.Tier <= maxTier) list.Add(d);
            return list;
        }
    }
}
