using System.Text.Json.Nodes;
using Game.Logic;
using Game.Logic.Tft;

namespace Game.Balance.Rl;

/// <summary>Tuỳ chọn một ván huấn luyện: cỡ đội mỗi bên, brain đối thủ, sao tối đa.</summary>
/// <summary>Real = lấy một cặp đội thật từ ván 8 bot (bỏ qua Size/MaxStar). Margin = trọng số thưởng theo sao còn sống cuối trận.</summary>
public sealed record CombatEpisode(int Size, string Opponent, int MaxStar, bool Real = false, float Margin = 0f)
{
    public static CombatEpisode From(JsonNode n) => new(
        n?["size"]?.GetValue<int>() ?? 8,
        n?["opponent"]?.GetValue<string>() ?? "rule",
        n?["maxStar"]?.GetValue<int>() ?? 2,
        n?["real"]?.GetValue<bool>() ?? false,
        n?["margin"]?.GetValue<float>() ?? 0f);
}

/// <summary>
/// Một môi trường giao tranh cho RL. Trận chạy trên luồng riêng bằng đúng <see cref="CombatSimulator"/>; phe học dùng
/// <see cref="Proxy"/> – mỗi lần engine hỏi một tướng của phe học, luồng trận dừng chờ hành động từ server.
/// Một bước RL = một quyết định của một tướng (chính sách dùng chung cho mọi tướng).
/// Thưởng: (phần máu địch mất − phần máu mình mất) giữa hai quyết định × <see cref="ShapingWeight"/>; cuối trận +1 thắng,
/// −1 thua, −0.5 hoà (hết giờ, cả hai thua).
/// </summary>
public sealed class CombatRlEnv
{
    public const float ShapingWeight = 0.5f;

    /// <summary>Cặp đội thật từ 400 ván 8 bot Normal (dựng một lần, chỉ đọc – engine không sửa setup).</summary>
    private static readonly Lazy<List<(CombatSetup X, CombatSetup Y)>> RealBoards =
        new(() => CombatEval.RealSet(400, 9001, 40000));

    private readonly SemaphoreSlim _toEnv = new(0), _toServer = new(0);
    private Thread _thread;
    private volatile bool _abort;
    private bool _finished;
    private bool _waiting;
    private CombatResult _result;
    private int _action;
    private int _learnSide;
    private double _prevPotential;
    private float _margin;
    private int _starsA, _starsB;
    private Proxy _proxy;
    private ICombatState _state;

    public float[] Obs { get; } = new float[CombatObs.ObsDim];
    public bool[] Mask { get; } = new bool[CombatObs.ActionCount];
    /// <summary>Hành động UtilityBrain (thầy) chọn ở cùng trạng thái, −1 nếu không biểu diễn được – dữ liệu học bắt chước.</summary>
    public int Teacher { get; private set; } = -1;

    private sealed class AbortCombat : Exception { }

    /// <summary>Brain của phe học: dừng luồng trận ở mỗi quyết định.</summary>
    private sealed class Proxy : IUnitBrain
    {
        private readonly CombatRlEnv _env;
        private readonly List<CombatUnit> _allies = new(), _enemies = new();
        private readonly Dictionary<int, int> _holdUntil = new();
        private readonly UtilityBrain _teacher = new();
        public Proxy(CombatRlEnv env) => _env = env;

        public UnitAction Decide(CombatUnit self, ICombatState state)
        {
            if (_holdUntil.TryGetValue(self.Uid, out int until) && state.NowMs < until) return UnitAction.Hold;
            CombatObs.Neighbours(self, state, _allies, _enemies);
            CombatObs.Observe(self, state, _allies, _enemies, _env.Obs);
            CombatObs.Mask(self, state, _enemies, _env.Mask);
            _env.Teacher = CombatObs.Encode(self, _enemies, _env.Mask, _teacher.Decide(self, state));
            _env._state = state;
            _env._toServer.Release();
            _env._toEnv.Wait();
            if (_env._abort) throw new AbortCombat();
            int a = _env._action;
            if (a < 0 || a >= CombatObs.ActionCount || !_env.Mask[a]) a = CombatObs.Hold;
            if (a == CombatObs.Hold) _holdUntil[self.Uid] = CombatObs.HoldUntil(self, state.NowMs);
            return CombatObs.ToAction(self, state, _enemies, a);
        }
    }

