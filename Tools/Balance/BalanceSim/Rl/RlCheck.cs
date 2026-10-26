using Game.Logic;
using Game.Logic.Tft;
using Microsoft.ML.OnnxRuntime;
using Microsoft.ML.OnnxRuntime.Tensors;

namespace Game.Balance.Rl;

/// <summary>
/// <c>BalanceSim rl-check --policy policy.json [--samples 1000]</c>: so logit của RlPolicy (C# thuần, dùng trong game) với
/// file .onnx cạnh đó (OnnxRuntime) trên quan sát ngẫu nhiên. Lệch quá 1e-3 thì báo lỗi.
/// </summary>
public static class RlCheck
{
    public static int Run(string jsonPath, int samples)
    {
        var policy = RlPolicy.FromJson(File.ReadAllText(jsonPath));
        string onnxPath = Path.ChangeExtension(jsonPath, ".onnx");
        using var session = new InferenceSession(onnxPath);
        var rng = new SeededRandom(7);
        var obs = new float[policy.ObsDim];
        var logits = new float[policy.ActionCount];
        var a = new float[policy.MaxWidth];
        var b = new float[policy.MaxWidth];
        double maxDiff = 0;
        int argmaxSame = 0;
        for (int s = 0; s < samples; s++)
        {
            for (int i = 0; i < obs.Length; i++) obs[i] = (rng.Next(2_000_001) - 1_000_000) / 500_000f;
            policy.Forward(obs, logits, a, b);
            var input = new DenseTensor<float>((float[])obs.Clone(), new[] { 1, obs.Length });
            float[] want;
            using (var res = session.Run(new[] { NamedOnnxValue.CreateFromTensor("obs", input) }))
                want = res.First().AsEnumerable<float>().ToArray();
            int am = 0, bm = 0;
            for (int i = 0; i < logits.Length; i++)
            {
                maxDiff = Math.Max(maxDiff, Math.Abs(logits[i] - want[i]));
                if (logits[i] > logits[am]) am = i;
                if (want[i] > want[bm]) bm = i;
            }
            if (am == bm) argmaxSame++;
        }
        Console.WriteLine($"{samples} quan sát: lệch logit tối đa {maxDiff:E2}, cùng hành động {argmaxSame}/{samples}");
        return maxDiff <= 1e-3 ? 0 : 1;
    }
}
