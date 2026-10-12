using System.Collections.Generic;

namespace Game.Logic
{
    /// <summary>
    /// Bot "đánh thử": mỗi bước thử mọi thao tác hợp lệ (mua, gộp, thay quân, cho ăn) trên bản sao bằng chính ShopLogic,
    /// chạy OnEndTurn, rồi đánh với vài đội bóng cùng vòng; làm thao tác tăng điểm nhiều nhất. Không có thao tác nào
    /// tốt hơn thì reroll (có giới hạn) hoặc dừng; cuối cùng thử đổi chỗ để tìm thứ tự xếp tốt nhất.
    /// Vì chấm bằng trận thật nên tự hiểu mọi kỹ năng, không cần luật riêng. Không có bóng thì chơi như BotPlayer.
    /// </summary>
    public sealed class SearchAgent : IAgent
    {
        private enum Kind { Buy, Sell, Replace, Merge, Food, Swap }

        private readonly struct Move
        {
            public readonly Kind Kind;
            public readonly int A;
            public readonly int B;

            public Move(Kind kind, int a, int b)
            {
                Kind = kind;
                A = a;
                B = b;
            }

            public ShopResult Apply(ShopLogic shop)
            {
                switch (Kind)
                {
                    case Kind.Buy: return shop.Buy(A, B);
                    case Kind.Sell: return shop.Sell(A);
                    case Kind.Replace:
                        var r = shop.Sell(B);
                        return r != ShopResult.Ok ? r : shop.Buy(A, B);
                    case Kind.Merge: return shop.Merge(A, B);
                    case Kind.Food: return shop.BuyFood(A, B);
                    default: return shop.Swap(A, B);
                }
            }
        }

        private readonly GhostPool _ghosts;
        private List<UnitInstance[]> _sample;
        private int _evalSeed;
        private ShopLogic _shop;

        /// <summary>Số đội bóng đánh thử cho mỗi phương án (nhiều = chính xác hơn, chậm hơn).</summary>
        public int Samples { get; set; } = 16;
        public int MaxRerollsPerTurn { get; set; } = 3;
        public int MaxSteps { get; set; } = 15;

        public SearchAgent(GhostPool ghosts)
        {
            _ghosts = ghosts;
        }

        public void Act(ShopLogic shop)
        {
            _shop = shop;
            _sample = _ghosts?.Sample(shop.State.Round, Samples, shop.Random);
            if (_sample == null || _sample.Count == 0)
            {
                new BotPlayer(shop).Act(shop);
                return;
            }
            _evalSeed = shop.Random.Next(int.MaxValue);

            int rerolls = 0;
            double current = Evaluate(null);
            for (int step = 0; step < MaxSteps; step++)
            {
                var best = BestMove(current, out double bestScore, swapsOnly: false);
                if (best.HasValue && best.Value.Apply(shop) == ShopResult.Ok)
                {
                    current = Evaluate(null);
                    continue;
                }
                var eco = shop.Economy;
                if (rerolls < MaxRerollsPerTurn && shop.State.Gold >= eco.UnitCost + eco.RerollCost && shop.Reroll() == ShopResult.Ok)
                {
                    rerolls++;
                    continue;
                }
                break;
            }

            // Xếp lại: đổi chỗ từng cặp chừng nào còn cải thiện.
            for (int i = 0; i < 6; i++)
            {
                var swap = BestMove(current, out double s, swapsOnly: true);
                if (!swap.HasValue || swap.Value.Apply(shop) != ShopResult.Ok) break;
                current = s;
            }
        }

        private Move? BestMove(double current, out double bestScore, bool swapsOnly)
        {
            Move? best = null;
            bestScore = current + 1e-6;
            foreach (var m in Moves(swapsOnly))
            {
                double s = Evaluate(m);
                if (double.IsNaN(s) || s <= bestScore) continue;
                bestScore = s;
                best = m;
            }
            return best;
        }

