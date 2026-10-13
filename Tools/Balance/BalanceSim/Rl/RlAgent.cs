using System.Collections.Concurrent;
using System.Text.Json;
using Game.Logic;
using Microsoft.ML.OnnxRuntime;
using Microsoft.ML.OnnxRuntime.Tensors;

namespace Game.Balance.Rl;

/// <summary>
/// Agent chơi bằng policy RL đã xuất ONNX (input "obs" [1, ObsDim] → output "logits" [1, ActionCount]).
/// Dùng trong mọi lệnh BalanceSim với tên <c>rl:&lt;đường dẫn .onnx&gt;</c> (vd <c>--agents rl:../runs/rl/v1/policy.onnx,heuristic</c>).
/// Cạnh file .onnx là <c>.json</c> (unitIds, obsDim, actionCount) – roster khác lúc huấn luyện thì báo lỗi.
/// Chọn hành động hợp lệ có logit cao nhất (tất định) – hoặc lấy mẫu theo softmax khi Sample = true.
/// </summary>
public sealed class RlAgent : IAgent
{
    private static readonly ConcurrentDictionary<string, (InferenceSession session, RlSpec spec)> Models = new();

    private readonly InferenceSession _session;
    private readonly RlSpec _spec;
    private readonly TurnCounters _turn = new();

    public bool Sample { get; init; }

    public RlAgent(string path)
    {
        (_session, _spec) = Models.GetOrAdd(Path.GetFullPath(path), Load);
    }

    private static (InferenceSession, RlSpec) Load(string path)
    {
        string metaPath = Path.ChangeExtension(path, ".json");
        if (!File.Exists(path) || !File.Exists(metaPath))
            throw new FileNotFoundException($"Thiếu model RL {path} hoặc {metaPath}");
        var meta = JsonDocument.Parse(File.ReadAllText(metaPath)).RootElement;
        var spec = new RlSpec(meta.GetProperty("unitIds").EnumerateArray().Select(e => e.GetString()));
        if (spec.ObsDim != meta.GetProperty("obsDim").GetInt32() || RlSpec.ActionCount != meta.GetProperty("actionCount").GetInt32())
            throw new InvalidOperationException($"Model {path} được huấn luyện với không gian khác (obsDim/actionCount) – cần huấn luyện lại.");
        var opts = new SessionOptions { IntraOpNumThreads = 1, InterOpNumThreads = 1 };
        return (new InferenceSession(path, opts), spec);
    }

    public void Act(ShopLogic shop)
    {
        _turn.Reset();
        for (int guard = 0; guard <= RlSpec.MaxActionsPerTurn; guard++)
        {
            var obs = _spec.Observe(shop, _turn);
            var mask = _spec.Mask(shop, _turn);
            int a = Choose(obs, mask, shop.Random);
            if (a == RlSpec.EndAction) return;
            _spec.Apply(shop, a, _turn);
        }
    }

    private int Choose(float[] obs, bool[] mask, IRandom rng)
    {
        var input = new DenseTensor<float>(obs, new[] { 1, obs.Length });
        float[] logits;
        // InferenceSession.Run an toàn đa luồng; mỗi agent dùng chung session theo model.
        using (var res = _session.Run(new[] { NamedOnnxValue.CreateFromTensor("obs", input) }))
            logits = res.First().AsEnumerable<float>().ToArray();
        if (!Sample)
        {
            int best = RlSpec.EndAction;
            for (int i = 0; i < logits.Length; i++)
                if (mask[i] && logits[i] > logits[best]) best = i;
            return best;
        }
        double max = logits.Where((_, i) => mask[i]).Max(), sum = 0;
        var p = new double[logits.Length];
        for (int i = 0; i < logits.Length; i++)
            if (mask[i]) sum += p[i] = Math.Exp(logits[i] - max);
        double r = rng.Next(1_000_000) / 1_000_000.0 * sum;
        for (int i = 0; i < p.Length; i++)
        {
            r -= p[i];
            if (mask[i] && r <= 0) return i;
        }
        return RlSpec.EndAction;
    }
}
