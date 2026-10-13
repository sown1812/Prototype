import numpy as np

from balance.data import Battle
from balance.metrics import fit_bt, tier_centered, presence
from balance.stats import wilson
import pandas as pd


def test_wilson_contains_rate_and_shrinks():
    p, lo, hi = wilson(60, 100)
    assert lo < p < hi
    _, lo2, hi2 = wilson(600, 1000)
    assert hi2 - lo2 < hi - lo


def test_bradley_terry_recovers_strong_unit_and_level_effect():
    # "strong" Lv1 mạnh hơn "weak" 0.8 log-odds; mỗi cấp của "lvl" thêm 1.0 log-odds.
    rng = np.random.default_rng(1)
    true = {"strong": 0.8, "weak": 0.0, "lvl": 0.0}
    ids = list(true)
    battles = []
    for i in range(6000):
        a = [(ids[rng.integers(3)], int(rng.integers(1, 3)), 1, 1) for _ in range(2)]
        b = [(ids[rng.integers(3)], int(rng.integers(1, 3)), 1, 1) for _ in range(2)]
        z = sum(true[u] + (l - 1) * (u == "lvl") for u, l, _, _ in a) - sum(true[u] + (l - 1) * (u == "lvl") for u, l, _, _ in b)
        win = 1 if rng.random() < 1 / (1 + np.exp(-z)) else 2
        battles.append(Battle(i // 20, 1, False, win, 3, a, b))

    fit = fit_bt(battles, ids, l2=0.1)
    units = pd.DataFrame({"name": ids, "tier": [1, 1, 1]}, index=ids)
    freq, lvl = presence(battles, ids)
    t = tier_centered(fit, units, freq, lvl)
    lv = t.loc["lvl", "lv_elo"] / (400 / np.log(10))
    assert abs(lv - 1.0) < 0.2
    assert t.loc["strong", "elo"] - t.loc["weak", "elo"] > 0
    # Hiệu strong − weak gần giá trị thật 0.8 log-odds.
    diff = (t.loc["strong", "elo"] - t.loc["weak", "elo"]) / (400 / np.log(10))
    assert abs(diff - 0.8) < 0.2
