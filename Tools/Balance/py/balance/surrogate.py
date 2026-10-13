"""
B6 – Surrogate LightGBM + SHAP.

Hai mô hình học kết quả trận từ đội hình hai bên:
  * full  : số con mỗi quân + từng ô (quân nào – categorical, công, máu, cấp) + tổng chỉ số + vòng.
            Dùng để đo độ chính xác, giá trị SHAP mỗi quân và vị trí đứng ưa thích.
  * combo : chỉ số con mỗi quân hai bên + vòng, cây nông → SHAP interaction rẻ, đọc ra
            cộng hưởng (u + v cùng đội) và khắc chế (u gặp v).
Mọi cặp tìm được được kiểm chứng lại bằng phần dư của mô hình cộng tính Bradley–Terry trên dữ liệu thật:
nếu u + v thật sự cộng hưởng, đội có cả hai thắng nhiều hơn mức BT dự đoán.
Dữ liệu được nhân đôi đối xứng (A,B,y) + (B,A,1−y); chia train/valid/test theo seed ván để không rò rỉ.
"""
from __future__ import annotations

import sys
import time
import warnings
from collections import defaultdict
from itertools import combinations

import lightgbm as lgb
import numpy as np
import pandas as pd
import shap
from sklearn.metrics import brier_score_loss, log_loss, roc_auc_score

from .data import DRAW, MAX_SLOTS, Battle, Run, outcome_rows
from .metrics import bt_design, fit_bt
from .stats import ELO, LogitFit, wilson

warnings.filterwarnings("ignore", message=".*shap values output has changed.*")


class _Clock:
    def __init__(self):
        self.t0 = time.perf_counter()

    def __call__(self, msg: str):
        print(f"  [{time.perf_counter() - self.t0:6.1f}s] {msg}", file=sys.stderr, flush=True)


# ---------- đặc trưng ----------

def side_features(board, col: dict[str, int], U: int) -> np.ndarray:
    v = np.full(U + 4 * MAX_SLOTS + 3, np.nan)
    v[:U] = 0.0
    for k, (uid, lvl, atk, hp) in enumerate(board[:MAX_SLOTS]):
        j = col.get(uid)
        if j is not None:
            v[j] += 1
        base = U + 4 * k
        v[base:base + 4] = (np.nan if j is None else j, atk, hp, lvl)
    v[U + 4 * MAX_SLOTS:] = (sum(u[2] for u in board), sum(u[3] for u in board), len(board))
    return v


def feature_names(unit_ids: list[str]) -> tuple[list[str], list[str]]:
    names, cats = [], []
    for s in "AB":
        names += [f"{s}_n_{u}" for u in unit_ids]
        for k in range(MAX_SLOTS):
            names += [f"{s}_s{k}_unit", f"{s}_s{k}_atk", f"{s}_s{k}_hp", f"{s}_s{k}_lvl"]
            cats.append(f"{s}_s{k}_unit")
        names += [f"{s}_sum_atk", f"{s}_sum_hp", f"{s}_size"]
    names.append("round")
    return names, cats


def build_matrix(battles: list[Battle], unit_ids: list[str]) -> np.ndarray:
    """Một dòng mỗi trận, theo góc nhìn bên A."""
    col = {u: i for i, u in enumerate(unit_ids)}
    U = len(unit_ids)
    rows = np.empty((len(battles), 2 * (U + 4 * MAX_SLOTS + 3) + 1))
    for i, b in enumerate(battles):
        rows[i] = np.concatenate([side_features(b.a, col, U), side_features(b.b, col, U), [b.round]])
    return rows


def mirror(X: np.ndarray) -> np.ndarray:
    """Đổi vai A ↔ B (cột vòng ở cuối giữ nguyên)."""
    half = (X.shape[1] - 1) // 2
    return np.concatenate([X[:, half:2 * half], X[:, :half], X[:, -1:]], axis=1)