    /// <summary>Bắt đầu ván mới; trả về khi tướng đầu tiên của phe học cần quyết định.</summary>
    public void Reset(int seed, CombatEpisode ep)
    {
        Stop();
        var rng = new SeededRandom(seed);
        var uids = new UidSource();
        int star = Math.Max(1, ep.MaxStar);
        CombatSetup a, b;
        if (ep.Real)
        {
            var pool = RealBoards.Value;
            (a, b) = pool[rng.Next(pool.Count)];
        }
        else
        {
            a = CombatEval.RandomTeam(rng, ep.Size, 1 + rng.Next(star), uids);
            b = CombatEval.RandomTeam(rng, ep.Size, 1 + rng.Next(star), uids);
        }
        _learnSide = rng.Next(2);
        _margin = ep.Margin;
        _starsA = Stars(a);
        _starsB = Stars(b);
        _proxy = new Proxy(this);
        var opponent = MakeBrain(ep.Opponent);
        var brainA = _learnSide == 0 ? (IUnitBrain)_proxy : opponent;
        var brainB = _learnSide == 1 ? (IUnitBrain)_proxy : opponent;
        int combatSeed = rng.Next(int.MaxValue);
        _finished = false;
        _abort = false;
        _state = null;
        _prevPotential = 0;
        _thread = new Thread(() =>
        {
            try { _result = CombatSimulator.Run(a, b, brainA, brainB, new SeededRandom(combatSeed), false); }
            catch (AbortCombat) { return; }
            _finished = true;
            _toServer.Release();
        }) { IsBackground = true };
        _thread.Start();
        _toServer.Wait();
        _prevPotential = Potential();
        if (_finished)
        {
            // Phe học không kịp quyết định lần nào (hiếm): một bước giả "giữ", bước sau báo xong.
            Array.Clear(Obs);
            Array.Clear(Mask);
            Mask[CombatObs.Hold] = true;
            Teacher = CombatObs.Hold;
        }
    }

    /// <summary>Gửi hành động cho tướng đang chờ; luồng trận chạy tiếp tới quyết định kế tiếp hoặc hết trận.</summary>
    public void Send(int action)
    {
        _action = action;
        _waiting = !_finished;
        if (_waiting) _toEnv.Release();
    }

    /// <summary>Chờ luồng trận sau <see cref="Send"/>; trả về (thưởng, xong?, kết quả: 1 thắng / 0 hoà / −1 thua).</summary>
    public (float Reward, bool Done, int Outcome) Finish()
    {
        if (_waiting) _toServer.Wait();
        _waiting = false;
        // Trận đã xong thì trạng thái (_state) là trạng thái cuối: tướng chết tính 0 máu.
        double p = Potential();
        float r = (float)(ShapingWeight * (p - _prevPotential));
        _prevPotential = p;
        if (!_finished) return (r, false, 0);
        int w = _result.Winner;
        int outcome = w < 0 ? 0 : w == _learnSide ? 1 : -1;
        // Margin: sát thương lên người thua trong ván = mốc vòng + số sao bên thắng còn sống → thưởng thắng đậm / phạt thua đậm.
        float margin = 0;
        if (_margin > 0 && outcome != 0)
        {
            bool aWon = w == 0;
            int alive = aWon ? _result.SurvivorStarsA : _result.SurvivorStarsB, total = aWon ? _starsA : _starsB;
            margin = _margin * alive / Math.Max(1, total) * outcome;
        }
        return (r + (outcome == 1 ? 1f : outcome == 0 ? -0.5f : -1f) + margin, true, outcome);
    }

    private static int Stars(CombatSetup s)
    {
        int n = 0;
        foreach (var e in s.Entries) n += e.Champion?.Star ?? 1;
        return n;
    }

    /// <summary>Phần máu địch đã mất − phần máu mình đã mất (đọc lúc luồng trận đang dừng hoặc đã xong).</summary>
    private double Potential()
    {
        if (_state == null) return 0;
        long myHp = 0, myMax = 0, theirHp = 0, theirMax = 0;
        foreach (var u in _state.Units)
        {
            int hp = u.IsAlive ? u.Hp : 0;
            if (u.Side == _learnSide) { myHp += hp; myMax += u.MaxHp; }
            else { theirHp += hp; theirMax += u.MaxHp; }
        }
        return (1.0 - (double)theirHp / Math.Max(1, theirMax)) - (1.0 - (double)myHp / Math.Max(1, myMax));
    }

    private void Stop()
    {
        if (_thread == null) return;
        if (!_finished)
        {
            _abort = true;
            _toEnv.Release();
        }
        _thread.Join();
        _thread = null;
    }

    private static readonly Dictionary<string, RlPolicy> Policies = new();

    /// <summary>rule | utility | rl:&lt;đường dẫn .json&gt; (checkpoint cũ để tự đấu).</summary>
    public static IUnitBrain MakeBrain(string name)
    {
        if (name == "rule") return new RuleBrain();
        if (name == "utility") return new UtilityBrain();
        if (name.StartsWith("rl:"))
        {
            string path = Path.GetFullPath(name[3..]);
            RlPolicy policy;
            lock (Policies)
                if (!Policies.TryGetValue(path, out policy))
                    Policies[path] = policy = RlPolicy.FromJson(File.ReadAllText(path));
            return new RlBrain(policy);
        }
        throw new ArgumentException("brain lạ: " + name);
    }
}