        private IEnumerable<Move> Moves(bool swapsOnly)
        {
            var st = _shop.State;
            if (swapsOnly)
            {
                for (int a = 0; a < GameRules.BoardSize; a++)
                    for (int b = a + 1; b < GameRules.BoardSize; b++)
                        if (st.Board[a] != null || st.Board[b] != null) yield return new Move(Kind.Swap, a, b);
                yield break;
            }

            int empty = -1;
            for (int b = 0; b < GameRules.BoardSize; b++)
                if (st.Board[b] == null) { empty = b; break; }

            for (int s = 0; s < GameRules.ShopSize; s++)
            {
                var d = st.Shop[s];
                if (d == null) continue;
                if (empty >= 0) yield return new Move(Kind.Buy, s, empty);
                for (int b = 0; b < GameRules.BoardSize; b++)
                {
                    var u = st.Board[b];
                    if (u == null) continue;
                    if (u.Def.Id == d.Id) yield return new Move(Kind.Buy, s, b);
                    else if (empty < 0) yield return new Move(Kind.Replace, s, b);
                }
            }

            for (int a = 0; a < GameRules.BoardSize; a++)
                for (int b = 0; b < GameRules.BoardSize; b++)
                    if (a != b && st.Board[a] != null && st.Board[b] != null && st.Board[a].Def.Id == st.Board[b].Def.Id)
                        yield return new Move(Kind.Merge, a, b);

            for (int f = 0; f < GameRules.FoodShopSize; f++)
                if (st.FoodShop[f] != null)
                    for (int b = 0; b < GameRules.BoardSize; b++)
                        if (st.Board[b] != null) yield return new Move(Kind.Food, f, b);

            // Bán đơn thuần chỉ có lợi với kỹ năng khi bán (vàng, buff đồng đội).
            for (int b = 0; b < GameRules.BoardSize; b++)
            {
                var u = st.Board[b];
                if (u == null) continue;
                var ability = _shop.Abilities?.Get(u.Def.AbilityId);
                if (ability != null && ability.Trigger == AbilityTrigger.OnSell) yield return new Move(Kind.Sell, b, 0);
            }
        }

        /// <summary>Điểm của trạng thái sau thao tác m (null = hiện tại). NaN nếu thao tác không hợp lệ.</summary>
        private double Evaluate(Move? m)
        {
            var src = _shop.State;
            var clone = new PlayerState { Gold = src.Gold, Hp = src.Hp, Round = src.Round, Wins = src.Wins };
            for (int i = 0; i < GameRules.BoardSize; i++) clone.Board[i] = src.Board[i]?.Clone();
            for (int i = 0; i < GameRules.ShopSize; i++) clone.Shop[i] = src.Shop[i];
            for (int i = 0; i < GameRules.FoodShopSize; i++) clone.FoodShop[i] = src.FoodShop[i];

            var preview = new ShopLogic(clone, _shop.Pool, new SeededRandom(_evalSeed), _shop.Abilities) { Economy = _shop.Economy };
            if (m.HasValue && m.Value.Apply(preview) != ShopResult.Ok) return double.NaN;
            preview.EndTurn();
            return Score(clone.Board);
        }

        /// <summary>Thắng = 1, hoà = 0.5, cộng phần nhỏ theo tỉ lệ địch bị hạ (để phân biệt các trận thua).</summary>
        private double Score(UnitInstance[] board)
        {
            double total = 0;
            for (int i = 0; i < _sample.Count; i++)
            {
                var ghost = _sample[i];
                var r = BattleSimulator.Run(board, ghost, new SeededRandom(_evalSeed + i), _shop.Abilities);
                if (r.Winner == BattleOutcome.SideAWins) total += 1;
                else if (r.Winner == BattleOutcome.Draw) total += 0.5;
                int enemies = r.StartB.Count, killed = 0;
                foreach (var e in r.Events)
                    if (e.Type == BattleEventType.Die && e.TargetId >= 100) killed++;
                if (enemies > 0) total += 0.2 * (killed > enemies ? 1.0 : (double)killed / enemies);
            }
            int stats = 0;
            foreach (var u in board) if (u != null) stats += u.Attack + u.Health;
            return total / _sample.Count + stats * 1e-4;
        }
    }
}
