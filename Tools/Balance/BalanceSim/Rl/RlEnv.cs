using Game.Logic;

namespace Game.Balance.Rl;

/// <summary>
/// Mã hoá quan sát + không gian hành động cho RL – dùng chung cho môi trường huấn luyện (RlEnv) và lúc chơi (RlAgent),
/// nên mô hình ONNX luôn thấy đúng thứ nó được huấn luyện. Chỉ dùng trạng thái của chính người chơi (IAgent chỉ có shop).
/// </summary>
public sealed class RlSpec
{
    public const int MaxActionsPerTurn = 25;
    public const int MaxRerollsPerTurn = 5;

    // Hành động: [Buy s→b 25][Food f→b 10][Sell b 5][Move a→b 25][Freeze s 5][FreezeFood f 2][Reroll 1][End 1]
    public const int BuyBase = 0;
    public static readonly int FoodBase = BuyBase + GameRules.ShopSize * GameRules.BoardSize;
    public static readonly int SellBase = FoodBase + GameRules.FoodShopSize * GameRules.BoardSize;
    public static readonly int MoveBase = SellBase + GameRules.BoardSize;
    public static readonly int FreezeBase = MoveBase + GameRules.BoardSize * GameRules.BoardSize;
    public static readonly int FreezeFoodBase = FreezeBase + GameRules.ShopSize;
    public static readonly int RerollAction = FreezeFoodBase + GameRules.FoodShopSize;
    public static readonly int EndAction = RerollAction + 1;
    public static readonly int ActionCount = EndAction + 1;

    private static readonly string[] Tokens = { SummonDefs.ToadBaby.Id, SummonDefs.PhoenixChick.Id };

    public IReadOnlyList<string> UnitIds { get; }
    private readonly Dictionary<string, int> _unit = new();
    private readonly Dictionary<string, int> _food = new();
    public int ObsDim { get; }

    /// <summary>Từ vựng quân = thứ tự trong config (+ 2 token triệu hồi). Đổi roster → phải huấn luyện lại.</summary>
    public RlSpec(IEnumerable<string> unitIds)
    {
        var ids = unitIds.Concat(Tokens).Distinct().ToList();
        UnitIds = ids;
        for (int i = 0; i < ids.Count; i++) _unit[ids[i]] = i;
        for (int i = 0; i < FoodCatalog.All.Count; i++) _food[FoodCatalog.All[i].Id] = i;
        ObsDim = GameRules.BoardSize * (ids.Count + 5) + GameRules.ShopSize * (ids.Count + 4)
                 + GameRules.FoodShopSize * (_food.Count + 1) + 8;
    }

    public float[] Observe(ShopLogic shop, TurnCounters t)
    {
        var o = new float[ObsDim];
        var s = shop.State;
        int k = 0, v = UnitIds.Count;
        foreach (var u in s.Board)
        {
            if (u != null)
            {
                if (_unit.TryGetValue(u.Def.Id, out int i)) o[k + i] = 1;
                o[k + v] = u.Attack / 20f;
                o[k + v + 1] = u.Health / 20f;
                o[k + v + 2] = u.Level / 3f;
                o[k + v + 3] = u.Exp / 5f;
                o[k + v + 4] = u.Def.Tier / 6f;
            }
            k += v + 5;
        }
        for (int j = 0; j < GameRules.ShopSize; j++)
        {
            var d = s.Shop[j];
            if (d != null)
            {
                if (_unit.TryGetValue(d.Id, out int i)) o[k + i] = 1;
                o[k + v] = s.ShopFrozen[j] ? 1 : 0;
                o[k + v + 1] = d.Tier / 6f;
                o[k + v + 2] = d.Attack / 10f;
                o[k + v + 3] = d.Health / 10f;
            }
            k += v + 4;
        }
        for (int j = 0; j < GameRules.FoodShopSize; j++)
        {
            var f = s.FoodShop[j];
            if (f != null && _food.TryGetValue(f.Id, out int i))
            {
                o[k + i] = 1;
                o[k + _food.Count] = s.FoodFrozen[j] ? 1 : 0;
            }
            k += _food.Count + 1;
        }
        o[k++] = s.Gold / 10f;
        o[k++] = s.Hp / 10f;
        o[k++] = s.Round / 25f;
        o[k++] = s.Wins / 10f;
        o[k++] = s.UnitCount / 5f;
        o[k++] = t.Actions / (float)MaxActionsPerTurn;
        o[k++] = t.Rerolls / (float)MaxRerollsPerTurn;
        o[k] = shop.Economy.RerollCost <= s.Gold ? 1 : 0;
        return o;
    }

