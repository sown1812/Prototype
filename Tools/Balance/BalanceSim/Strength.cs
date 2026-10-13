namespace Game.Balance;

/// <summary>
/// Sức mạnh quân bằng hồi quy logistic trên từng trận (kiểu Bradley–Terry):
/// P(A thắng) = σ(b + Σ β_u·(1[u ∈ A] − 1[u ∈ B])), L2 = Lambda. So sánh trong cùng một trận nên không bị lệch
/// do "người sống lâu mới có quân tier cao", và tách được đóng góp riêng của quân khỏi quân đi cùng.
/// Hai đội thường cùng 5 quân nên cộng cùng một hằng số vào mọi β gần như không đổi mô hình (không xác định được) →
/// thêm biến chênh số quân và trả β đã trừ trung bình, để so được giữa các lần fit.
/// </summary>
public static class Strength
{
    public const double Lambda = 1.0;

    public static Dictionary<string, double> Fit(IEnumerable<MatchRecord> records, IReadOnlyList<string> unitIds, int iterations = 12)
    {
        var index = new Dictionary<string, int>();
        for (int i = 0; i < unitIds.Count; i++) index[unitIds[i]] = i;
        int k = unitIds.Count + 2;   // + chênh số quân + hệ số chặn (lợi thế bên A nếu có)
        var rows = new List<(int[] idx, double[] val, double y)>();
        foreach (var m in records)
            foreach (var (a, b, aWins) in m.Pairs)
            {
                var x = new Dictionary<int, double> { [k - 1] = 1 };
                foreach (var id in a) if (index.TryGetValue(id, out int i)) x[i] = x.GetValueOrDefault(i) + 1;
                foreach (var id in b) if (index.TryGetValue(id, out int i)) x[i] = x.GetValueOrDefault(i) - 1;
                x[k - 2] = a.Length - b.Length;
                var nz = x.Where(p => p.Value != 0).ToArray();
                rows.Add((nz.Select(p => p.Key).ToArray(), nz.Select(p => p.Value).ToArray(), aWins ? 1 : 0));
            }

        var beta = new double[k];
        for (int it = 0; it < iterations; it++)
        {
            var h = new double[k, k];
            var g = new double[k];
            foreach (var (idx, val, y) in rows)
            {
                double z = 0;
                for (int j = 0; j < idx.Length; j++) z += beta[idx[j]] * val[j];
                double p = 1 / (1 + Math.Exp(-z));
                double w = p * (1 - p);
                for (int j = 0; j < idx.Length; j++)
                {
                    g[idx[j]] += (y - p) * val[j];
                    for (int l = 0; l < idx.Length; l++) h[idx[j], idx[l]] += w * val[j] * val[l];
                }
            }
            for (int j = 0; j < k - 2; j++)
            {
                g[j] -= Lambda * beta[j];
                h[j, j] += Lambda;
            }
            h[k - 1, k - 1] += 1e-6;
            h[k - 2, k - 2] += 1e-6;
            var step = Solve(h, g);
            double change = 0;
            for (int j = 0; j < k; j++)
            {
                beta[j] += step[j];
                change = Math.Max(change, Math.Abs(step[j]));
            }
            if (change < 1e-6) break;
        }

        double mean = 0;
        for (int i = 0; i < unitIds.Count; i++) mean += beta[i];
        mean /= Math.Max(1, unitIds.Count);
        var result = new Dictionary<string, double>();
        for (int i = 0; i < unitIds.Count; i++) result[unitIds[i]] = beta[i] - mean;
        return result;
    }

    /// <summary>Giải H·x = g bằng khử Gauss có chọn trụ.</summary>
    private static double[] Solve(double[,] a, double[] b)
    {
        int n = b.Length;
        var m = (double[,])a.Clone();
        var x = (double[])b.Clone();
        for (int c = 0; c < n; c++)
        {
            int piv = c;
            for (int r = c + 1; r < n; r++) if (Math.Abs(m[r, c]) > Math.Abs(m[piv, c])) piv = r;
            if (piv != c)
            {
                for (int j = 0; j < n; j++) (m[c, j], m[piv, j]) = (m[piv, j], m[c, j]);
                (x[c], x[piv]) = (x[piv], x[c]);
            }
            double d = m[c, c];
            if (Math.Abs(d) < 1e-12) continue;
            for (int r = c + 1; r < n; r++)
            {
                double f = m[r, c] / d;
                if (f == 0) continue;
                for (int j = c; j < n; j++) m[r, j] -= f * m[c, j];
                x[r] -= f * x[c];
            }
        }
        for (int r = n - 1; r >= 0; r--)
        {
            double s = x[r];
            for (int j = r + 1; j < n; j++) s -= m[r, j] * x[j];
            x[r] = Math.Abs(m[r, r]) < 1e-12 ? 0 : s / m[r, r];
        }
        return x;
    }

    /// <summary>Tương quan hạng Spearman (không xử lý hạng bằng nhau – đủ cho số thực).</summary>
    public static double Spearman(IList<double> a, IList<double> b)
    {
        int n = a.Count;
        var ra = Ranks(a);
        var rb = Ranks(b);
        double d2 = 0;
        for (int i = 0; i < n; i++) d2 += (ra[i] - rb[i]) * (ra[i] - rb[i]);
        return 1 - 6 * d2 / (n * ((double)n * n - 1));
    }

    private static double[] Ranks(IList<double> v)
    {
        var order = Enumerable.Range(0, v.Count).OrderBy(i => v[i]).ToArray();
        var r = new double[v.Count];
        for (int i = 0; i < order.Length; i++) r[order[i]] = i;
        return r;
    }
}