/// <summary>
/// <c>BalanceSim combat-serve --envs N</c>: môi trường RL giao tranh qua stdin/stdout JSON-lines (khuôn như <c>serve</c>).
///   {"cmd":"spec"}                                       → {"obsDim","actionCount"}
///   {"cmd":"reset","seeds":[..N],"episodes":[{size,opponent,maxStar}..N]} → {"obs","mask"}
///   {"cmd":"step","actions":[..N],"seeds":[..N],"episodes":[..N]}
///        → {"obs","mask","reward","done","outcome","teacher"}  (env xong trận tự reset bằng seed/episode gửi kèm;
///          outcome 1/0/−1; teacher = hành động UtilityBrain ở quyết định đang chờ, −1 nếu không biểu diễn được)
///   {"cmd":"close"}
/// Các env chạy song song giữa hai lần trả lời (mỗi env một luồng trận).
/// </summary>
public static class CombatServer
{
    public static int Run(int envCount)
    {
        var envs = Enumerable.Range(0, envCount).Select(_ => new CombatRlEnv()).ToArray();
        var stdout = new StreamWriter(Console.OpenStandardOutput()) { AutoFlush = false };
        var stdin = new StreamReader(Console.OpenStandardInput());
        string line;
        while ((line = stdin.ReadLine()) != null)
        {
            var cmd = JsonNode.Parse(line)!.AsObject();
            string type = cmd["cmd"]!.GetValue<string>();
            JsonObject reply;
            try
            {
                reply = type switch
                {
                    "spec" => new JsonObject { ["obsDim"] = CombatObs.ObsDim, ["actionCount"] = CombatObs.ActionCount },
                    "reset" => Reset(envs, cmd),
                    "step" => Step(envs, cmd),
                    "close" => null,
                    _ => new JsonObject { ["error"] = "lệnh lạ: " + type },
                };
            }
            catch (Exception e)
            {
                reply = new JsonObject { ["error"] = e.GetType().Name + ": " + e.Message };
            }
            if (reply == null) break;
            stdout.WriteLine(reply.ToJsonString());
            stdout.Flush();
        }
        return 0;
    }

    private static CombatEpisode Episode(JsonObject cmd, int i) => CombatEpisode.From(cmd["episodes"]?.AsArray().ElementAtOrDefault(i));

    private static JsonObject Reset(CombatRlEnv[] envs, JsonObject cmd)
    {
        var seeds = cmd["seeds"]!.AsArray();
        Parallel.For(0, envs.Length, i => envs[i].Reset(seeds[i]!.GetValue<int>(), Episode(cmd, i)));
        return new JsonObject { ["obs"] = Obs(envs), ["mask"] = Masks(envs), ["teacher"] = Teachers(envs) };
    }

    private static JsonArray Teachers(CombatRlEnv[] envs) => new(envs.Select(e => (JsonNode)e.Teacher).ToArray());

    private static JsonObject Step(CombatRlEnv[] envs, JsonObject cmd)
    {
        var actions = cmd["actions"]!.AsArray();
        var seeds = cmd["seeds"]!.AsArray();
        for (int i = 0; i < envs.Length; i++) envs[i].Send(actions[i]!.GetValue<int>());
        var reward = new JsonArray();
        var done = new JsonArray();
        var outcome = new JsonArray();
        var results = new (float, bool, int)[envs.Length];
        Parallel.For(0, envs.Length, i =>
        {
            results[i] = envs[i].Finish();
            if (results[i].Item2) envs[i].Reset(seeds[i]!.GetValue<int>(), Episode(cmd, i));
        });
        foreach (var (r, d, o) in results)
        {
            reward.Add(Math.Round(r, 5));
            done.Add(d);
            outcome.Add(o);
        }
        return new JsonObject { ["obs"] = Obs(envs), ["mask"] = Masks(envs), ["reward"] = reward, ["done"] = done, ["outcome"] = outcome, ["teacher"] = Teachers(envs) };
    }

    private static JsonArray Obs(CombatRlEnv[] envs)
    {
        var arr = new JsonArray();
        foreach (var e in envs) arr.Add(new JsonArray(e.Obs.Select(v => (JsonNode)Math.Round(v, 4)).ToArray()));
        return arr;
    }

    private static JsonArray Masks(CombatRlEnv[] envs)
    {
        var arr = new JsonArray();
        foreach (var e in envs) arr.Add(new JsonArray(e.Mask.Select(m => (JsonNode)(m ? 1 : 0)).ToArray()));
        return arr;
    }
}