    /// <summary>Hành động hợp lệ theo luật + giới hạn mỗi lượt (chống vòng lặp đóng băng/reroll vô hạn).</summary>
    public bool[] Mask(ShopLogic shop, TurnCounters t)
    {
        var m = new bool[ActionCount];
        m[EndAction] = true;
        if (t.Actions >= MaxActionsPerTurn) return m;
        var s = shop.State;
        var eco = shop.Economy;
        for (int a = 0; a < GameRules.ShopSize; a++)
            for (int b = 0; b < GameRules.BoardSize; b++)
                m[BuyBase + a * GameRules.BoardSize + b] = shop.CheckBuy(a, b) == ShopResult.Ok;
        for (int f = 0; f < GameRules.FoodShopSize; f++)
            for (int b = 0; b < GameRules.BoardSize; b++)
                m[FoodBase + f * GameRules.BoardSize + b] = s.FoodShop[f] != null && s.Board[b] != null && s.Gold >= eco.FoodCost;
        for (int b = 0; b < GameRules.BoardSize; b++) m[SellBase + b] = s.Board[b] != null;
        for (int a = 0; a < GameRules.BoardSize; a++)
            for (int b = 0; b < GameRules.BoardSize; b++)
                m[MoveBase + a * GameRules.BoardSize + b] = a != b && s.Board[a] != null;
        for (int a = 0; a < GameRules.ShopSize; a++) m[FreezeBase + a] = s.Shop[a] != null && !t.Toggled.Contains(a);
        for (int f = 0; f < GameRules.FoodShopSize; f++) m[FreezeFoodBase + f] = s.FoodShop[f] != null && !t.Toggled.Contains(100 + f);
        m[RerollAction] = s.Gold >= eco.RerollCost && t.Rerolls < MaxRerollsPerTurn;
        return m;
    }

    /// <summary>Áp hành động (không gồm End). Trả kết quả của ShopLogic.</summary>
    public ShopResult Apply(ShopLogic shop, int action, TurnCounters t)
    {
        t.Actions++;
        int B = GameRules.BoardSize;
        if (action < FoodBase) return shop.Buy((action - BuyBase) / B, (action - BuyBase) % B);
        if (action < SellBase) return shop.BuyFood((action - FoodBase) / B, (action - FoodBase) % B);
        if (action < MoveBase) return shop.Sell(action - SellBase);
        if (action < FreezeBase) return shop.MoveOrMerge((action - MoveBase) / B, (action - MoveBase) % B);
        if (action < FreezeFoodBase)
        {
            t.Toggled.Add(action - FreezeBase);
            return shop.ToggleFreeze(action - FreezeBase);
        }
        if (action < RerollAction)
        {
            t.Toggled.Add(100 + action - FreezeFoodBase);
            return shop.ToggleFoodFreeze(action - FreezeFoodBase);
        }
        if (action == RerollAction)
        {
            t.Rerolls++;
            return shop.Reroll();
        }
        return ShopResult.Ok;
    }
}

public sealed class TurnCounters
{
    public int Actions;
    public int Rerolls;
    public readonly HashSet<int> Toggled = new();

