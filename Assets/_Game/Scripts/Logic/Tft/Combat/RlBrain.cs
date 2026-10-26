using System;
using System.Collections.Generic;
using System.Globalization;

namespace Game.Logic.Tft
{
    /// <summary>
    /// Mạng MLP của chính sách L2, đọc từ JSON do <c>py/combat/train.py</c> xuất:
    /// <c>{"obsDim":N,"actionCount":M,"layers":[{"in":N,"out":H,"act":"tanh"|"none","w":[out×in, theo hàng],"b":[out]}, …]}</c>.
    /// Forward bằng C# thuần (không thư viện) để chạy được trên Android, server và BalanceSim. Bất biến, dùng chung nhiều luồng.
    /// </summary>
    public sealed class RlPolicy
    {
        private readonly float[][] _w;
        private readonly float[][] _b;
        private readonly int[] _in;
        private readonly int[] _out;
        private readonly bool[] _tanh;

        public int ObsDim { get; }
        public int ActionCount { get; }
        public int MaxWidth { get; }

        private RlPolicy(int obsDim, int actionCount, List<(int In, int Out, bool Tanh, float[] W, float[] B)> layers)
        {
            ObsDim = obsDim;
            ActionCount = actionCount;
            int n = layers.Count;
            _w = new float[n][];
            _b = new float[n][];
            _in = new int[n];
            _out = new int[n];
            _tanh = new bool[n];
            int width = obsDim;
            for (int i = 0; i < n; i++)
            {
                var l = layers[i];
                if (l.W.Length != l.In * l.Out || l.B.Length != l.Out) throw new FormatException($"lớp {i}: sai kích thước");
                if (l.In != (i == 0 ? obsDim : _out[i - 1])) throw new FormatException($"lớp {i}: đầu vào {l.In} không khớp");
                _w[i] = l.W;
                _b[i] = l.B;
                _in[i] = l.In;
                _out[i] = l.Out;
                _tanh[i] = l.Tanh;
                width = Math.Max(width, l.Out);
            }
            if (n == 0 || _out[n - 1] != actionCount) throw new FormatException("lớp cuối phải ra actionCount logit");
            MaxWidth = width;
        }

        public static RlPolicy FromJson(string json)
        {
            var root = (Dictionary<string, object>)MiniJson.Parse(json);
            int obsDim = Convert.ToInt32(root["obsDim"], CultureInfo.InvariantCulture);
            int actions = Convert.ToInt32(root["actionCount"], CultureInfo.InvariantCulture);
            var layers = new List<(int, int, bool, float[], float[])>();
            foreach (var o in (List<object>)root["layers"])
            {
                var l = (Dictionary<string, object>)o;
                layers.Add((Convert.ToInt32(l["in"], CultureInfo.InvariantCulture), Convert.ToInt32(l["out"], CultureInfo.InvariantCulture),
                    (string)l["act"] == "tanh", Floats(l["w"]), Floats(l["b"])));
            }
            return new RlPolicy(obsDim, actions, layers);
        }

        private static float[] Floats(object o)
        {
            var list = (List<object>)o;
            var a = new float[list.Count];
            for (int i = 0; i < a.Length; i++) a[i] = (float)(double)list[i];
            return a;
        }

        /// <summary>Tính logit vào <paramref name="logits"/>; <paramref name="bufA"/>/<paramref name="bufB"/> dài ≥ <see cref="MaxWidth"/>.</summary>
        public void Forward(float[] obs, float[] logits, float[] bufA, float[] bufB)
        {
            var x = obs;
            for (int l = 0; l < _w.Length; l++)
            {
                var y = l == _w.Length - 1 ? logits : l % 2 == 0 ? bufA : bufB;
                var w = _w[l];
                int nIn = _in[l];
                for (int o = 0; o < _out[l]; o++)
                {
                    float s = _b[l][o];
                    int row = o * nIn;
                    for (int i = 0; i < nIn; i++) s += w[row + i] * x[i];
                    y[o] = _tanh[l] ? (float)Math.Tanh(s) : s;
                }
                x = y;
            }
        }
    }

    /// <summary>
    /// AI mức L2: một chính sách dùng chung cho mọi tướng (parameter sharing), quan sát và hành động theo <see cref="CombatObs"/>.
    /// Chọn hành động hợp lệ có logit cao nhất (tất định). Mỗi phe trong một trận cần một instance riêng (bộ đệm không chia sẻ).
    /// </summary>
    public sealed class RlBrain : IUnitBrain
    {
        private readonly RlPolicy _policy;
        private readonly float[] _obs = new float[CombatObs.ObsDim];
        private readonly bool[] _mask = new bool[CombatObs.ActionCount];
        private readonly float[] _logits = new float[CombatObs.ActionCount];
        private readonly float[] _a, _b;
        private readonly List<CombatUnit> _allies = new List<CombatUnit>(), _enemies = new List<CombatUnit>();
        private readonly Dictionary<int, int> _holdUntil = new Dictionary<int, int>();
        private int _lastNow = -1;