def symmetric_rows(X: np.ndarray, battles: list[Battle]) -> tuple[np.ndarray, np.ndarray, np.ndarray, np.ndarray]:
    idx, y, w = outcome_rows(battles)
    seeds = np.array([battles[i].seed for i in idx])
    Xa = X[idx]
    return (np.concatenate([Xa, mirror(Xa)]), np.concatenate([y, 1 - y]),
            np.concatenate([w, w]), np.concatenate([seeds, seeds]))


def split_by_seed(seeds: np.ndarray, rng: np.random.Generator, valid=0.15, test=0.15):
    uniq = rng.permutation(np.unique(seeds))
    n_te, n_va = int(len(uniq) * test), int(len(uniq) * valid)
    te, va = set(uniq[:n_te]), set(uniq[n_te:n_te + n_va])
    part = np.array([2 if s in te else 1 if s in va else 0 for s in seeds])
    return part == 0, part == 1, part == 2


# ---------- huấn luyện ----------

FULL_PARAMS = dict(objective="binary", learning_rate=0.05, num_leaves=63, min_data_in_leaf=80,
                   feature_fraction=0.8, bagging_fraction=0.8, bagging_freq=1, lambda_l2=1.0,
                   cat_smooth=20, max_cat_to_onehot=8, verbose=-1, seed=7, num_threads=0)
COMBO_PARAMS = dict(objective="binary", learning_rate=0.08, num_leaves=15, max_depth=5, min_data_in_leaf=150,
                    feature_fraction=0.9, bagging_fraction=0.8, bagging_freq=1, lambda_l2=2.0,
                    verbose=-1, seed=7, num_threads=0)


def train(X, y, w, names, cats, tr, va, params, rounds=3000):
    dtr = lgb.Dataset(X[tr], y[tr], weight=w[tr], feature_name=names, categorical_feature=cats or "auto",
                      free_raw_data=False)
    dva = lgb.Dataset(X[va], y[va], weight=w[va], reference=dtr)
    return lgb.train(params, dtr, rounds, valid_sets=[dva],
                     callbacks=[lgb.early_stopping(80, verbose=False)])


def ece(p: np.ndarray, y: np.ndarray, w: np.ndarray, bins: int = 10) -> float:
    edges = np.linspace(0, 1, bins + 1)
    b = np.clip(np.digitize(p, edges) - 1, 0, bins - 1)
    tot = w.sum()
    err = 0.0
    for k in range(bins):
        m = b == k
        if m.any():
            err += w[m].sum() / tot * abs(np.average(p[m], weights=w[m]) - np.average(y[m], weights=w[m]))
    return float(err)


def scores(p, y, w) -> dict:
    return {"logloss": float(log_loss(y, p, sample_weight=w)), "auc": float(roc_auc_score(y, p, sample_weight=w)),
            "brier": float(brier_score_loss(y, p, sample_weight=w)), "ece": ece(p, y, w)}


# ---------- kiểm chứng bằng phần dư BT ----------

def bt_residual_lift(battles: list[Battle], fit: LogitFit, unit_ids: list[str],
                     pairs: list[tuple[str, str]], kind: str) -> dict[tuple[str, str], dict]:
    """
    kind="synergy": trận mà đúng một bên có đủ cả u và v → so tỉ lệ thắng thật với trung bình xác suất BT
    dự đoán (cộng tính, không biết về cặp). kind="counter": bên có u gặp bên có v (và không ngược lại).
    """
    X, _ = bt_design(battles, unit_ids)
    pA = fit.predict(X)
    want = set(pairs)
    acc = defaultdict(lambda: [0.0, 0.0, 0.0])  # n, thắng, kỳ vọng
    for b, p in zip(battles, pA):
        if b.winner == DRAW:
            continue
        a_ids, b_ids = {u[0] for u in b.a}, {u[0] for u in b.b}
        for mine, theirs, win, exp in ((a_ids, b_ids, b.winner == 1, p), (b_ids, a_ids, b.winner == 2, 1 - p)):
            for pair in want:
                u, v = pair
                if kind == "synergy":
                    hit = u in mine and v in mine and not (u in theirs and v in theirs)
                else:
                    hit = u in mine and v in theirs and not (v in mine or u in theirs)
                if hit:
                    a = acc[pair]
                    a[0] += 1; a[1] += win; a[2] += exp
    out = {}
    for pair in pairs:
        n, k, e = acc[pair]
        wr, lo, hi = wilson(k, n)
        out[pair] = {"n": int(n), "wr": wr, "expected": e / n if n else np.nan,
                     "lift": wr - e / n if n else np.nan, "lift_lo": lo - e / n if n else np.nan,
                     "lift_hi": hi - e / n if n else np.nan}
    return out


