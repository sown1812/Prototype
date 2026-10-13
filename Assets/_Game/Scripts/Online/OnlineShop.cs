using System;
using System.Collections.Generic;
using Game.Logic;
using Game.Net;

namespace Game.Online
{
    /// <summary>
    /// IShopActions cho chế độ online: áp thao tác lên bản sao cục bộ ngay (phản hồi tức thì), gửi lên server,
    /// rồi ghi đè bằng trạng thái server trả về (server là nguồn sự thật).
    /// </summary>
    public sealed class OnlineShop : IShopActions
    {
        private readonly IDictionary<string, UnitDef> _defs;
        private readonly Action<NetMessage> _send;
        private readonly ShopLogic _local;
        private readonly List<AbilityActivation> _activations = new List<AbilityActivation>();
        private int _pending;

        public PlayerState State { get; } = new PlayerState();
        public IReadOnlyList<AbilityActivation> LastActivations => _activations;
        public int LastLevelUpIndex { get; private set; } = -1;
        /// <summary>Kinh tế của phòng (giá mua/bán/reroll...) – OnlineSession đặt theo bản cân bằng server gửi.</summary>
        public Economy Economy
        {
            get => _local.Economy;
            set => _local.Economy = value ?? new Economy();
        }

        /// <summary>Số thao tác đã gửi nhưng chưa có phản hồi.</summary>
        public int Pending => _pending;

        public OnlineShop(IDictionary<string, UnitDef> defs, AbilityRegistry abilities, Action<NetMessage> send)
        {
            _defs = defs;
            _send = send;
            // Shop cục bộ chỉ để dự đoán / kiểm tra hợp lệ – pool rỗng nên không tự sinh quân.
            _local = new ShopLogic(State, new List<UnitDef>(), new SeededRandom(1), abilities);
        }

        public ShopResult CheckBuy(int shopIndex, int boardIndex) => _local.CheckBuy(shopIndex, boardIndex);

        public ShopResult Buy(int shopIndex, int boardIndex) => Predict(_local.Buy(shopIndex, boardIndex), MsgType.Buy, shopIndex, boardIndex);
        public ShopResult BuyFood(int foodIndex, int boardIndex) => Predict(_local.BuyFood(foodIndex, boardIndex), MsgType.BuyFood, foodIndex, boardIndex);
        public ShopResult Sell(int boardIndex) => Predict(_local.Sell(boardIndex), MsgType.Sell, boardIndex);
        public ShopResult MoveOrMerge(int from, int to) => Predict(_local.MoveOrMerge(from, to), MsgType.Move, from, to);
        public ShopResult Swap(int a, int b) => MoveOrMerge(a, b);
        public ShopResult Merge(int from, int to) => MoveOrMerge(from, to);
        public ShopResult ToggleFreeze(int shopIndex) => Predict(_local.ToggleFreeze(shopIndex), MsgType.Freeze, shopIndex);
        public ShopResult ToggleFoodFreeze(int foodIndex) => Predict(_local.ToggleFoodFreeze(foodIndex), MsgType.FreezeFood, foodIndex);

        /// <summary>Reroll: chỉ trừ vàng tại chỗ; quân mới do server rút từ kho chung.</summary>
        public ShopResult Reroll()
        {
            if (State.Gold < Economy.RerollCost) return ShopResult.NotEnoughGold;
            State.Gold -= Economy.RerollCost;
            return Predict(ShopResult.Ok, MsgType.Reroll);
        }

        private ShopResult Predict(ShopResult local, string type, int a = -1, int b = -1)
        {
            CopyLocalActivations();
            if (local != ShopResult.Ok) return local;
            _pending++;
            _send(NetMessage.Action(type, a, b));
            return local;
        }

        private void CopyLocalActivations()
        {
            _activations.Clear();
            _activations.AddRange(_local.LastActivations);
            LastLevelUpIndex = _local.LastLevelUpIndex;
        }

        /// <summary>
        /// Áp trạng thái server. Phản hồi của thao tác cũ (lastResult != "") bị bỏ qua khi còn thao tác mới hơn đang chờ,
        /// để màn hình không nháy về trạng thái cũ. Trả true nếu đã áp.
        /// </summary>
        public bool Apply(StateDto s)
        {
            if (!string.IsNullOrEmpty(s.lastResult))
            {
                if (_pending > 0) _pending--;
                if (_pending > 0) return false;
            }
            else _pending = 0;

            State.Gold = s.gold;
            State.Hp = s.hp;
            State.Wins = s.wins;
            State.Round = s.round;
            var board = UnitDto.ToBoard(s.board, _defs);
            for (int i = 0; i < GameRules.BoardSize; i++) State.Board[i] = board[i];
            for (int i = 0; i < GameRules.ShopSize; i++)
            {
                string id = s.shop != null && i < s.shop.Length ? s.shop[i] : "";
                State.Shop[i] = !string.IsNullOrEmpty(id) && _defs.TryGetValue(id, out var d) ? d : null;
                State.ShopFrozen[i] = s.shopFrozen != null && i < s.shopFrozen.Length && s.shopFrozen[i];
            }
            for (int i = 0; i < GameRules.FoodShopSize; i++)
            {
                string id = s.food != null && i < s.food.Length ? s.food[i] : "";
                State.FoodShop[i] = NetUtil.FoodById(id);
                State.FoodFrozen[i] = s.foodFrozen != null && i < s.foodFrozen.Length && s.foodFrozen[i];
            }
            _activations.Clear();
            if (s.activations != null)
                foreach (var a in s.activations) _activations.Add(new AbilityActivation(a.abilityId, a.boardIndex));
            LastLevelUpIndex = s.levelUpIndex;
            return true;
        }
    }
}
