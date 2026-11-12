"""BalanceKit G1 – đo sức mạnh đã khử nhiễu, chấm bằng đáp án của game Toy.

Chạy:  cd Tools/Balance/py && python -m unittest discover -s tests -p "test_bk_*.py" -v
"""
from __future__ import annotations

import math
import tempfile
import unittest
from functools import lru_cache
from pathlib import Path

import numpy as np

from balancekit.adapters import toy
from balancekit.measure import LABEL_OP, LABEL_WEAK, measure
from balancekit.records import read_records
from balancekit.schema import parse_schema
from balancekit.seeds import dev
from balancekit.stats import benjamini_hochberg, fit_pairs

N = {"pick": 16000, "deck": 8000, "ffa": 5000}
# Ngưỡng ở cỡ mẫu test (nhanh). Ở 20.000 ván ffa đạt tương quan 0,965 và độ phủ CI 95,7% – xem reports/bk-g1/.
MIN_WCORR = {"pick": 0.95, "deck": 0.95, "ffa": 0.92}


def fair_overrides(preset):
    g = toy._game(preset)
    return {f"{c.id}.{p.name}": p.fair for c in g.comps for p in c.params if not p.locked}


@lru_cache(maxsize=None)
def run(preset: str, seed: int = dev(0), fair: bool = False):
    g = toy._game(preset)
    schema = parse_schema(toy.schema_doc(g))
    ov = fair_overrides(preset) if fair else None
    with tempfile.TemporaryDirectory() as d:
        toy.simulate(preset, seed, N[preset], Path(d), ov, "normal")
        recs, err = read_records(schema, Path(d) / "records.jsonl")
    assert not err, err[:3]
    return g, measure(schema, recs), toy.truth(preset, ov)


def centered_truth(g, m, beta):
    """Đáp án quy về cùng mốc với ước lượng: nhóm kind được quy về trung bình thì trừ trung bình theo tỉ lệ dùng."""
    est = m.by_id()
    out = dict(beta)
    for kind in {c.kind for c in g.comps}:
        ids = [c.id for c in g.comps if c.kind == kind]
        if est[ids[0]].centered:
            u = np.array([est[i].usage for i in ids])
            mean = float((u / u.sum()) @ np.array([beta[i] for i in ids]))
            for i in ids:
                out[i] = beta[i] - mean
    return out


def wcorr(a, b, w) -> float:
    """Tương quan có trọng số 1/se²: thành phần ít dữ liệu (CI rộng) không được kéo kết quả bằng nhiễu của nó."""
    a, b, w = map(np.asarray, (a, b, w))
    a = a - np.average(a, weights=w)
    b = b - np.average(b, weights=w)
    return float(np.sum(w * a * b) / np.sqrt(np.sum(w * a * a) * np.sum(w * b * b)))


def delta_of(beta: float) -> float:
    return 100 * (1 / (1 + math.exp(-beta)) - 0.5)