def verdict(r: dict) -> str:
    """SHAP (mô hình) và phần dư BT (dữ liệu thật) có cùng kết luận không."""
    if not r["n"] or np.isnan(r["lift"]):
        return "chưa rõ"
    if r["shap_elo"] > 0 and r["lift_lo"] > 0 or r["shap_elo"] < 0 and r["lift_hi"] < 0:
        return "xác nhận"
    if r["shap_elo"] > 0 and r["lift_hi"] < 0 or r["shap_elo"] < 0 and r["lift_lo"] > 0:
        return "mâu thuẫn"
    return "chưa rõ"


# ---------- phân tích ----------

def analyze(run: Run, bt_fit: LogitFit | None = None, shap_rows: int = 3000, inter_rows: int = 2000,
            seed: int = 7) -> dict:
    log = _Clock()
    rng = np.random.default_rng(seed)
    ids = run.unit_ids
    U = len(ids)
    names, cats = feature_names(ids)
    base = build_matrix(run.battles, ids)
    X, y, w, seeds = symmetric_rows(base, run.battles)
    tr, va, te = split_by_seed(seeds, rng)
    log(f"đặc trưng: {X.shape[0]} dòng × {X.shape[1]} cột")

    # --- mô hình đầy đủ ---
    full = train(X, y, w, names, cats, tr, va, FULL_PARAMS)
    p_full = full.predict(X[te], num_iteration=full.best_iteration)
    log(f"mô hình đầy đủ: {full.best_iteration} cây")

    # --- mốc so sánh: BT cộng tính học trên cùng phần train ---
    train_seeds = set(np.unique(seeds[tr]))
    tr_battles = [b for b in run.battles if b.seed in train_seeds]
    bt_tr = fit_bt(tr_battles, ids)
    te_seeds = set(np.unique(seeds[te]))
    te_battles = [b for b in run.battles if b.seed in te_seeds]
    Xbt, _ = bt_design(te_battles, ids)
    idx_te, y_te_bt, w_te_bt = outcome_rows(te_battles)
    p_bt = bt_tr.predict(Xbt[idx_te])
    base_rate = np.average(y[tr], weights=w[tr])

    accuracy = {
        "lightgbm": scores(p_full, y[te], w[te]),
        "bradley_terry": scores(p_bt, y_te_bt, w_te_bt),
        "constant": {"logloss": float(log_loss(y[te], np.full(te.sum(), base_rate), sample_weight=w[te]))},
        "trees": int(full.best_iteration), "rows_train": int(tr.sum()), "rows_test": int(te.sum()),
    }

    # --- SHAP: giá trị quân + vị trí ---
    te_idx = np.flatnonzero(te)
    sample = rng.choice(te_idx, size=min(shap_rows, te_idx.size), replace=False)
    Xs = X[sample]
    sv = shap.TreeExplainer(full).shap_values(Xs)
    sv = sv[1] if isinstance(sv, list) else sv
    log(f"SHAP {len(sample)} dòng")
    unit_value, position = [], []
    for j, u in enumerate(ids):
        m = Xs[:, j] > 0
        if m.sum() >= 30:
            unit_value.append({"id": u, "n": int(m.sum()), "shap_elo": float(sv[m, j].mean() * ELO)})
        for k in range(MAX_SLOTS):
            c = U + 4 * k
            mk = Xs[:, c] == j
            if mk.sum() >= 25:
                # Giá trị của "danh tính ô k" + công/máu ô k khi u đứng ở ô k.
                val = sv[mk, c:c + 4].sum(axis=1).mean()
                position.append({"id": u, "slot": k, "n": int(mk.sum()), "elo": float(val * ELO)})
    importance = pd.Series(np.abs(sv).mean(axis=0), index=names)
    grouped = defaultdict(float)
    for n_, v in importance.items():
        grouped[n_[2:] if n_[:2] in ("A_", "B_") else n_] += v  # gộp hai bên

    # --- mô hình combo + SHAP interaction ---
    combo_cols = list(range(U)) + list(range(base.shape[1] // 2, base.shape[1] // 2 + U)) + [X.shape[1] - 1]
    combo_names = [names[c] for c in combo_cols]
    Xc = X[:, combo_cols]
    combo = train(Xc, y, w, combo_names, [], tr, va, COMBO_PARAMS)
    p_combo = combo.predict(Xc[te], num_iteration=combo.best_iteration)
    accuracy["combo_model"] = scores(p_combo, y[te], w[te])
    log(f"mô hình combo: {combo.best_iteration} cây")
    ci_sample = sample[: min(inter_rows, sample.size)]
    inter = shap.TreeExplainer(combo).shap_interaction_values(Xc[ci_sample])
    inter = inter[1] if isinstance(inter, list) else inter
    log(f"SHAP interaction {len(ci_sample)} dòng")
    Xci = Xc[ci_sample]

    syn, ctr = [], []
    for i, j in combinations(range(U), 2):
        m = (Xci[:, i] > 0) & (Xci[:, j] > 0)
        if m.sum() >= 40:
            syn.append({"pair": (ids[i], ids[j]), "n_shap": int(m.sum()),
                        "shap_elo": float(2 * inter[m, i, j].mean() * ELO)})
    for i in range(U):
        for j in range(U):
            if i == j:
                continue
            m = (Xci[:, i] > 0) & (Xci[:, U + j] > 0)
            if m.sum() >= 40:
                ctr.append({"pair": (ids[i], ids[j]), "n_shap": int(m.sum()),
                            "shap_elo": float(2 * inter[m, i, U + j].mean() * ELO)})

    fit_all = bt_fit or fit_bt(run.battles, ids)
    syn.sort(key=lambda r: r["shap_elo"])
    ctr.sort(key=lambda r: r["shap_elo"])
    syn_pick = syn[-12:][::-1] + [r for r in syn[:8] if r not in syn[-12:]]
    ctr_pick = ctr[-12:][::-1]
    syn_check = bt_residual_lift(run.battles, fit_all, ids, [r["pair"] for r in syn_pick], "synergy")
    ctr_check = bt_residual_lift(run.battles, fit_all, ids, [r["pair"] for r in ctr_pick], "counter")
    for r in syn_pick:
        r.update(syn_check[r["pair"]])
    for r in ctr_pick:
        r.update(ctr_check[r["pair"]])
        r["verdict"] = verdict(r)
    for r in syn_pick:
        r["verdict"] = verdict(r)
    log("kiểm chứng cặp bằng phần dư BT")

    full.save_model(str(run.dir / "surrogate_model.txt"), num_iteration=full.best_iteration)
    return {
        "accuracy": accuracy,
        "unit_value": pd.DataFrame(unit_value).set_index("id"),
        "position": pd.DataFrame(position),
        "importance": pd.Series(grouped).sort_values(ascending=False),
        "synergy": syn_pick,
        "counter": ctr_pick,
        "shap_rows": int(len(sample)),
        "interaction_rows": int(len(ci_sample)),
        "features": names,
    }