        public RlBrain(RlPolicy policy)
        {
            if (policy.ObsDim != CombatObs.ObsDim || policy.ActionCount != CombatObs.ActionCount)
                throw new ArgumentException($"chính sách {policy.ObsDim}→{policy.ActionCount} không khớp CombatObs {CombatObs.ObsDim}→{CombatObs.ActionCount}");
            _policy = policy;
            _a = new float[policy.MaxWidth];
            _b = new float[policy.MaxWidth];
        }

        public UnitAction Decide(CombatUnit self, ICombatState state)
        {
            if (state.NowMs < _lastNow) _holdUntil.Clear();
            _lastNow = state.NowMs;
            if (_holdUntil.TryGetValue(self.Uid, out int until) && state.NowMs < until) return UnitAction.Hold;

            CombatObs.Neighbours(self, state, _allies, _enemies);
            CombatObs.Observe(self, state, _allies, _enemies, _obs);
            CombatObs.Mask(self, state, _enemies, _mask);
            _policy.Forward(_obs, _logits, _a, _b);
            int best = CombatObs.Hold;
            for (int i = 0; i < _logits.Length; i++)
                if (_mask[i] && _logits[i] > _logits[best]) best = i;
            if (best == CombatObs.Hold) _holdUntil[self.Uid] = CombatObs.HoldUntil(self, state.NowMs);
            return CombatObs.ToAction(self, state, _enemies, best);
        }
    }

    /// <summary>Bộ đọc JSON tối thiểu (object, array, số, chuỗi, true/false/null) – Logic không dùng thư viện ngoài.</summary>
    internal static class MiniJson
    {
        public static object Parse(string s)
        {
            int i = 0;
            var v = Value(s, ref i);
            Skip(s, ref i);
            if (i != s.Length) throw new FormatException("JSON thừa ký tự ở " + i);
            return v;
        }

        private static void Skip(string s, ref int i)
        {
            while (i < s.Length && char.IsWhiteSpace(s[i])) i++;
        }

        private static object Value(string s, ref int i)
        {
            Skip(s, ref i);
            if (i >= s.Length) throw new FormatException("JSON hết giữa chừng");
            char c = s[i];
            if (c == '{')
            {
                var d = new Dictionary<string, object>();
                i++;
                Skip(s, ref i);
                if (s[i] == '}') { i++; return d; }
                while (true)
                {
                    Skip(s, ref i);
                    string key = Str(s, ref i);
                    Skip(s, ref i);
                    Expect(s, ref i, ':');
                    d[key] = Value(s, ref i);
                    Skip(s, ref i);
                    if (s[i] == ',') { i++; continue; }
                    Expect(s, ref i, '}');
                    return d;
                }
            }
            if (c == '[')
            {
                var list = new List<object>();
                i++;
                Skip(s, ref i);
                if (s[i] == ']') { i++; return list; }
                while (true)
                {
                    list.Add(Value(s, ref i));
                    Skip(s, ref i);
                    if (s[i] == ',') { i++; continue; }
                    Expect(s, ref i, ']');
                    return list;
                }
            }
            if (c == '"') return Str(s, ref i);
            if (s.Length - i >= 4 && string.CompareOrdinal(s, i, "true", 0, 4) == 0) { i += 4; return true; }
            if (s.Length - i >= 5 && string.CompareOrdinal(s, i, "false", 0, 5) == 0) { i += 5; return false; }
            if (s.Length - i >= 4 && string.CompareOrdinal(s, i, "null", 0, 4) == 0) { i += 4; return null; }
            int start = i;
            while (i < s.Length && "+-0123456789.eE".IndexOf(s[i]) >= 0) i++;
            if (i == start) throw new FormatException("JSON lạ ở " + i);
            return double.Parse(s.Substring(start, i - start), NumberStyles.Float, CultureInfo.InvariantCulture);
        }

        private static string Str(string s, ref int i)
        {
            Expect(s, ref i, '"');
            var sb = new System.Text.StringBuilder();
            while (s[i] != '"')
            {
                if (s[i] == '\\')
                {
                    i++;
                    char e = s[i];
                    if (e == 'u') { sb.Append((char)Convert.ToInt32(s.Substring(i + 1, 4), 16)); i += 4; }
                    else sb.Append(e == 'n' ? '\n' : e == 't' ? '\t' : e == 'r' ? '\r' : e == 'b' ? '\b' : e == 'f' ? '\f' : e);
                }
                else sb.Append(s[i]);
                i++;
            }
            i++;
            return sb.ToString();
        }

        private static void Expect(string s, ref int i, char c)
        {
            if (i >= s.Length || s[i] != c) throw new FormatException($"JSON: cần '{c}' ở {i}");
            i++;
        }
    }
}