class RecoversGroundTruth(unittest.TestCase):
    def test_correlation_and_labels(self):
        for preset in toy.PRESETS:
            with self.subTest(preset=preset):
                g, m, beta = run(preset)
                t = centered_truth(g, m, beta)
                rows = [c for c in m.components if c.n >= m.labels["min_n"]]
                est = np.array([c.beta for c in rows])
                tru = np.array([t[c.id] for c in rows])
                se = np.array([c.se for c in rows])
                self.assertTrue(m.converged)
                self.assertGreaterEqual(wcorr(est, tru, 1 / se ** 2), MIN_WCORR[preset])
                z = (est - tru) / se  # không thiên lệch: sai số chuẩn hoá cỡ 1, CI 95% phủ phần lớn đáp án
                self.assertLess(float(np.sqrt(np.mean(z ** 2))), 1.4)
                self.assertGreaterEqual(float(np.mean(np.abs(z) <= 1.96)), 0.8)
                planted = {pid.rsplit(".", 1)[0] for pid in g.planted}
                flagged = {c.id: c.label for c in m.flagged()}
                self.assertLessEqual(set(flagged), planted, "gắn nhãn oan thành phần không bị cài lệch")
                for c in rows:  # lệch rõ (|Δ thật| ≥ 6) và đủ dữ liệu (n ≥ 1000) phải bị bắt, đúng hướng
                    d = delta_of(t[c.id])
                    if abs(d) >= 6 and c.n >= 1000:
                        self.assertEqual(flagged.get(c.id), LABEL_OP if d > 0 else LABEL_WEAK, c.id)

    def test_raw_rate_is_misleading_in_ffa_but_measure_is_not(self):
        """RQ1 trên Toy: thiên lệch sống sót làm tỉ lệ thô gần như vô dụng; Bradley–Terry + biến kiểm soát thì không."""
        g, m, beta = run("ffa")
        t = centered_truth(g, m, beta)
        rows = [c for c in m.components if c.n >= m.labels["min_n"]]
        tru = np.array([t[c.id] for c in rows])
        r_est = np.corrcoef([c.beta for c in rows], tru)[0, 1]
        r_raw = np.corrcoef([c.raw for c in rows], tru)[0, 1]
        self.assertLess(r_raw, 0.5)
        self.assertGreater(r_est - r_raw, 0.4)
        u04 = m.by_id()["u04"]  # quân rẻ bị cài mạnh: thô báo yếu, đo đúng là OP
        self.assertLess(u04.raw, 45)
        self.assertEqual(u04.label, LABEL_OP)

    def test_fair_numbers_give_no_labels(self):
        """Bộ số công bằng (mọi β = 0) → không thành phần nào bị gắn OP/Yếu (A/A thu nhỏ; V3 đầy đủ ở G3)."""
        for preset in ("pick", "deck"):
            with self.subTest(preset=preset):
                _, m, _ = run(preset, seed=dev(1), fair=True)
                self.assertEqual([c.id for c in m.flagged()], [])

    def test_system_metrics_and_covariates(self):
        _, m, _ = run("deck")
        self.assertIn("diversity", m.system)
        self.assertAlmostEqual(m.covariates["level"], toy.Sim.GAMMA, delta=0.08)
        _, m, _ = run("ffa")
        self.assertAlmostEqual(m.covariates["value"], toy.Sim.KAPPA, delta=0.05)


class StatsHelpers(unittest.TestCase):
    def test_bh(self):
        p = [0.001, 0.008, 0.039, 0.041, 0.042, 0.06, 0.074, 0.205, 0.212, 0.216]
        self.assertEqual(benjamini_hochberg(p, 0.05), [True, True] + [False] * 8)
        self.assertEqual(benjamini_hochberg([0.01, 0.02], 0.05), [True, True])

    @staticmethod
    def _synthetic(shared_sd: float, per_cluster: int, clusters: int = 3000):
        rng = np.random.default_rng(3)
        true = np.array([0.0, 0.5, 1.0])    # 3 "người chơi"
        I, J, Y, G = [], [], [], []
        for g in range(clusters):
            i, j = rng.choice(3, 2, replace=False)
            shared = rng.normal(0, shared_sd)  # nhiễu chung trong cụm → các cặp cùng cụm tương quan
            for _ in range(per_cluster):
                p = 1 / (1 + math.exp(-(true[i] - true[j] + shared)))
                I.append(i), J.append(j), Y.append(float(rng.random() < p)), G.append(g)
        return np.eye(3), *map(np.array, (I, J, Y, G))

    def test_fit_pairs_recovers_strengths(self):
        F, I, J, Y, G = self._synthetic(0.0, 3)
        fit = fit_pairs(F, I, J, Y, np.ones(len(I)), G, np.array([0.0, 1e-3, 1e-3, 1e-3]))
        self.assertTrue(fit.converged)
        self.assertAlmostEqual(fit.coef[3] - fit.coef[1], 1.0, delta=0.12)
        self.assertAlmostEqual(fit.coef[2] - fit.coef[1], 0.5, delta=0.12)

    def test_cluster_se_widens_when_pairs_are_correlated(self):
        F, I, J, Y, G = self._synthetic(2.0, 10)
        lam = np.array([0.0, 1e-3, 1e-3, 1e-3])
        c = np.array([0, -1, 0, 1.0])
        clustered = fit_pairs(F, I, J, Y, np.ones(len(I)), G, lam).contrast(c)[1]
        naive = fit_pairs(F, I, J, Y, np.ones(len(I)), np.arange(len(I)), lam).contrast(c)[1]
        self.assertGreater(clustered, 1.5 * naive)

    def test_draws_count_half(self):
        F = np.eye(2)
        I, J = np.zeros(400, int), np.ones(400, int)
        Y = np.full(400, 0.5)
        fit = fit_pairs(F, I, J, Y, np.ones(400), np.arange(400), np.array([0.0, 1.0, 1.0]))
        self.assertAlmostEqual(fit.coef[1] - fit.coef[2] + fit.coef[0], 0.0, places=6)


if __name__ == "__main__":
    unittest.main()
