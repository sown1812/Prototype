using System.Collections.Generic;

namespace Game.Logic
{
    /// <summary>
    /// Người chơi máy dùng đúng luật ShopLogic (như "bóng" người chơi trong SAP):
    /// gộp quân trùng, mua quân mạnh nhất, thay quân yếu khi đầy, cho ăn, reroll có giới hạn, xếp quân trâu lên đầu.
    /// </summary>
    public sealed class BotPlayer : IAgent
    {
        private readonly IReadOnlyList<UnitDef> _pool;
        private readonly IRandom _random;
        private readonly AbilityRegistry _abilities;

        /// <summary>Số lần reroll tối đa mỗi lượt (độ khó).</summary>
        public int MaxRerollsPerTurn { get; set; } = 2;

        public PlayerState State { get; private set; }
        public ShopLogic Shop { get; private set; }

        public BotPlayer(IReadOnlyList<UnitDef> pool, IRandom random, AbilityRegistry abilities = null)
        {
            _pool = pool ?? new List<UnitDef>();
            _random = random;
            _abilities = abilities;
        }

        /// <summary>Bot điều khiển shop có sẵn (vd trong Match online, dùng kho chung).</summary>
        public BotPlayer(ShopLogic shop)
        {
            Shop = shop;
            State = shop.State;
            _random = shop.Random;
            _abilities = shop.Abilities;
            _pool = shop.Pool;
        }

        public void StartGame(Economy economy = null)
        {
            State = new PlayerState();
            Shop = new ShopLogic(State, _pool, _random, _abilities) { Economy = economy ?? new Economy() };
            Shop.StartRound();
        }

        /// <summary>Chơi hết pha chuẩn bị rồi chạy OnEndTurn.</summary>
        public void PlayTurn()
        {
            Act(Shop);
            Shop.EndTurn();
        }

        /// <summary>Chơi pha chuẩn bị trên shop cho trước (gắn bot vào shop đó), không gọi EndTurn.</summary>
        public void Act(ShopLogic shop)
        {
            Shop = shop;
            State = shop.State;
            var eco = shop.Economy;
            int rerolls = 0;
            for (int guard = 0; guard < 40; guard++)
            {
                if (TryMerge() || TryBuyIntoEmpty() || TryUpgrade() || TryFeed()) continue;
                if (rerolls < MaxRerollsPerTurn && State.Gold >= eco.UnitCost + eco.RerollCost
                    && Shop.Reroll() == ShopResult.Ok)
                {
                    rerolls++;
                    continue;
                }
                break;
            }
            Arrange();
        }

        public void NextRound() => Shop.StartRound();

        /// <summary>Bản sao đội hình để đưa vào trận.</summary>
        public UnitInstance[] SnapshotBoard()
        {
            var board = new UnitInstance[GameRules.BoardSize];
            for (int i = 0; i < board.Length; i++) board[i] = State.Board[i]?.Clone();
            return board;
        }

        public static int Score(UnitDef def) => def.Attack + def.Health + def.Tier * 3 + (string.IsNullOrEmpty(def.AbilityId) ? 0 : 2);

        private static int Score(UnitInstance u) => u.Attack + u.Health + u.Def.Tier * 3 + u.Level * 4;

        private bool TryMerge()
        {
            for (int s = 0; s < GameRules.ShopSize; s++)
            {
                var d = State.Shop[s];
                if (d == null) continue;
                for (int b = 0; b < GameRules.BoardSize; b++)
                {
                    var u = State.Board[b];
                    if (u != null && u.Def.Id == d.Id && Shop.Buy(s, b) == ShopResult.Ok) return true;
                }
            }
            return false;
        }

        private int BestShopIndex()
        {
            int best = -1;
            for (int s = 0; s < GameRules.ShopSize; s++)
            {
                var d = State.Shop[s];
                if (d != null && (best < 0 || Score(d) > Score(State.Shop[best]))) best = s;
            }
            return best;
        }

        private bool TryBuyIntoEmpty()
        {
            int s = BestShopIndex();
            if (s < 0) return false;
            for (int b = 0; b < GameRules.BoardSize; b++)
                if (State.Board[b] == null) return Shop.Buy(s, b) == ShopResult.Ok;
            return false;
        }

        private bool TryUpgrade()
        {
            if (State.UnitCount < GameRules.BoardSize || State.Gold < Shop.Economy.UnitCost) return false;
            int s = BestShopIndex();
            if (s < 0) return false;
            int worst = -1;
            for (int b = 0; b < GameRules.BoardSize; b++)
                if (worst < 0 || Score(State.Board[b]) < Score(State.Board[worst])) worst = b;
            if (Score(State.Shop[s]) <= Score(State.Board[worst]) + 2) return false;
            return Shop.Sell(worst) == ShopResult.Ok && Shop.Buy(s, worst) == ShopResult.Ok;
        }

        private bool TryFeed()
        {
            if (State.Gold < Shop.Economy.FoodCost || State.UnitCount == 0) return false;
            for (int f = 0; f < GameRules.FoodShopSize; f++)
            {
                if (State.FoodShop[f] == null) continue;
                int target = -1;
                for (int b = 0; b < GameRules.BoardSize; b++)
                    if (State.Board[b] != null && (target < 0 || Score(State.Board[b]) > Score(State.Board[target]))) target = b;
                return Shop.BuyFood(f, target) == ShopResult.Ok;
            }
            return false;
        }

        /// <summary>Xếp quân nhiều máu nhất lên đầu (ô 0).</summary>
        private void Arrange()
        {
            var units = new List<UnitInstance>();
            foreach (var u in State.Board) if (u != null) units.Add(u);
            units.Sort((a, b) => b.Health.CompareTo(a.Health));
            for (int i = 0; i < GameRules.BoardSize; i++) State.Board[i] = i < units.Count ? units[i] : null;
        }
    }
}
