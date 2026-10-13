using System.Text.Json;
using System.Text.Json.Nodes;

namespace Game.Balance.Rl;

/// <summary>
/// Chế độ server cho RL (<c>BalanceSim serve --config X --envs N</c>): mỗi dòng stdin là một lệnh JSON, mỗi dòng stdout là kết quả.
/// Một tiến trình chạy N môi trường (vector hoá) để bớt chi phí liên tiến trình.
///   {"cmd":"spec"}                                         → {"obsDim","actionCount","unitIds"}
///   {"cmd":"reset","seeds":[..N],"opponents":[[..3]..N]}   → {"obs":[[..]..N],"mask":[[0/1..]..N]}
///   {"cmd":"step","actions":[..N],"seeds":[..N],"opponents":[[..]..N]}
///        → {"obs","mask","reward":[..],"done":[..],"placement":[..]}   (env xong ván tự reset bằng seed/opponents gửi kèm)
///   {"cmd":"close"}
/// </summary>
public static class RlServer
{
    public static int Run(BalanceConfig cfg, int envCount)
    {
        var spec = new RlSpec(cfg.Units.Where(u => u.Enabled).Select(u => u.Id));
        var envs = Enumerable.Range(0, envCount).Select(_ => new RlEnv(cfg, spec)).ToArray();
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
                    "spec" => new JsonObject
                    {
                        ["obsDim"] = spec.ObsDim, ["actionCount"] = RlSpec.ActionCount,
                        ["unitIds"] = new JsonArray(spec.UnitIds.Select(u => (JsonNode)u).ToArray()),
                    },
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

    private static List<string> Opponents(JsonObject cmd, int i)
    {
        var all = cmd["opponents"]?.AsArray();
        if (all == null || i >= all.Count || all[i] == null) return new List<string> { "heuristic" };
        return all[i]!.AsArray().Select(x => x!.GetValue<string>()).ToList();
    }

    private static JsonObject Reset(RlEnv[] envs, JsonObject cmd)
    {
        var seeds = cmd["seeds"]!.AsArray();
        var obs = new JsonArray();
        var masks = new JsonArray();
        for (int i = 0; i < envs.Length; i++)
        {
            var (o, m) = envs[i].Reset(seeds[i]!.GetValue<int>(), Opponents(cmd, i));
            obs.Add(Floats(o));
            masks.Add(Bits(m));
        }
        return new JsonObject { ["obs"] = obs, ["mask"] = masks };
    }

    private static JsonObject Step(RlEnv[] envs, JsonObject cmd)
    {
        var actions = cmd["actions"]!.AsArray();
        var seeds = cmd["seeds"]?.AsArray();
        var obs = new JsonArray();
        var masks = new JsonArray();
        var rewards = new JsonArray();
        var dones = new JsonArray();
        var places = new JsonArray();
        var results = new (float[] o, bool[] m, double r, bool d, int place)[envs.Length];
        Parallel.For(0, envs.Length, i =>
        {
            var (o, m, r, d) = envs[i].Step(actions[i]!.GetValue<int>());
            int place = envs[i].Placement;
            if (d) (o, m) = envs[i].Reset(seeds?[i]?.GetValue<int>() ?? Environment.TickCount + i, Opponents(cmd, i));
            results[i] = (o, m, r, d, place);
        });
        foreach (var (o, m, r, d, place) in results)
        {
            obs.Add(Floats(o));
            masks.Add(Bits(m));
            rewards.Add(Math.Round(r, 4));
            dones.Add(d);
            places.Add(d ? place : 0);
        }
        return new JsonObject { ["obs"] = obs, ["mask"] = masks, ["reward"] = rewards, ["done"] = dones, ["placement"] = places };
    }

    private static JsonArray Floats(float[] v) => new(v.Select(x => (JsonNode)Math.Round(x, 4)).ToArray());
    private static JsonArray Bits(bool[] v) => new(v.Select(x => (JsonNode)(x ? 1 : 0)).ToArray());
}