    public void Reset()
    {
        Actions = 0;
        Rerolls = 0;
        Toggled.Clear();
    }
}

/// <summary>
/// Một ván Match 4 người: ghế RL do Python điều khiển từng thao tác, 3 ghế còn lại là agent của BalanceSim
/// (heuristic, random, rl:&lt;onnx&gt; để tự đấu với checkpoint cũ...). Ghế RL xáo ngẫu nhiên.
/// Thưởng: +0.05 mỗi trận thắng, −0.05 mỗi trận thua; cuối ván theo hạng {1: +1, 2: +0.35, 3: −0.35, 4: −1}.
/// </summary>
public sealed class RlEnv
{
    private static readonly double[] PlacementReward = { 0, 1.0, 0.35, -0.35, -1.0 };

    private readonly BalanceConfig _cfg;
    private readonly List<UnitDef> _defs;
    private readonly RlSpec _spec;
    private readonly TurnCounters _turn = new();
    private Match _match;
    private MatchPlayer _me;

    public RlEnv(BalanceConfig cfg, RlSpec spec)
    {
        _cfg = cfg;
        _defs = cfg.BuildDefs();
        _spec = spec;
    }

    public int Placement => _me?.Placement ?? 0;
    public int Round => _match?.Round ?? 0;

    public (float[] obs, bool[] mask) Reset(int seed, IReadOnlyList<string> opponents)
    {
        _match = new Match(_defs, new SeededRandom(seed), _cfg.BuildAbilities()) { Economy = _cfg.BuildEconomy() };
        var rng = new SeededRandom(seed ^ 0x5bd1e995);
        int mySeat = rng.Next(Match.MaxPlayers);
        int o = 0;
        for (int seat = 0; seat < Match.MaxPlayers; seat++)
        {
            if (seat == mySeat)
            {
                _me = _match.AddPlayer("rl", "RL", false);
                _me.Agent = null;
                continue;
            }
            var p = _match.AddPlayer("p" + seat, "P" + seat, true);
            p.Agent = AgentFactory.Create(opponents.Count == 0 ? "heuristic" : opponents[o++ % opponents.Count], p, null);
        }
        _match.Start();
        _turn.Reset();
        return (_spec.Observe(_me.Shop, _turn), _spec.Mask(_me.Shop, _turn));
    }

    public (float[] obs, bool[] mask, double reward, bool done) Step(int action)
    {
        double reward = 0;
        bool done = false;
        if (action != RlSpec.EndAction)
        {
            var mask = _spec.Mask(_me.Shop, _turn);
            if (action < 0 || action >= RlSpec.ActionCount || !mask[action]) reward -= 0.01; // không hợp lệ (không nên xảy ra khi có mask)
            else _spec.Apply(_me.Shop, action, _turn);
        }
        else
        {
            var battles = _match.ResolveRound();
            foreach (var b in battles)
            {
                bool mineA = b.PlayerAId == _me.Id, mineB = b.PlayerBId == _me.Id && !b.BIsGhost;
                if (!mineA && !mineB) continue;
                var w = b.Result.Winner;
                if (w == BattleOutcome.Draw) continue;
                bool won = (w == BattleOutcome.SideAWins) == mineA;
                reward += won ? 0.05 : -0.05;
            }
            bool more = _match.NextRound();
            if (_me.Eliminated || !more)
            {
                // Bị loại sớm: chạy nốt ván bằng bot để biết hạng chính xác (hạng đã gán lúc bị loại).
                while (_me.Placement == 0 && _match.Phase != MatchPhase.Finished)
                {
                    _match.ResolveRound();
                    if (!_match.NextRound()) break;
                }
                reward += PlacementReward[Math.Clamp(_me.Placement, 1, 4)];
                done = true;
            }
            _turn.Reset();
        }
        return (_spec.Observe(_me.Shop, _turn), _spec.Mask(_me.Shop, _turn), reward, done);
    }
}
